using BookSearch.Domain.DTOs;
using BookSearch.Domain.Models;
using BookSearch.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace BookSearch.Services;

/// <summary>
/// Main orchestrating service for book search operations
/// </summary>
public class BookSearchService : IBookSearchService
{
    private const int MaxOpenLibraryBooksReturned = 50;
    private const int MaxMatchesReturned = 5;

    private readonly IAiService _aiService;
    private readonly IOpenLibraryService _openLibraryService;
    private readonly IBookMatchingService _bookMatchingService;
    private readonly ILogger<BookSearchService> _logger;

    public BookSearchService(
        IAiService aiService,
        IOpenLibraryService openLibraryService,
        IBookMatchingService bookMatchingService,
        ILogger<BookSearchService> logger)
    {
        _aiService = aiService;
        _openLibraryService = openLibraryService;
        _bookMatchingService = bookMatchingService;
        _logger = logger;
    }

    /// <summary>
    /// Performs a complete book search based on a user query
    /// </summary>
    public async Task<BookSearchResponse> SearchBooksAsync(
        BookSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        OpenLibrarySearchResult searchResults;

        try
        {
            _logger.LogInformation("Extracting query information from: {Query}", request.Query);

            // Step 1: Use AI to extract structured information from the query
            var extractedInfo = await _aiService.ExtractQueryInformationAsync(
                request.Query,
                cancellationToken);

            _logger.LogInformation(
                "Extracted info - Title: {Title}, Author: {Author}, Keywords: {Keywords}",
                extractedInfo.Title,
                extractedInfo.Author,
                string.Join(", ", extractedInfo.Keywords));

            // Step 2: Build search query and search Open Library

            // Try structured search first (if we have title or author)
            if (!string.IsNullOrWhiteSpace(extractedInfo.Title) ||
                !string.IsNullOrWhiteSpace(extractedInfo.Author))
            {
                var structuredQuery = BuildStructuredSearchQuery(extractedInfo);
                _logger.LogInformation("Trying structured search: {Query}", structuredQuery);

                searchResults = await _openLibraryService.SearchBooksAsync(
                    structuredQuery,
                    limit: MaxOpenLibraryBooksReturned,
                    cancellationToken);

                // If structured search returns no results, fall back to plain text search
                if (searchResults.NumFound == 0)
                {
                    _logger.LogInformation("Structured search returned no results, trying plain text search");
                    var plainQuery = BuildPlainTextQuery(request.Query, extractedInfo);
                    searchResults = await _openLibraryService.SearchBooksAsync(
                        plainQuery,
                        limit: MaxOpenLibraryBooksReturned,
                        cancellationToken);
                }
            }
            else
            {
                // If we have no title or author, just do plain text search
                _logger.LogInformation("No title or author extracted, using plain text search");
                var plainQuery = BuildPlainTextQuery(request.Query, extractedInfo);
                searchResults = await _openLibraryService.SearchBooksAsync(
                    plainQuery,
                    limit: MaxOpenLibraryBooksReturned,
                    cancellationToken);
            }

            _logger.LogInformation("Found {Count} results from Open Library", searchResults.NumFound);

            if (searchResults.NumFound == 0)
            {
                return new BookSearchResponse
                {
                    Success = true,
                    Matches = new List<BookMatch>(),
                    QueryInfo = extractedInfo,
                    ErrorMessage = "No books found matching your query."
                };
            }

            // Step 3: Match and rank results

            // todo: use BookMatchingService.MatchAndRankBooksAsync to do in-memory matching
            //       if we want to conserve AI tokens

            var matches = await MatchAndRankWithAiAsync(
                    searchResults,
                    request.Query,
                    extractedInfo,
                    cancellationToken);

            return new BookSearchResponse
            {
                Success = true,
                Matches = matches,
                QueryInfo = extractedInfo
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error performing book search for query: {Query}", request.Query);

            return new BookSearchResponse
            {
                Success = false,
                ErrorMessage = "An error occurred while searching for books. Please try again.",
                Matches = new List<BookMatch>()
            };
        }
    }

    /// <summary>
    /// Uses AI to match and rank search results with explanations
    /// </summary>
    private async Task<List<BookMatch>> MatchAndRankWithAiAsync(
        OpenLibrarySearchResult searchResults,
        string originalQuery,
        ExtractedQueryInfo extractedInfo,
        CancellationToken cancellationToken)
    {
        try
        {
            // Get AI-ranked results with explanations
            var rankedResults = await _aiService.MatchAndRankWithAiAsync(
                originalQuery,
                searchResults,
                cancellationToken);

            var topResults = rankedResults.Take(MaxMatchesReturned).ToList();

            // Enrich each result with detailed work and author information
            var enrichedMatches = new List<BookMatch>();

            foreach (var rankedResult in topResults)
            {
                // Find the corresponding search doc
                var searchDoc = searchResults.Docs.FirstOrDefault(d => d.Key == rankedResult.Key);
                if (searchDoc == null)
                {
                    _logger.LogWarning("Could not find search doc for key: {Key}", rankedResult.Key);
                    continue;
                }

                // Enrich with detailed information
                var enrichedMatch = await EnrichBookMatchAsync(
                    searchDoc,
                    rankedResult.Rank,
                    rankedResult.Explanation,
                    cancellationToken);

                if (enrichedMatch != null)
                {
                    enrichedMatches.Add(enrichedMatch);
                }
            }

            return enrichedMatches;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in AI matching, falling back to traditional matching");

            // Fallback to traditional matching if AI fails
            return await _bookMatchingService.MatchAndRankBooksAsync(
                searchResults,
                extractedInfo,
                originalQuery,
                cancellationToken);
        }
    }

    /// <summary>
    /// Enriches a search result with detailed information from work and author endpoints
    /// </summary>
    private async Task<BookMatch?> EnrichBookMatchAsync(
        OpenLibrarySearchDoc searchDoc,
        int rank,
        string explanation,
        CancellationToken cancellationToken)
    {
        try
        {
            // Start with basic info from search result
            var match = new BookMatch
            {
                Rank = rank,
                Title = searchDoc.Title,
                Author = searchDoc.AuthorName.FirstOrDefault() ?? "Unknown Author",
                FirstPublishYear = searchDoc.FirstPublishYear,
                OpenLibraryWorkId = searchDoc.Key,
                OpenLibraryUrl = $"https://openlibrary.org{searchDoc.Key}",
                CoverImageUrl = searchDoc.CoverId.HasValue
                    ? _openLibraryService.GetCoverImageUrl(searchDoc.CoverId.Value)
                    : null,
                Explanation = explanation
            };

            // Fetch detailed work information if available
            if (!string.IsNullOrWhiteSpace(searchDoc.Key))
            {
                var workDetails = await _openLibraryService.GetWorkDetailsAsync(
                    searchDoc.Key,
                    cancellationToken);

                if (workDetails != null)
                {
                    // Update with more complete work information
                    match.Title = workDetails.Title ?? match.Title;
                    match.FirstPublishYear = workDetails.FirstPublishYear ?? match.FirstPublishYear;

                    // Get primary author information from work details
                    if (workDetails.Authors?.Any() == true)
                    {
                        // Prioritize authors with type = "/type/author_role" (primary authors)
                        var primaryAuthorRef = workDetails.Authors
                            .FirstOrDefault(a => a.Type?.Key == "/type/author_role")
                            ?? workDetails.Authors.FirstOrDefault();

                        if (primaryAuthorRef?.Author?.Key != null)
                        {
                            var authorDetails = await _openLibraryService.GetAuthorDetailsAsync(
                                primaryAuthorRef.Author.Key,
                                cancellationToken);

                            if (authorDetails != null)
                            {
                                // Use full author name from author endpoint
                                match.Author = authorDetails.Name ?? authorDetails.PersonalName ?? match.Author;
                                match.OpenLibraryAuthorId = authorDetails.Key;
                            }
                            else
                            {
                                // Fallback to author key from work
                                match.OpenLibraryAuthorId = primaryAuthorRef.Author.Key;
                            }
                        }
                    }
                    else if (searchDoc.AuthorKey?.Any() == true)
                    {
                        // Fallback: try to get author from search result's author_key
                        var firstAuthorKey = searchDoc.AuthorKey.First();
                        match.OpenLibraryAuthorId = firstAuthorKey.StartsWith("/authors/")
                            ? firstAuthorKey
                            : $"/authors/{firstAuthorKey}";

                        var authorDetails = await _openLibraryService.GetAuthorDetailsAsync(
                            match.OpenLibraryAuthorId,
                            cancellationToken);

                        if (authorDetails != null)
                        {
                            match.Author = authorDetails.Name ?? authorDetails.PersonalName ?? match.Author;
                        }
                    }
                }
            }

            _logger.LogDebug(
                "Enriched book: {Title} by {Author} ({Year}) - Rank {Rank}",
                match.Title,
                match.Author,
                match.FirstPublishYear,
                match.Rank);

            return match;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to enrich book data for {Key}, using basic data",
                searchDoc.Key);

            // Return basic match if enrichment fails
            return new BookMatch
            {
                Rank = rank,
                Title = searchDoc.Title,
                Author = searchDoc.AuthorName.FirstOrDefault() ?? "Unknown Author",
                FirstPublishYear = searchDoc.FirstPublishYear,
                OpenLibraryWorkId = searchDoc.Key,
                OpenLibraryUrl = $"https://openlibrary.org{searchDoc.Key}",
                CoverImageUrl = searchDoc.CoverId.HasValue
                    ? _openLibraryService.GetCoverImageUrl(searchDoc.CoverId.Value)
                    : null,
                Explanation = explanation
            };
        }
    }

