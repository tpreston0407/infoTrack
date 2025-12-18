using BookSearch.Domain.DTOs;

namespace BookSearch.Services.Interfaces;

/// <summary>
/// Service for AI-powered query extraction and analysis
/// </summary>
public interface IAiService
{
    Task<ExtractedQueryInfo> ExtractQueryInformationAsync(string query, CancellationToken cancellationToken = default);

    Task<string> GenerateMatchExplanationAsync(
        string query,
        string bookTitle,
        string bookAuthor,
        string matchType,
        CancellationToken cancellationToken = default);

    Task<List<BookMatch>> RerankCandidatesAsync(
        string query,
        List<BookMatch> candidates,
        CancellationToken cancellationToken = default);
}
