using OnlineLibrary.Api.DTOs.Common;
using OnlineLibrary.Api.DTOs.Subscriptions;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Services;

public interface ISubscriptionService
{
    Task<UserSubscriptionsOverviewDto> GetUserSubscriptionsAsync(
        Guid userId,
        NotificationSetting? notificationSetting,
        CancellationToken cancellationToken = default);

    Task<PagedResult<AuthorFollowerDto>> GetAuthorFollowersAsync(
        Guid authorId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<AuthorSubscriptionDto> SubscribeToAuthorAsync(
        CreateAuthorSubscriptionRequest request,
        CancellationToken cancellationToken = default);

    Task<AuthorSubscriptionDto> UpdateAuthorSubscriptionNotificationsAsync(
        Guid subscriptionId,
        UpdateSubscriptionNotificationsRequest request,
        CancellationToken cancellationToken = default);

    Task UnsubscribeFromAuthorAsync(
        Guid subscriptionId,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    Task<GenreSubscriptionDto> SubscribeToGenreAsync(
        CreateGenreSubscriptionRequest request,
        CancellationToken cancellationToken = default);

    Task<GenreSubscriptionDto> UpdateGenreSubscriptionNotificationsAsync(
        Guid subscriptionId,
        UpdateSubscriptionNotificationsRequest request,
        CancellationToken cancellationToken = default);

    Task UnsubscribeFromGenreAsync(
        Guid subscriptionId,
        Guid actorUserId,
        CancellationToken cancellationToken = default);
}
