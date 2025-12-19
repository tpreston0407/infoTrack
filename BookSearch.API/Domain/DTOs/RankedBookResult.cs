namespace BookSearch.Domain.DTOs;

/// <summary>
/// Represents a ranked book result from AI matching
/// </summary>
public class RankedBookResult
{
    /// <summary>
    /// The Open Library work key (e.g., "/works/OL262758W")
    /// </summary>
    public string Key { get; set; } = string.Empty;
    
    /// <summary>
    /// The rank/position in the results (1 = best match)
    /// </summary>
    public int Rank { get; set; }
    
    /// <summary>
    /// AI-generated explanation of why this book matches the query
    /// </summary>
    public string Explanation { get; set; } = string.Empty;
}
