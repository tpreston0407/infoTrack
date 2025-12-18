using BookSearch.Domain.DTOs;
using BookSearch.Domain.Models;

namespace BookSearch.Services.Interfaces;

/// <summary>
/// Service for matching books based on extracted query information
/// </summary>
public interface IBookMatchingService
{
    Task<List<BookMatch>> MatchAndRankBooksAsync(
        OpenLibrarySearchResult searchResults,
        ExtractedQueryInfo extractedInfo,
        string originalQuery,
        CancellationToken cancellationToken = default);

    double CalculateMatchScore(OpenLibrarySearchDoc searchDoc, ExtractedQueryInfo extractedInfo);

    string DetermineMatchType(OpenLibrarySearchDoc searchDoc, ExtractedQueryInfo extractedInfo);

    string NormalizeText(string text);
}
