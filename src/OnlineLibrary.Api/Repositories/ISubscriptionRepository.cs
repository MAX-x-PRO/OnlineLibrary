using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Repositories;

public interface ISubscriptionRepository
{
    Task<IReadOnlyList<OnUserSubscription>> GetUserAuthorSubscriptionsAsync(
        Guid subscriberId,
        NotificationSetting? notificationSetting,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OnGenreSubscription>> GetUserGenreSubscriptionsAsync(
        Guid subscriberId,
        NotificationSetting? notificationSetting,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<OnUserSubscription> Items, int TotalCount)> GetAuthorFollowersPagedAsync(
        Guid authorId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<OnUserSubscription?> GetAuthorSubscriptionByIdAsync(
        Guid subscriptionId,
        CancellationToken cancellationToken = default);

    Task<OnGenreSubscription?> GetGenreSubscriptionByIdAsync(
        Guid subscriptionId,
        CancellationToken cancellationToken = default);

    Task<OnUserSubscription> AddAuthorSubscriptionAsync(
        OnUserSubscription subscription,
        CancellationToken cancellationToken = default);

    Task<OnGenreSubscription> AddGenreSubscriptionAsync(
        OnGenreSubscription subscription,
        CancellationToken cancellationToken = default);

    Task<OnUserSubscription> UpdateAuthorSubscriptionAsync(
        OnUserSubscription subscription,
        CancellationToken cancellationToken = default);

    Task<OnGenreSubscription> UpdateGenreSubscriptionAsync(
        OnGenreSubscription subscription,
        CancellationToken cancellationToken = default);

    Task DeleteAuthorSubscriptionAsync(
        OnUserSubscription subscription,
        CancellationToken cancellationToken = default);

    Task DeleteGenreSubscriptionAsync(
        OnGenreSubscription subscription,
        CancellationToken cancellationToken = default);
}
