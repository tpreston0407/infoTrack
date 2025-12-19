using System.Text.Json.Serialization;

namespace BookSearch.Domain.Models;

/// <summary>
/// Represents a book work from Open Library
/// </summary>
public class OpenLibraryWork
{
    [JsonPropertyName("key")]
    public string Key { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("authors")]
    public List<OpenLibraryAuthorReference> Authors { get; set; } = new();

    [JsonPropertyName("first_publish_year")]
    public int? FirstPublishYear { get; set; }

    [JsonPropertyName("subjects")]
    public List<string> Subjects { get; set; } = new();

    [JsonPropertyName("description")]
    public object? Description { get; set; } // Can be string or object with "value" property

    [JsonPropertyName("covers")]
    public List<int>? Covers { get; set; }

    /// <summary>
    /// Gets the description as a string, handling both string and object formats
    /// </summary>
    public string? GetDescription()
    {
        if (Description is string str)
            return str;

        if (Description is System.Text.Json.JsonElement element)
        {
            if (element.ValueKind == System.Text.Json.JsonValueKind.String)
                return element.GetString();

            if (element.ValueKind == System.Text.Json.JsonValueKind.Object &&
                element.TryGetProperty("value", out var valueProp))
                return valueProp.GetString();
        }

        return null;
    }
}

/// <summary>
/// Represents an author reference in a work
/// </summary>
public class OpenLibraryAuthorReference
{
    /// <summary>
    /// The author key reference
    /// </summary>
    [JsonPropertyName("author")]
    public OpenLibraryAuthorKey? Author { get; set; }

    /// <summary>
    /// The type of the author role (e.g., /type/author_role)
    /// NOTE: This is an OBJECT with a "key" property, not a string
    /// </summary>
    [JsonPropertyName("type")]
    public OpenLibraryTypeKey? Type { get; set; }
}

/// <summary>
/// Represents an author key reference
/// </summary>
public class OpenLibraryAuthorKey
{
    [JsonPropertyName("key")]
    public string Key { get; set; } = string.Empty;
}

/// <summary>
/// Represents a type key reference (used for type fields that are objects)
/// </summary>
public class OpenLibraryTypeKey
{
    [JsonPropertyName("key")]
    public string Key { get; set; } = string.Empty;
}

/// <summary>
/// Represents an author from Open Library
/// </summary>
public class OpenLibraryAuthor
{
    [JsonPropertyName("key")]
    public string Key { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("personal_name")]
    public string? PersonalName { get; set; }

    [JsonPropertyName("birth_date")]
    public string? BirthDate { get; set; } // Can be string like "1892" or "31 December 1892"

    [JsonPropertyName("death_date")]
    public string? DeathDate { get; set; }

    [JsonPropertyName("bio")]
    public object? Bio { get; set; } // Can be string or object with "value"

    /// <summary>
    /// Gets the bio as a string, handling both string and object formats
    /// </summary>
    public string? GetBio()
    {
        if (Bio is string str)
            return str;

        if (Bio is System.Text.Json.JsonElement element)
        {
            if (element.ValueKind == System.Text.Json.JsonValueKind.String)
                return element.GetString();

            if (element.ValueKind == System.Text.Json.JsonValueKind.Object &&
                element.TryGetProperty("value", out var valueProp))
                return valueProp.GetString();
        }

        return null;
    }
}

/// <summary>
/// Represents a search result from Open Library
/// </summary>
public class OpenLibrarySearchResult
{
    [JsonPropertyName("numFound")]
    public int NumFound { get; set; }

    [JsonPropertyName("docs")]
    public List<OpenLibrarySearchDoc> Docs { get; set; } = new();
}

/// <summary>
/// Represents a single document in Open Library search results
/// </summary>
public class OpenLibrarySearchDoc
{
    [JsonPropertyName("key")]
    public string Key { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("author_name")]
    public List<string> AuthorName { get; set; } = new();

    [JsonPropertyName("author_key")]
    public List<string> AuthorKey { get; set; } = new();

    [JsonPropertyName("first_publish_year")]
    public int? FirstPublishYear { get; set; }

    [JsonPropertyName("cover_i")]
    public int? CoverId { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("contributor")]
    public List<string>? Contributor { get; set; }

    [JsonPropertyName("isbn")]
    public List<string>? Isbn { get; set; }

    [JsonPropertyName("edition_count")]
    public int? EditionCount { get; set; }

    [JsonPropertyName("publisher")]
    public List<string>? Publisher { get; set; }

    [JsonPropertyName("subject")]
    public List<string>? Subjects { get; set; }
}
