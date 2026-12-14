using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.DTOs.Subscriptions;

public sealed record AuthorSubscriptionDto(
    Guid SubscriptionId,
    Guid SubscriberId,
    Guid SubscribedOnId,
    string AuthorNickname,
    NotificationSetting NotificationSettings,
    DateTimeOffset SubscriptionDate);

public sealed record AuthorFollowerDto(
    Guid SubscriptionId,
    Guid SubscriberId,
    string SubscriberNickname,
    NotificationSetting NotificationSettings,
    DateTimeOffset SubscriptionDate);

public sealed record GenreSubscriptionDto(
    Guid SubscriptionId,
    Guid SubscriberId,
    Guid GenreId,
    string GenreTitle,
    Guid? ParentGenreId,
    NotificationSetting NotificationSettings,
    DateTimeOffset SubscriptionDate);

public sealed record UserSubscriptionsOverviewDto(
    Guid UserId,
    IReadOnlyList<AuthorSubscriptionDto> Authors,
    IReadOnlyList<GenreSubscriptionDto> Genres);
