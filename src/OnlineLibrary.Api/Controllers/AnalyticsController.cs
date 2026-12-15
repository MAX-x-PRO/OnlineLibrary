using Microsoft.AspNetCore.Mvc;
using OnlineLibrary.Api.DTOs.Analytics;
using OnlineLibrary.Api.Services;

namespace OnlineLibrary.Api.Controllers;

[ApiController]
[Route("api/analytics")]
[Produces("application/json", "application/problem+json")]
public sealed class AnalyticsController(IAnalyticsService analyticsService) : ControllerBase
{
    [HttpGet("top-books-by-root-genre")]
    [ProducesResponseType<IReadOnlyList<TopBookByRootGenreDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<TopBookByRootGenreDto>>> GetTopBooksByRootGenre(
        [FromQuery] TopBooksByRootGenreQuery query,
        CancellationToken cancellationToken)
    {
        var result = await analyticsService.GetTopBooksByRootGenreAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("authors")]
    [ProducesResponseType<IReadOnlyList<AuthorAnalyticsDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<AuthorAnalyticsDto>>> GetAuthorAnalytics(
        [FromQuery] AuthorAnalyticsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await analyticsService.GetAuthorAnalyticsAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("monthly-dynamics")]
    [ProducesResponseType<IReadOnlyList<MonthlyDynamicsDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<MonthlyDynamicsDto>>> GetMonthlyDynamics(
        [FromQuery] MonthlyDynamicsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await analyticsService.GetMonthlyDynamicsAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("catalog-matrix")]
    [ProducesResponseType<IReadOnlyList<CatalogMatrixDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CatalogMatrixDto>>> GetCatalogMatrix(
        [FromQuery] CatalogMatrixQuery query,
        CancellationToken cancellationToken)
    {
        var result = await analyticsService.GetCatalogMatrixAsync(query, cancellationToken);
        return Ok(result);
    }
}
