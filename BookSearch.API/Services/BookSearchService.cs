using BookSearch.Domain.DTOs;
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

            // Step 2: Search Open Library with the extracted information
            var searchQuery = BuildSearchQuery(extractedInfo);
            var searchResults = await _openLibraryService.SearchBooksAsync(
                searchQuery,
                limit: 20, // Get more results than we need for better matching
                cancellationToken);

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
    /// Builds a search query string for Open Library from extracted information
    /// </summary>
    private string BuildSearchQuery(ExtractedQueryInfo extractedInfo)
    {
        var queryParts = new List<string>();

        if (!string.IsNullOrWhiteSpace(extractedInfo.Title))
        {
            queryParts.Add($"title:{extractedInfo.Title}");
        }

        if (!string.IsNullOrWhiteSpace(extractedInfo.Author))
        {
            queryParts.Add($"author:{extractedInfo.Author}");
        }

        if (extractedInfo.Keywords.Any())
        {
            queryParts.Add(string.Join(" ", extractedInfo.Keywords));
        }

        return string.Join(" ", queryParts);
    }
}
