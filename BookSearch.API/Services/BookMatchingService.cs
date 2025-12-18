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

    public BookMatchingService(
        IAiService aiService,
        ILogger<BookMatchingService> logger)
    {
        _aiService = aiService;
        _logger = logger;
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

            // Convert to BookMatch objects with AI-generated explanations
            var bookMatches = new List<BookMatch>();
            int rank = 1;

            foreach (var (doc, score, matchType) in matches)
            {
                var primaryAuthor = doc.AuthorName.FirstOrDefault() ?? "Unknown Author";

                // Generate explanation using AI
                var explanation = await _aiService.GenerateMatchExplanationAsync(
                    originalQuery,
                    doc.Title,
                    primaryAuthor,
                    matchType,
                    cancellationToken);

                var match = new BookMatch
                {
                    Title = doc.Title,
                    Author = primaryAuthor,
                    FirstPublishYear = doc.FirstPublishYear,
                    OpenLibraryWorkId = doc.Key,
                    OpenLibraryUrl = $"https://openlibrary.org{doc.Key}",
                    CoverImageUrl = doc.CoverId.HasValue
                        ? $"https://covers.openlibrary.org/b/id/{doc.CoverId}-M.jpg"
                        : null,
                    Explanation = explanation,
                    Rank = rank++
                };

                bookMatches.Add(match);
            }

            return bookMatches;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error matching and ranking books");
            throw;
        }
    }

    /// <inheritdoc/>
    public double CalculateMatchScore(OpenLibrarySearchDoc searchDoc, ExtractedQueryInfo extractedInfo)
    {
        double score = 0.0;

        // Normalize texts for comparison
        var docTitle = NormalizeText(searchDoc.Title);
        var docAuthors = searchDoc.AuthorName.Select(a => NormalizeText(a)).ToList();

        var queryTitle = !string.IsNullOrWhiteSpace(extractedInfo.Title)
            ? NormalizeText(extractedInfo.Title)
            : null;
        var queryAuthor = !string.IsNullOrWhiteSpace(extractedInfo.Author)
            ? NormalizeText(extractedInfo.Author)
            : null;

        // Title matching (weighted heavily)
        if (queryTitle != null)
        {
            if (docTitle == queryTitle)
            {
                score += 100.0; // Exact title match
            }
            else if (docTitle.Contains(queryTitle) || queryTitle.Contains(docTitle))
            {
                score += 70.0; // Partial title match
            }
            else if (CalculateLevenshteinSimilarity(docTitle, queryTitle) > 0.7)
            {
                score += 50.0; // Similar title
            }
        }

        // Author matching
        if (queryAuthor != null && docAuthors.Any())
        {
            foreach (var docAuthor in docAuthors)
            {
                if (docAuthor == queryAuthor)
                {
                    score += 80.0; // Exact author match
                    break;
                }
                else if (docAuthor.Contains(queryAuthor) || queryAuthor.Contains(docAuthor))
                {
                    score += 50.0; // Partial author match
                    break;
                }
                else if (CalculateLevenshteinSimilarity(docAuthor, queryAuthor) > 0.7)
                {
                    score += 30.0; // Similar author
                    break;
                }
            }
        }

        // Keyword matching
        foreach (var keyword in extractedInfo.Keywords)
        {
            var normalizedKeyword = NormalizeText(keyword);
            if (docTitle.Contains(normalizedKeyword))
            {
                score += 10.0; // Keyword in title
            }
        }

        // Boost for having a publish year
        if (searchDoc.FirstPublishYear.HasValue)
        {
            score += 5.0;
        }

        // Boost for having a cover image
        if (searchDoc.CoverId.HasValue)
        {
            score += 2.0;
        }

        return score;
    }

    /// <inheritdoc/>
    public string DetermineMatchType(OpenLibrarySearchDoc searchDoc, ExtractedQueryInfo extractedInfo)
    {
        var docTitle = NormalizeText(searchDoc.Title);
        var docAuthors = searchDoc.AuthorName.Select(a => NormalizeText(a)).ToList();

        var queryTitle = !string.IsNullOrWhiteSpace(extractedInfo.Title)
            ? NormalizeText(extractedInfo.Title)
            : null;
        var queryAuthor = !string.IsNullOrWhiteSpace(extractedInfo.Author)
            ? NormalizeText(extractedInfo.Author)
            : null;

        bool exactTitleMatch = queryTitle != null && docTitle == queryTitle;
        bool partialTitleMatch = queryTitle != null && (docTitle.Contains(queryTitle) || queryTitle.Contains(docTitle));
        bool exactAuthorMatch = queryAuthor != null && docAuthors.Any(a => a == queryAuthor);
        bool partialAuthorMatch = queryAuthor != null && docAuthors.Any(a => a.Contains(queryAuthor) || queryAuthor.Contains(a));

        if (exactTitleMatch && exactAuthorMatch)
        {
            return "exact_title_and_author";
        }
        else if (exactTitleMatch && partialAuthorMatch)
        {
            return "exact_title_partial_author";
        }
        else if (exactTitleMatch)
        {
            return "exact_title_only";
        }
        else if (partialTitleMatch && exactAuthorMatch)
        {
            return "partial_title_exact_author";
        }
        else if (partialTitleMatch && partialAuthorMatch)
        {
            return "partial_title_and_author";
        }
        else if (exactAuthorMatch)
        {
            return "exact_author_only";
        }
        else if (partialAuthorMatch)
        {
            return "partial_author_only";
        }
        else
        {
            return "keyword_match";
        }
    }

    /// <inheritdoc/>
    public string NormalizeText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        // Convert to lowercase
        text = text.ToLowerInvariant();

        // Remove diacritics
        text = RemoveDiacritics(text);

        // Remove punctuation except spaces
        text = Regex.Replace(text, @"[^\w\s]", "");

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
    private double CalculateLevenshteinSimilarity(string s1, string s2)
    {
        if (string.IsNullOrEmpty(s1) || string.IsNullOrEmpty(s2))
        {
            return 0.0;
        }

        int distance = LevenshteinDistance(s1, s2);
        int maxLength = Math.Max(s1.Length, s2.Length);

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
