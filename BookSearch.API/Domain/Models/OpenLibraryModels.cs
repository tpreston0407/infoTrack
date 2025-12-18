namespace BookSearch.Domain.Models;

/// <summary>
/// Represents a book work from Open Library
/// </summary>
public class OpenLibraryWork
{
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public List<OpenLibraryAuthorReference> Authors { get; set; } = new();
    public int? FirstPublishYear { get; set; }
    public List<string> Subjects { get; set; } = new();
    public string? Description { get; set; }
}

/// <summary>
/// Represents an author reference in a work
/// </summary>
public class OpenLibraryAuthorReference
{
    public OpenLibraryAuthor? Author { get; set; }
    public string Type { get; set; } = string.Empty;
}

/// <summary>
/// Represents an author from Open Library
/// </summary>
public class OpenLibraryAuthor
{
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? PersonalName { get; set; }
    public int? BirthDate { get; set; }
    public int? DeathDate { get; set; }
}

/// <summary>
/// Represents a search result from Open Library
/// </summary>
public class OpenLibrarySearchResult
{
    public int NumFound { get; set; }
    public List<OpenLibrarySearchDoc> Docs { get; set; } = new();
}

/// <summary>
/// Represents a single document in Open Library search results
/// </summary>
public class OpenLibrarySearchDoc
{
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public List<string> AuthorName { get; set; } = new();
    public List<string> AuthorKey { get; set; } = new();
    public int? FirstPublishYear { get; set; }
    public int? CoverId { get; set; }
    public string? Type { get; set; }
    public List<string>? Contributor { get; set; }
}
