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
        try
        {
            _logger.LogInformation("Starting book search for query: {Query}", request.Query);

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
            OpenLibrarySearchResult searchResults;

            // Try structured search first (if we have title or author)
            if (!string.IsNullOrWhiteSpace(extractedInfo.Title) ||
                !string.IsNullOrWhiteSpace(extractedInfo.Author))
            {
                var structuredQuery = BuildStructuredSearchQuery(extractedInfo);
                _logger.LogInformation("Trying structured search: {Query}", structuredQuery);

                searchResults = await _openLibraryService.SearchBooksAsync(
                    structuredQuery,
                    limit: 20,
                    cancellationToken);

                // If structured search returns no results, fall back to plain text search
                if (searchResults.NumFound == 0)
                {
                    _logger.LogInformation("Structured search returned no results, trying plain text search");
                    var plainQuery = BuildPlainTextQuery(request.Query, extractedInfo);
                    searchResults = await _openLibraryService.SearchBooksAsync(
                        plainQuery,
                        limit: 20,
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
                    limit: 20,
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

            // Step 3: Match and rank the results
            var matches = await _bookMatchingService.MatchAndRankBooksAsync(
                searchResults,
                extractedInfo,
                request.Query,
                cancellationToken);

            // Step 4: Optionally use AI to re-rank the top candidates
            if (matches.Count > 1)
            {
                var topCandidates = matches.Take(10).ToList();
                matches = await _aiService.RerankCandidatesAsync(
                    request.Query,
                    topCandidates,
                    cancellationToken);
            }

            // Step 5: Limit to top 5 matches
            var finalMatches = matches.Take(5).ToList();

            _logger.LogInformation("Returning {Count} matches", finalMatches.Count);

            return new BookSearchResponse
            {
                Success = true,
                Matches = finalMatches,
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
