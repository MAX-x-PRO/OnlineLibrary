using Microsoft.AspNetCore.Mvc;
using OnlineLibrary.Api.DTOs.Books;
using OnlineLibrary.Api.DTOs.Common;
using OnlineLibrary.Api.Services;

namespace OnlineLibrary.Api.Controllers;

[ApiController]
[Route("api/books")]
[Produces("application/json", "application/problem+json")]
public sealed class BooksController(IBookService bookService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<BookSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<BookSummaryDto>>> GetCatalog(
        [FromQuery] BookCatalogQuery query,
        CancellationToken cancellationToken)
    {
        var result = await bookService.GetCatalogAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{isbn}")]
    [ProducesResponseType<BookDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookDetailsDto>> GetByIsbn(
        string isbn,
        CancellationToken cancellationToken)
    {
        var result = await bookService.GetByIsbnAsync(isbn, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    [ProducesResponseType<BookDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookDetailsDto>> Create(
        [FromBody] CreateBookRequest request,
        CancellationToken cancellationToken)
    {
        var created = await bookService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetByIsbn), new { isbn = created.Isbn }, created);
    }

    [HttpPut("{isbn}")]
    [ProducesResponseType<BookDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookDetailsDto>> Update(
        string isbn,
        [FromBody] UpdateBookRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await bookService.UpdateAsync(isbn, request, cancellationToken);
        return Ok(updated);
    }

    [HttpPatch("{isbn}/status")]
    [ProducesResponseType<BookDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookDetailsDto>> ChangeStatus(
        string isbn,
        [FromBody] ChangeBookStatusRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await bookService.ChangeStatusAsync(isbn, request, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{isbn}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        string isbn,
        [FromQuery] Guid actorUserId,
        CancellationToken cancellationToken)
    {
        await bookService.DeleteAsync(isbn, actorUserId, cancellationToken);
        return NoContent();
    }
}
