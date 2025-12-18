namespace BookSearch.Domain.DTOs;

/// <summary>
/// Represents the response containing an ordered list of book matches
/// </summary>
public class BookSearchResponse
{
    public List<BookMatch> Matches { get; set; } = new();

    public ExtractedQueryInfo? QueryInfo { get; set; }

    public bool Success { get; set; }

    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Represents a single book match candidate
/// </summary>
public class BookMatch
{
    public string Title { get; set; } = string.Empty;

    public string Author { get; set; } = string.Empty;

     public int? FirstPublishYear { get; set; }

    public string? OpenLibraryWorkId { get; set; }

    public string? OpenLibraryAuthorId { get; set; }

    public string? OpenLibraryUrl { get; set; }

    public string? CoverImageUrl { get; set; }

    public string Explanation { get; set; } = string.Empty;

    public int Rank { get; set; }
}

/// <summary>
/// Represents the AI-extracted query information
/// </summary>
public class ExtractedQueryInfo
{
    public string? Title { get; set; }

    public string? Author { get; set; }

    public List<string> Keywords { get; set; } = new();
}
