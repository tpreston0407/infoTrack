using System.ComponentModel.DataAnnotations;

namespace BookSearch.Domain.DTOs;

/// <summary>
/// Represents a search request from the user containing any info they want to search for
/// </summary>
public class BookSearchRequest
{
    [Required(ErrorMessage = "Query is required")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Query must be between 1 and 500 characters")]
    public string Query { get; set; } = string.Empty;
}