    /// <summary>
    /// Builds a structured search query for Open Library using field-specific parameters
    /// </summary>
    private string BuildStructuredSearchQuery(ExtractedQueryInfo extractedInfo)
    {
        var queryParts = new List<string>();

        // Add title (if available)
        if (!string.IsNullOrWhiteSpace(extractedInfo.Title))
        {
            queryParts.Add($"title:{extractedInfo.Title}");
        }

        // Add author (if available)
        if (!string.IsNullOrWhiteSpace(extractedInfo.Author))
        {
            queryParts.Add($"author:{extractedInfo.Author}");
        }

        // Process keywords - separate years from everything else
        if (extractedInfo.Keywords.Any())
        {
            var years = new List<int>();
            var subjects = new List<string>();

            foreach (var keyword in extractedInfo.Keywords)
            {
                var trimmed = keyword.Trim();

                // Check if it's a year (4 digits between 1000 and 2100)
                if (int.TryParse(trimmed, out int year) && year >= 1000 && year <= 2100)
                {
                    years.Add(year);
                }
                // Everything else is a potential subject
                else if (!string.IsNullOrWhiteSpace(trimmed))
                {
                    subjects.Add(trimmed);
                }
            }

            // Add publication year if found (use earliest year)
            if (years.Any())
            {
                queryParts.Add($"first_publish_year:{years.Min()}");
            }

            // Add all other keywords as subjects
            // Open Library's subject field can match topics, characters, themes, edition types, etc.
            foreach (var subject in subjects)
            {
                queryParts.Add($"subject:{subject}");
            }
        }

        return string.Join(" ", queryParts);
    }

    /// <summary>
    /// Builds a plain text search query (fallback when structured search fails or no fields extracted)
    /// </summary>
    private string BuildPlainTextQuery(string originalQuery, ExtractedQueryInfo extractedInfo)
    {
        // If we have some extracted info, use it
        if (!string.IsNullOrWhiteSpace(extractedInfo.Title) ||
            !string.IsNullOrWhiteSpace(extractedInfo.Author) ||
            extractedInfo.Keywords.Any())
        {
            var parts = new List<string>();

            if (!string.IsNullOrWhiteSpace(extractedInfo.Title))
                parts.Add(extractedInfo.Title);

            if (!string.IsNullOrWhiteSpace(extractedInfo.Author))
                parts.Add(extractedInfo.Author);

            if (extractedInfo.Keywords.Any())
                parts.AddRange(extractedInfo.Keywords);

            return string.Join(" ", parts);
        }

        // Otherwise just use the original query
        return originalQuery;
    }
}
