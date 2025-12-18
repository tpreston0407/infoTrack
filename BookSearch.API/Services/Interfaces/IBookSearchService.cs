using BookSearch.Domain.DTOs;

namespace BookSearch.Services.Interfaces;

/// <summary>
/// Main orchestrating service for book search operations
/// </summary>
public interface IBookSearchService
{
    Task<BookSearchResponse> SearchBooksAsync(
        BookSearchRequest request,
        CancellationToken cancellationToken = default);
}
