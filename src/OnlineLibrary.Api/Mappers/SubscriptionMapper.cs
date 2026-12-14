using OnlineLibrary.Api.DTOs.Subscriptions;
using OnlineLibrary.Api.Models;

namespace OnlineLibrary.Api.Mappers;

public static class SubscriptionMapper
{
    public static AuthorSubscriptionDto ToAuthorSubscriptionDto(
        this OnUserSubscription sub,
        string? authorNickname = null)
    {
        var resolvedNickname = authorNickname ?? sub.SubscribedOn?.Nickname ?? string.Empty;

        return new AuthorSubscriptionDto(
            sub.SubscriptionId,
            sub.SubscriberId,
            sub.SubscribedOnId,
            resolvedNickname,
            sub.NotificationSettings,
            sub.SubscriptionDate);
    }

    public static AuthorFollowerDto ToFollowerDto(this OnUserSubscription sub)
    {
        return new AuthorFollowerDto(
            sub.SubscriptionId,
            sub.SubscriberId,
            sub.Subscriber?.Nickname ?? string.Empty,
            sub.NotificationSettings,
            sub.SubscriptionDate);
    }

    public static GenreSubscriptionDto ToGenreSubscriptionDto(
        this OnGenreSubscription sub,
        Genre? genre = null)
    {
        var resolvedGenre = genre ?? sub.Genre;

        return new GenreSubscriptionDto(
            sub.SubscriptionId,
            sub.SubscriberId,
            sub.GenreId,
            resolvedGenre?.Title ?? string.Empty,
            resolvedGenre?.ParentGenreId,
            sub.NotificationSettings,
            sub.SubscriptionDate);
    }
}
