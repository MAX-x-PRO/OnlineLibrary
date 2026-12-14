using Microsoft.AspNetCore.Mvc;
using OnlineLibrary.Api.DTOs.Common;
using OnlineLibrary.Api.DTOs.Subscriptions;
using OnlineLibrary.Api.Models.Enums;
using OnlineLibrary.Api.Services;

namespace OnlineLibrary.Api.Controllers;

[ApiController]
[Route("api/subscriptions")]
[Produces("application/json", "application/problem+json")]
public sealed class SubscriptionsController(ISubscriptionService subscriptionService) : ControllerBase
{
    [HttpGet("/api/users/{userId:guid}/subscriptions")]
    [ProducesResponseType<UserSubscriptionsOverviewDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserSubscriptionsOverviewDto>> GetUserSubscriptions(
        Guid userId,
        [FromQuery] NotificationSetting? notificationSetting = null,
        CancellationToken cancellationToken = default)
    {
        var result = await subscriptionService.GetUserSubscriptionsAsync(userId, notificationSetting, cancellationToken);
        return Ok(result);
    }

    [HttpGet("/api/users/{authorId:guid}/followers")]
    [ProducesResponseType<PagedResult<AuthorFollowerDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<AuthorFollowerDto>>> GetAuthorFollowers(
        Guid authorId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await subscriptionService.GetAuthorFollowersAsync(authorId, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpPost("authors")]
    [ProducesResponseType<AuthorSubscriptionDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthorSubscriptionDto>> SubscribeToAuthor(
        [FromBody] CreateAuthorSubscriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        var created = await subscriptionService.SubscribeToAuthorAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPatch("authors/{subscriptionId:guid}")]
    [ProducesResponseType<AuthorSubscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuthorSubscriptionDto>> UpdateAuthorSubscriptionNotifications(
        Guid subscriptionId,
        [FromBody] UpdateSubscriptionNotificationsRequest request,
        CancellationToken cancellationToken = default)
    {
        var updated = await subscriptionService.UpdateAuthorSubscriptionNotificationsAsync(
            subscriptionId, request, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("authors/{subscriptionId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UnsubscribeFromAuthor(
        Guid subscriptionId,
        [FromQuery] Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        await subscriptionService.UnsubscribeFromAuthorAsync(subscriptionId, actorUserId, cancellationToken);
        return NoContent();
    }

    [HttpPost("genres")]
    [ProducesResponseType<GenreSubscriptionDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GenreSubscriptionDto>> SubscribeToGenre(
        [FromBody] CreateGenreSubscriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        var created = await subscriptionService.SubscribeToGenreAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPatch("genres/{subscriptionId:guid}")]
    [ProducesResponseType<GenreSubscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GenreSubscriptionDto>> UpdateGenreSubscriptionNotifications(
        Guid subscriptionId,
        [FromBody] UpdateSubscriptionNotificationsRequest request,
        CancellationToken cancellationToken = default)
    {
        var updated = await subscriptionService.UpdateGenreSubscriptionNotificationsAsync(
            subscriptionId, request, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("genres/{subscriptionId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UnsubscribeFromGenre(
        Guid subscriptionId,
        [FromQuery] Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        await subscriptionService.UnsubscribeFromGenreAsync(subscriptionId, actorUserId, cancellationToken);
        return NoContent();
    }
}
