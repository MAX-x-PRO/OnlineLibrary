using Microsoft.AspNetCore.Mvc;
using OnlineLibrary.Api.DTOs.Shelves;
using OnlineLibrary.Api.Services;

namespace OnlineLibrary.Api.Controllers;

[ApiController]
[Route("api/shelves")]
[Produces("application/json", "application/problem+json")]
public sealed class ShelvesController(IShelfService shelfService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ShelfSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ShelfSummaryDto>>> GetShelves(
        [FromQuery] Guid? userId = null,
        [FromQuery] bool? systemOnly = null,
        CancellationToken cancellationToken = default)
    {
        var shelves = await shelfService.GetShelvesAsync(userId, systemOnly, cancellationToken);
        return Ok(shelves);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ShelfDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ShelfDetailsDto>> GetById(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var shelf = await shelfService.GetByIdAsync(id, cancellationToken);
        return Ok(shelf);
    }

    [HttpPost]
    [ProducesResponseType<ShelfDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ShelfDetailsDto>> Create(
        [FromBody] CreateShelfRequest request,
        CancellationToken cancellationToken = default)
    {
        var created = await shelfService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ShelfDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ShelfDetailsDto>> Update(
        Guid id,
        [FromBody] UpdateShelfRequest request,
        CancellationToken cancellationToken = default)
    {
        var updated = await shelfService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpPost("{id:guid}/books")]
    [ProducesResponseType<ShelfDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ShelfDetailsDto>> AddBook(
        Guid id,
        [FromBody] AddBookToShelfRequest request,
        CancellationToken cancellationToken = default)
    {
        var updated = await shelfService.AddBookAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}/books/{isbn}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveBook(
        Guid id,
        string isbn,
        [FromQuery] Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        await shelfService.RemoveBookAsync(id, isbn, actorUserId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        Guid id,
        [FromQuery] Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        await shelfService.DeleteAsync(id, actorUserId, cancellationToken);
        return NoContent();
    }
}
