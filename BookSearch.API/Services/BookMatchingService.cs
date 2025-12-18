using System.Text;
using System.Text.RegularExpressions;
using BookSearch.Domain.DTOs;
using BookSearch.Domain.Models;
using BookSearch.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace BookSearch.Services;

/// <summary>
/// Service for matching books based on extracted query information
/// </summary>
public class BookMatchingService : IBookMatchingService
{
    private readonly IAiService _aiService;
    private readonly ILogger<BookMatchingService> _logger;
    private readonly IOpenLibraryService _openLibraryService;

    public BookMatchingService(
        IAiService aiService,
        ILogger<BookMatchingService> logger,
        IOpenLibraryService openLibraryService)
    {
        _aiService = aiService;
        _logger = logger;
        _openLibraryService = openLibraryService;
    }

    /// <summary>
    /// Matches books from Open Library search results against extracted query info
    /// </summary>
    public async Task<List<BookMatch>> MatchAndRankBooksAsync(
        OpenLibrarySearchResult searchResults,
        ExtractedQueryInfo extractedInfo,
        string originalQuery,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Matching and ranking {Count} search results", searchResults.Docs.Count);

            var matches = new List<(OpenLibrarySearchDoc doc, double score, string matchType)>();

            foreach (var doc in searchResults.Docs)
            {
                var score = CalculateMatchScore(doc, extractedInfo);
                var matchType = DetermineMatchType(doc, extractedInfo);
                matches.Add((doc, score, matchType));
            }

            // Sort by score descending
            matches = matches.OrderByDescending(m => m.score).ToList();

            // Convert to BookMatch objects with enriched data
            var bookMatches = new List<BookMatch>();
            int rank = 1;

            foreach (var (doc, score, matchType) in matches)
            {
                // ENRICHMENT STEP: Fetch detailed work and author information
                var enrichedMatch = await EnrichBookMatchAsync(doc, originalQuery, matchType, cancellationToken);

                if (enrichedMatch != null)
                {
                    enrichedMatch.Rank = rank++;
                    bookMatches.Add(enrichedMatch);
                }
            }

            return bookMatches;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error matching and ranking books");
            throw;
        }
    }

    /// <summary>
    /// Calculates match score based on title and author similarity
    /// </summary>
    public double CalculateMatchScore(OpenLibrarySearchDoc searchDoc, ExtractedQueryInfo extractedInfo)
    {
        double score = 0.0;

        // Normalize texts for comparison
        var docTitle = NormalizeText(searchDoc.Title);
        var docAuthors = searchDoc.AuthorName.Select(a => NormalizeText(a)).ToList();

        var queryTitle = !string.IsNullOrWhiteSpace(extractedInfo.Title)
            ? NormalizeText(extractedInfo.Title)
            : "";
        var queryAuthor = !string.IsNullOrWhiteSpace(extractedInfo.Author)
            ? NormalizeText(extractedInfo.Author)
            : "";

        // Title matching (most important)
        if (!string.IsNullOrWhiteSpace(queryTitle))
        {
            if (docTitle.Equals(queryTitle, StringComparison.OrdinalIgnoreCase))
            {
                score += 100.0; // Exact title match
            }
            else if (docTitle.Contains(queryTitle, StringComparison.OrdinalIgnoreCase) ||
                     queryTitle.Contains(docTitle, StringComparison.OrdinalIgnoreCase))
            {
                score += 80.0; // Partial title match
            }
            else
            {
                // Use fuzzy matching (Levenshtein distance)
                var similarity = CalculateSimilarity(docTitle, queryTitle);
                if (similarity > 0.7)
                {
                    score += 60.0 * similarity; // Fuzzy title match
                }
            }
        }

        // Author matching (second most important)
        if (!string.IsNullOrWhiteSpace(queryAuthor) && docAuthors.Any())
        {
            var bestAuthorMatch = 0.0;

            foreach (var docAuthor in docAuthors)
            {
                double authorScore = 0.0;

                if (docAuthor.Equals(queryAuthor, StringComparison.OrdinalIgnoreCase))
                {
                    authorScore = 50.0; // Exact author match
                }
                else if (docAuthor.Contains(queryAuthor, StringComparison.OrdinalIgnoreCase) ||
                         queryAuthor.Contains(docAuthor, StringComparison.OrdinalIgnoreCase))
                {
                    authorScore = 35.0; // Partial author match
                }
                else
                {
                    var similarity = CalculateSimilarity(docAuthor, queryAuthor);
                    if (similarity > 0.7)
                    {
                        authorScore = 25.0 * similarity; // Fuzzy author match
                    }
                }

                bestAuthorMatch = Math.Max(bestAuthorMatch, authorScore);
            }

            score += bestAuthorMatch;
        }

        // Keyword matching (bonus points)
        if (extractedInfo.Keywords.Any())
        {
            var normalizedKeywords = extractedInfo.Keywords.Select(k => NormalizeText(k)).ToList();
            var docText = $"{docTitle} {string.Join(" ", docAuthors)}".ToLowerInvariant();

            foreach (var keyword in normalizedKeywords)
            {
                if (docText.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                {
                    score += 5.0; // Keyword match bonus
                }
            }
        }

        // Penalize if first publish year doesn't match (if specified)
        if (extractedInfo.Keywords.Any(k => int.TryParse(k, out _)))
        {
            var yearKeywords = extractedInfo.Keywords
                .Where(k => int.TryParse(k, out _))
                .Select(int.Parse)
                .ToList();

            if (yearKeywords.Any() && searchDoc.FirstPublishYear.HasValue)
            {
                var yearMatch = yearKeywords.Any(y => Math.Abs(y - searchDoc.FirstPublishYear.Value) <= 2);
                if (!yearMatch)
                {
                    score -= 10.0; // Penalty for year mismatch
                }
                else
                {
                    score += 10.0; // Bonus for year match
                }
            }
        }

        return score;
    }

    /// <summary>
    /// Determines the match type for explanation generation
    /// </summary>
    public string DetermineMatchType(OpenLibrarySearchDoc searchDoc, ExtractedQueryInfo extractedInfo)
    {
        var docTitle = NormalizeText(searchDoc.Title);
        var docAuthors = searchDoc.AuthorName.Select(a => NormalizeText(a)).ToList();

        var queryTitle = !string.IsNullOrWhiteSpace(extractedInfo.Title)
            ? NormalizeText(extractedInfo.Title)
            : "";
        var queryAuthor = !string.IsNullOrWhiteSpace(extractedInfo.Author)
            ? NormalizeText(extractedInfo.Author)
            : "";

        // Exact title and author match
        if (!string.IsNullOrWhiteSpace(queryTitle) &&
            docTitle.Equals(queryTitle, StringComparison.OrdinalIgnoreCase))
        {
            if (!string.IsNullOrWhiteSpace(queryAuthor) &&
                docAuthors.Any(a => a.Equals(queryAuthor, StringComparison.OrdinalIgnoreCase)))
            {
                return "exact title and author match";
            }
            return "exact title match";
        }

        // Partial matches
        if (!string.IsNullOrWhiteSpace(queryTitle) &&
            (docTitle.Contains(queryTitle, StringComparison.OrdinalIgnoreCase) ||
             queryTitle.Contains(docTitle, StringComparison.OrdinalIgnoreCase)))
        {
            if (!string.IsNullOrWhiteSpace(queryAuthor) &&
                docAuthors.Any(a => a.Contains(queryAuthor, StringComparison.OrdinalIgnoreCase) ||
                                   queryAuthor.Contains(a, StringComparison.OrdinalIgnoreCase)))
            {
                return "partial title and author match";
            }
            return "partial title match";
        }

        // Author-only match
        if (!string.IsNullOrWhiteSpace(queryAuthor) &&
            docAuthors.Any(a => a.Contains(queryAuthor, StringComparison.OrdinalIgnoreCase) ||
                               queryAuthor.Contains(a, StringComparison.OrdinalIgnoreCase)))
        {
            return "author match";
        }

        // Fuzzy match
        if (!string.IsNullOrWhiteSpace(queryTitle))
        {
            var similarity = CalculateSimilarity(docTitle, queryTitle);
            if (similarity > 0.7)
            {
                return "fuzzy title match";
            }
        }

        return "keyword match";
    }

    /// <summary>
    /// Normalizes text for matching (lowercase, remove punctuation, etc.)
    /// </summary>
    public string NormalizeText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        // Convert to lowercase
        text = text.ToLowerInvariant();

        // Remove diacritics (accents)
        text = RemoveDiacritics(text);

        // Remove punctuation except spaces and hyphens
        text = Regex.Replace(text, @"[^\w\s\-]", "");

        // Replace multiple spaces with single space
        text = Regex.Replace(text, @"\s+", " ");

        // Trim
        text = text.Trim();

        return text;
    }

    /// <summary>
    /// Removes diacritics (accent marks) from text
    /// </summary>
    private string RemoveDiacritics(string text)
    {
        var normalizedString = text.Normalize(NormalizationForm.FormD);
        var stringBuilder = new StringBuilder();

        foreach (var c in normalizedString)
        {
            var unicodeCategory = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c);
            if (unicodeCategory != System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                stringBuilder.Append(c);
            }
        }

        return stringBuilder.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>
    /// Enriches a search result with detailed information from work and author endpoints
    /// </summary>
    private async Task<BookMatch?> EnrichBookMatchAsync(
        OpenLibrarySearchDoc searchDoc,
        string originalQuery,
        string matchType,
        CancellationToken cancellationToken)
    {
        try
        {
            // Start with basic info from search result
            var match = new BookMatch
            {
                Title = searchDoc.Title,
                Author = searchDoc.AuthorName.FirstOrDefault() ?? "Unknown Author",
                FirstPublishYear = searchDoc.FirstPublishYear,
                OpenLibraryWorkId = searchDoc.Key,
                OpenLibraryUrl = $"https://openlibrary.org{searchDoc.Key}",
                CoverImageUrl = searchDoc.CoverId.HasValue
                    ? _openLibraryService.GetCoverImageUrl(searchDoc.CoverId.Value)
                    : null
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

            // Generate AI explanation after we have complete information
            match.Explanation = await _aiService.GenerateMatchExplanationAsync(
                originalQuery,
                match.Title,
                match.Author,
                matchType,
                cancellationToken);

            _logger.LogDebug(
                "Enriched book: {Title} by {Author} ({Year}) - {WorkId}",
                match.Title,
                match.Author,
                match.FirstPublishYear,
                match.OpenLibraryWorkId);

            return match;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to enrich book data for {Key}, using search result data only",
                searchDoc.Key);

            // Return basic match if enrichment fails
            return new BookMatch
            {
                Title = searchDoc.Title,
                Author = searchDoc.AuthorName.FirstOrDefault() ?? "Unknown Author",
                FirstPublishYear = searchDoc.FirstPublishYear,
                OpenLibraryWorkId = searchDoc.Key,
                OpenLibraryUrl = $"https://openlibrary.org{searchDoc.Key}",
                CoverImageUrl = searchDoc.CoverId.HasValue
                    ? _openLibraryService.GetCoverImageUrl(searchDoc.CoverId.Value)
                    : null,
                Explanation = await _aiService.GenerateMatchExplanationAsync(
                    originalQuery,
                    searchDoc.Title,
                    searchDoc.AuthorName.FirstOrDefault() ?? "Unknown Author",
                    matchType,
                    cancellationToken)
            };
        }
    }

    /// <summary>
    /// Calculates similarity between two strings using Levenshtein distance
    /// </summary>
    private double CalculateSimilarity(string s1, string s2)
    {
        if (string.IsNullOrEmpty(s1) || string.IsNullOrEmpty(s2))
            return 0.0;

        var distance = LevenshteinDistance(s1, s2);
        var maxLength = Math.Max(s1.Length, s2.Length);

        if (maxLength == 0)
            return 1.0;

        return 1.0 - ((double)distance / maxLength);
    }

    /// <summary>
    /// Calculates Levenshtein distance between two strings
    /// </summary>
    private int LevenshteinDistance(string s1, string s2)
    {
        int[,] d = new int[s1.Length + 1, s2.Length + 1];

        for (int i = 0; i <= s1.Length; i++)
        {
            d[i, 0] = i;
        }

        for (int j = 0; j <= s2.Length; j++)
        {
            d[0, j] = j;
        }

        for (int i = 1; i <= s1.Length; i++)
        {
            for (int j = 1; j <= s2.Length; j++)
            {
                int cost = (s2[j - 1] == s1[i - 1]) ? 0 : 1;
                d[i, j] = Math.Min(
                    Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + cost);
            }
        }

        return d[s1.Length, s2.Length];
    }
}
