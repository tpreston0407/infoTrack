using BookSearch.Domain.Models;

namespace BookSearch.Services.Interfaces;

/// <summary>
/// Service for interacting with the Open Library API
/// </summary>
public interface IOpenLibraryService
{
    Task<OpenLibrarySearchResult> SearchBooksAsync(
        string query,
        int limit = 10,
        CancellationToken cancellationToken = default);

    Task<OpenLibraryWork?> GetWorkDetailsAsync(
        string workId,
        CancellationToken cancellationToken = default);

    Task<OpenLibraryAuthor?> GetAuthorDetailsAsync(
        string authorId,
        CancellationToken cancellationToken = default);

    Task<List<OpenLibraryWork>> GetAuthorWorksAsync(
        string authorId,
        CancellationToken cancellationToken = default);

    string GetCoverImageUrl(int coverId, string size = "M");
}
