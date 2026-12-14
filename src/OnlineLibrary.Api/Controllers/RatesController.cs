using Microsoft.AspNetCore.Mvc;
using OnlineLibrary.Api.DTOs.Common;
using OnlineLibrary.Api.DTOs.Rates;
using OnlineLibrary.Api.Models.Enums;
using OnlineLibrary.Api.Services;

namespace OnlineLibrary.Api.Controllers;

[ApiController]
[Route("api/rates")]
[Produces("application/json", "application/problem+json")]
public sealed class RatesController(IRateService rateService) : ControllerBase
{
    [HttpGet("/api/books/{isbn}/rates")]
    [ProducesResponseType<PagedResult<RateDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<RateDto>>> GetApprovedByBook(
        string isbn,
        [FromQuery] BookRatesQuery query,
        CancellationToken cancellationToken)
    {
        var result = await rateService.GetApprovedByBookAsync(isbn, query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("/api/users/{userId:guid}/rates")]
    [ProducesResponseType<PagedResult<RateDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<RateDto>>> GetByUser(
        Guid userId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await rateService.GetByUserAsync(userId, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("moderation")]
    [ProducesResponseType<PagedResult<RateDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<RateDto>>> GetModerationQueue(
        [FromQuery] Guid moderatorUserId,
        [FromQuery] RateStatus status = RateStatus.Pending,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await rateService.GetModerationQueueAsync(
            moderatorUserId,
            status,
            page,
            pageSize,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<RateDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RateDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await rateService.GetByIdAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    [ProducesResponseType<RateDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RateDto>> Create(
        [FromBody] CreateRateRequest request,
        CancellationToken cancellationToken)
    {
        var created = await rateService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<RateDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RateDto>> Update(
        Guid id,
        [FromBody] UpdateRateRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await rateService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpPatch("{id:guid}/moderate")]
    [ProducesResponseType<RateDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RateDto>> Moderate(
        Guid id,
        [FromBody] ModerateRateRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await rateService.ModerateAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SoftDelete(
        Guid id,
        [FromQuery] Guid actorUserId,
        CancellationToken cancellationToken)
    {
        await rateService.SoftDeleteAsync(id, actorUserId, cancellationToken);
        return NoContent();
    }
}
