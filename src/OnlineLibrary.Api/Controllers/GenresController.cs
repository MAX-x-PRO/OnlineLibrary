using Microsoft.AspNetCore.Mvc;
using OnlineLibrary.Api.DTOs.Genres;
using OnlineLibrary.Api.Services;

namespace OnlineLibrary.Api.Controllers;

[ApiController]
[Route("api/genres")]
[Produces("application/json", "application/problem+json")]
public sealed class GenresController(IGenreService genreService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<GenreDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<GenreDto>>> GetAll(
        [FromQuery] bool rootsOnly = false,
        CancellationToken cancellationToken = default)
    {
        var genres = await genreService.GetAllAsync(rootsOnly, cancellationToken);
        return Ok(genres);
    }

    [HttpGet("tree")]
    [ProducesResponseType<IReadOnlyList<GenreTreeNodeDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<GenreTreeNodeDto>>> GetTree(
        CancellationToken cancellationToken = default)
    {
        var tree = await genreService.GetFullTreeAsync(cancellationToken);
        return Ok(tree);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<GenreTreeNodeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GenreTreeNodeDto>> GetById(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var subtree = await genreService.GetSubtreeByIdAsync(id, cancellationToken);
        return Ok(subtree);
    }

    [HttpPost]
    [ProducesResponseType<GenreDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GenreDto>> Create(
        [FromBody] CreateGenreRequest request,
        CancellationToken cancellationToken = default)
    {
        var created = await genreService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<GenreDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GenreDto>> Update(
        Guid id,
        [FromBody] UpdateGenreRequest request,
        CancellationToken cancellationToken = default)
    {
        var updated = await genreService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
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
        await genreService.DeleteAsync(id, actorUserId, cancellationToken);
        return NoContent();
    }
}
