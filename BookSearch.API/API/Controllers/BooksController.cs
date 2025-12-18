using BookSearch.Domain.DTOs;
using BookSearch.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace BookSearch.API.Controllers;

/// <summary>
/// Controller for book search operations
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class BooksController : ControllerBase
{
    private readonly IBookSearchService _bookSearchService;
    private readonly ILogger<BooksController> _logger;

    public BooksController(
        IBookSearchService bookSearchService,
        ILogger<BooksController> logger)
    {
        _bookSearchService = bookSearchService ?? throw new ArgumentNullException(nameof(bookSearchService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Searches for books based on a user text query
    /// </summary>
    [HttpPost("search")]
    public async Task<ActionResult<BookSearchResponse>> SearchBooks(
        [FromBody] BookSearchRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var response = await _bookSearchService.SearchBooksAsync(request, cancellationToken);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception in SearchBooks");
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "An error occurred while processing your request",
                    Detail = "Please try again later"
                });
        }
    }
}
