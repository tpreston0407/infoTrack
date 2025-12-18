using System.Globalization;
using System.Text.Json;
using BookSearch.Domain.Models;
using BookSearch.Services.Interfaces;
using Microsoft.Extensions.Configuration;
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
    private readonly JsonSerializerOptions _jsonOptions;

    public OpenLibraryService(
        IHttpClientFactory httpClientFactory,
        ILogger<OpenLibraryService> logger,
        IConfiguration configuration,
        JsonSerializerOptions jsonOptions)
    {
        _httpClient = httpClientFactory.CreateClient("OpenLibrary");
        _logger = logger;
        _baseUrl = configuration["OpenLibrary:BaseUrl"] ?? "https://openlibrary.org";
        _jsonOptions = jsonOptions;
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

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Open Library search returned {StatusCode} for query: {Query}",
                    response.StatusCode,
                    query);
                return new OpenLibrarySearchResult();
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);

            var result = JsonSerializer.Deserialize<OpenLibrarySearchResult>(json, _jsonOptions);

            if (result == null)
            {
                _logger.LogWarning("Failed to deserialize Open Library search results");
                return new OpenLibrarySearchResult();
            }

            _logger.LogInformation(
                "Found {Count} results for query: {Query}",
                result.NumFound,
                query);

            return result;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error searching Open Library for: {Query}", query);
            return new OpenLibrarySearchResult();
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "JSON deserialization error for Open Library search: {Query}", query);
            return new OpenLibrarySearchResult();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error searching Open Library for: {Query}", query);
            return new OpenLibrarySearchResult();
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
                _logger.LogWarning("Work not found: {WorkId} (Status: {StatusCode})",
                    workId,
                    response.StatusCode);
                return null;
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<OpenLibraryWork>(json, _jsonOptions);

            if (result != null)
            {
                _logger.LogInformation("Successfully retrieved work: {Title}", result.Title);
            }

            return result;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error getting work details for: {WorkId}", workId);
            return null;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "JSON deserialization error for work: {WorkId}", workId);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error getting work details for: {WorkId}", workId);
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
                _logger.LogWarning("Author not found: {AuthorId} (Status: {StatusCode})",
                    authorId,
                    response.StatusCode);
                return null;
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<OpenLibraryAuthor>(json, _jsonOptions);

            if (result != null)
            {
                _logger.LogInformation("Successfully retrieved author: {Name}", result.Name);
            }

            return result;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error getting author details for: {AuthorId}", authorId);
            return null;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "JSON deserialization error for author: {AuthorId}", authorId);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error getting author details for: {AuthorId}", authorId);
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
                _logger.LogWarning("Works not found for author: {AuthorId} (Status: {StatusCode})",
                    authorId,
                    response.StatusCode);
                return new List<OpenLibraryWork>();
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);

            // The API returns an object with "entries" array, not a direct array
            var responseObj = JsonSerializer.Deserialize<OpenLibraryAuthorWorksResponse>(json, _jsonOptions);

            if (responseObj?.Entries == null)
            {
                _logger.LogWarning("No entries found in author works response for: {AuthorId}", authorId);
                return new List<OpenLibraryWork>();
            }

            _logger.LogInformation(
                "Found {Count} works for author: {AuthorId}",
                responseObj.Entries.Count,
                authorId);

            return responseObj.Entries;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error getting works for author: {AuthorId}", authorId);
            return new List<OpenLibraryWork>();
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "JSON deserialization error for author works: {AuthorId}", authorId);
            return new List<OpenLibraryWork>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error getting works for author: {AuthorId}", authorId);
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

/// <summary>
/// Helper class for deserializing author works response
/// </summary>
internal class OpenLibraryAuthorWorksResponse
{
    [System.Text.Json.Serialization.JsonPropertyName("entries")]
    public List<OpenLibraryWork> Entries { get; set; } = new();
}