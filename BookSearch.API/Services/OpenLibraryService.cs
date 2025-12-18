using System.Text.Json;
using BookSearch.Domain.Models;
using BookSearch.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace BookSearch.Services;

/// <summary>
/// Service for interacting with the Open Library API
/// </summary>
public class OpenLibraryService : IOpenLibraryService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OpenLibraryService> _logger;
    private readonly string _baseUrl;

    public OpenLibraryService(
        IHttpClientFactory httpClientFactory,
        ILogger<OpenLibraryService> logger,
        string baseOpenLibraryUrl)
    {
        _httpClient = httpClientFactory.CreateClient("OpenLibrary");
        _logger = logger;
        _baseUrl = baseOpenLibraryUrl;
    }

    /// <summary>
    /// Searches for books using the Open Library search API
    /// </summary>
    public async Task<OpenLibrarySearchResult> SearchBooksAsync(
        string query,
        int limit = 10,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Searching Open Library for: {Query}", query);

            var url = $"{_baseUrl}/search.json?q={Uri.EscapeDataString(query)}&limit={limit}";
            var response = await _httpClient.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);

            // TODO: Implement proper JSON deserialization with System.Text.Json
            // Handle the Open Library API response format
            var result = JsonSerializer.Deserialize<OpenLibrarySearchResult>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            return result ?? new OpenLibrarySearchResult();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching Open Library");
            throw;
        }
    }

    /// <summary>
    /// Gets detailed information about a specific work
    /// </summary>
    public async Task<OpenLibraryWork?> GetWorkDetailsAsync(
        string workId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Getting work details for: {WorkId}", workId);

            // Ensure workId starts with /works/
            if (!workId.StartsWith("/works/"))
            {
                workId = $"/works/{workId}";
            }

            var url = $"{_baseUrl}{workId}.json";
            var response = await _httpClient.GetAsync(url, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Work not found: {WorkId}", workId);
                return null;
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);

            // TODO: Implement proper JSON deserialization
            var result = JsonSerializer.Deserialize<OpenLibraryWork>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting work details for: {WorkId}", workId);
            return null;
        }
    }

    /// <summary>
    /// Gets detailed information about an author
    /// </summary>
    public async Task<OpenLibraryAuthor?> GetAuthorDetailsAsync(
        string authorId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Getting author details for: {AuthorId}", authorId);

            // Ensure authorId starts with /authors/
            if (!authorId.StartsWith("/authors/"))
            {
                authorId = $"/authors/{authorId}";
            }

            var url = $"{_baseUrl}{authorId}.json";
            var response = await _httpClient.GetAsync(url, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Author not found: {AuthorId}", authorId);
                return null;
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);

            // TODO: Implement proper JSON deserialization
            var result = JsonSerializer.Deserialize<OpenLibraryAuthor>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting author details for: {AuthorId}", authorId);
            return null;
        }
    }

    /// <summary>
    /// Gets all works by a specific author
    /// </summary>
    public async Task<List<OpenLibraryWork>> GetAuthorWorksAsync(
        string authorId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Getting works for author: {AuthorId}", authorId);

            // Ensure authorId starts with /authors/
            if (!authorId.StartsWith("/authors/"))
            {
                authorId = $"/authors/{authorId}";
            }

            var url = $"{_baseUrl}{authorId}/works.json";
            var response = await _httpClient.GetAsync(url, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Works not found for author: {AuthorId}", authorId);
                return new List<OpenLibraryWork>();
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);

            // TODO: Implement proper JSON deserialization
            // The response is typically an object with an "entries" array
            var result = JsonSerializer.Deserialize<List<OpenLibraryWork>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            return result ?? new List<OpenLibraryWork>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting works for author: {AuthorId}", authorId);
            return new List<OpenLibraryWork>();
        }
    }

    /// <summary>
    /// Constructs a cover image URL for a given cover ID
    /// </summary>
    public string GetCoverImageUrl(int coverId, string size = "M")
    {
        // Open Library cover image URLs follow this pattern:
        // https://covers.openlibrary.org/b/id/{cover_id}-{size}.jpg
        // Size can be S (small), M (medium), or L (large)
        return $"https://covers.openlibrary.org/b/id/{coverId}-{size}.jpg";
    }
}
