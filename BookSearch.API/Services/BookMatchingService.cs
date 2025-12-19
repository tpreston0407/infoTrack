using System.Text;
using System.Text.RegularExpressions;
using BookSearch.Domain.DTOs;
using BookSearch.Domain.Models;
using BookSearch.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace BookSearch.Services;

/// <summary>
/// Service for matching books based on extracted query information (traditional/fallback approach)
/// NOTE: this class is not currently used
/// </summary>
public class BookMatchingService : IBookMatchingService
{
    private readonly IAiService _aiService;
    private readonly IOpenLibraryService _openLibraryService;
    private readonly ILogger<BookMatchingService> _logger;

    public BookMatchingService(
        IAiService aiService,
        IOpenLibraryService openLibraryService,
        ILogger<BookMatchingService> logger)
    {
        _aiService = aiService ?? throw new ArgumentNullException(nameof(aiService));
        _openLibraryService = openLibraryService ?? throw new ArgumentNullException(nameof(openLibraryService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public async Task<List<BookMatch>> MatchAndRankBooksAsync(
        OpenLibrarySearchResult searchResults,
        ExtractedQueryInfo extractedInfo,
        string originalQuery,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Matching and ranking {Count} search results (traditional approach)", searchResults.Docs.Count);

            var matches = new List<(OpenLibrarySearchDoc doc, double score, string matchType)>();

            foreach (var doc in searchResults.Docs)
            {
                var (score, matchType) = CalculateMatchScoreAndType(doc, extractedInfo);
                matches.Add((doc, score, matchType));
            }

            // Sort by score descending
            matches = matches.OrderByDescending(m => m.score).ToList();

            // Convert to BookMatch objects and enrich with detailed information
            var bookMatches = new List<BookMatch>();
            int rank = 1;

            foreach (var (doc, score, matchType) in matches)
            {
                // Generate explanation using AI
                var explanation = await _aiService.GenerateMatchExplanationAsync(
                    originalQuery,
                    doc.Title,
                    doc.AuthorName.FirstOrDefault() ?? "Unknown Author",
                    matchType,
                    cancellationToken);

                // Enrich with detailed work and author information
                var enrichedMatch = await EnrichBookMatchAsync(
                    doc,
                    rank,
                    explanation,
                    cancellationToken);

                if (enrichedMatch != null)
                {
                    bookMatches.Add(enrichedMatch);
                    rank++;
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
    /// Calculates match score and determines match type based on the hierarchy
    /// </summary>
    private (double score, string matchType) CalculateMatchScoreAndType(
        OpenLibrarySearchDoc searchDoc,
        ExtractedQueryInfo extractedInfo)
    {
        // Normalize texts for comparison
        var docTitle = NormalizeText(searchDoc.Title);
        var docAuthors = searchDoc.AuthorName.Select(a => NormalizeText(a)).ToList();
        var docContributors = searchDoc.Contributor?.Select(c => NormalizeText(c)).ToList() ?? new List<string>();

        var queryTitle = !string.IsNullOrWhiteSpace(extractedInfo.Title)
            ? NormalizeText(extractedInfo.Title)
            : "";
        var queryAuthor = !string.IsNullOrWhiteSpace(extractedInfo.Author)
            ? NormalizeText(extractedInfo.Author)
            : "";

        // Matching Hierarchy:
        // 1. Exact/normalized title + primary author (highest)
        // 2. Exact/normalized title + contributing author
        // 3. Near match title + author
        // 4. Author only match
        // 5. Keyword/fallback

        double score = 0.0;
        string matchType = "keyword match";

        // Check for exact title match
        bool exactTitleMatch = !string.IsNullOrWhiteSpace(queryTitle) &&
                              docTitle.Equals(queryTitle, StringComparison.OrdinalIgnoreCase);

        // Check for near title match (partial or fuzzy)
        bool nearTitleMatch = !string.IsNullOrWhiteSpace(queryTitle) && (
            docTitle.Contains(queryTitle, StringComparison.OrdinalIgnoreCase) ||
            queryTitle.Contains(docTitle, StringComparison.OrdinalIgnoreCase) ||
            CalculateSimilarity(docTitle, queryTitle) > 0.75
        );

        // Check for primary author match (authors list)
        bool primaryAuthorMatch = !string.IsNullOrWhiteSpace(queryAuthor) &&
            docAuthors.Any(a =>
                a.Equals(queryAuthor, StringComparison.OrdinalIgnoreCase) ||
                a.Contains(queryAuthor, StringComparison.OrdinalIgnoreCase) ||
                queryAuthor.Contains(a, StringComparison.OrdinalIgnoreCase)
            );

        // Check for contributor match (contributor list)
        bool contributorMatch = !string.IsNullOrWhiteSpace(queryAuthor) &&
            docContributors.Any(c =>
                c.Equals(queryAuthor, StringComparison.OrdinalIgnoreCase) ||
                c.Contains(queryAuthor, StringComparison.OrdinalIgnoreCase) ||
                queryAuthor.Contains(c, StringComparison.OrdinalIgnoreCase)
            );

        // Apply hierarchy
        if (exactTitleMatch && primaryAuthorMatch)
        {
            score = 1000.0;
            matchType = "exact title and primary author match";
        }
        else if (exactTitleMatch && contributorMatch)
        {
            score = 900.0;
            matchType = "exact title and contributor match";
        }
        else if (nearTitleMatch && primaryAuthorMatch)
        {
            score = 800.0;
            matchType = "near match title and author";
        }
        else if (nearTitleMatch && contributorMatch)
        {
            score = 750.0;
            matchType = "near match title and contributor";
        }
        else if (primaryAuthorMatch)
        {
            score = 600.0;
            matchType = "author only match";
        }
        else if (contributorMatch)
        {
            score = 550.0;
            matchType = "contributor only match";
        }
        else if (exactTitleMatch)
        {
            score = 500.0;
            matchType = "exact title match";
        }
        else if (nearTitleMatch)
        {
            score = 400.0;
            matchType = "near title match";
        }
        else
        {
            // Fallback to keyword matching
            score = CalculateKeywordScore(searchDoc, extractedInfo);
            matchType = "keyword/subject match";
        }

        // Add bonus for year match
        if (extractedInfo.Keywords.Any(k => int.TryParse(k, out _)))
        {
            var yearKeywords = extractedInfo.Keywords
                .Where(k => int.TryParse(k, out _))
                .Select(int.Parse)
                .ToList();

            if (yearKeywords.Any() && searchDoc.FirstPublishYear.HasValue)
            {
                var yearMatch = yearKeywords.Any(y => Math.Abs(y - searchDoc.FirstPublishYear.Value) <= 2);
                if (yearMatch)
                {
                    score += 50.0; // Bonus for year match
                }
            }
        }

        return (score, matchType);
    }

    /// <summary>
    /// Calculates keyword-based score (fallback)
    /// </summary>
    private double CalculateKeywordScore(OpenLibrarySearchDoc searchDoc, ExtractedQueryInfo extractedInfo)
    {
        double score = 0.0;

        if (!extractedInfo.Keywords.Any())
            return score;

        var normalizedKeywords = extractedInfo.Keywords.Select(k => NormalizeText(k)).ToList();
        var docTitle = NormalizeText(searchDoc.Title);
        var docAuthors = searchDoc.AuthorName.Select(a => NormalizeText(a));
        var docText = $"{docTitle} {string.Join(" ", docAuthors)}".ToLowerInvariant();

        foreach (var keyword in normalizedKeywords)
        {
            if (docText.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                score += 10.0;
            }
        }

        return score;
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
                                match.Author = authorDetails.Name ?? authorDetails.PersonalName ?? match.Author;
                                match.OpenLibraryAuthorId = authorDetails.Key;
                            }
                            else
                            {
                                match.OpenLibraryAuthorId = primaryAuthorRef.Author.Key;
                            }
                        }
                    }
                    else if (searchDoc.AuthorKey?.Any() == true)
                    {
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

            return match;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to enrich book data for {Key}, using basic data",
                searchDoc.Key);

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
    /// Utility function for normalizing text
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
    /// Calculates the Levenshtein distance between two strings
    /// </summary>
    private int LevenshteinDistance(string s1, string s2)
    {
        var matrix = new int[s1.Length + 1, s2.Length + 1];

        for (int i = 0; i <= s1.Length; i++)
            matrix[i, 0] = i;

        for (int j = 0; j <= s2.Length; j++)
            matrix[0, j] = j;

        for (int i = 1; i <= s1.Length; i++)
        {
            for (int j = 1; j <= s2.Length; j++)
            {
                var cost = (s1[i - 1] == s2[j - 1]) ? 0 : 1;

                matrix[i, j] = Math.Min(
                    Math.Min(matrix[i - 1, j] + 1, matrix[i, j - 1] + 1),
                    matrix[i - 1, j - 1] + cost
                );
            }
        }

        return matrix[s1.Length, s2.Length];
    }
}
