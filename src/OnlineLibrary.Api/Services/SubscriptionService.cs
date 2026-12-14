using OnlineLibrary.Api.DTOs.Common;
using OnlineLibrary.Api.DTOs.Subscriptions;
using OnlineLibrary.Api.Exceptions;
using OnlineLibrary.Api.Mappers;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;
using OnlineLibrary.Api.Repositories;

namespace OnlineLibrary.Api.Services;

public sealed class SubscriptionService(
    ISubscriptionRepository subscriptionRepository,
    IGenreRepository genreRepository,
    IActorGuard actorGuard) : ISubscriptionService
{
    public async Task<UserSubscriptionsOverviewDto> GetUserSubscriptionsAsync(
        Guid userId,
        NotificationSetting? notificationSetting,
        CancellationToken cancellationToken = default)
    {
        await actorGuard.EnsureActiveUserAsync(userId, cancellationToken);

        if (notificationSetting.HasValue)
        {
            EnsureValidNotificationSetting(notificationSetting.Value);
        }

        var authorSubscriptions = await subscriptionRepository.GetUserAuthorSubscriptionsAsync(
            userId, notificationSetting, cancellationToken);
        var genreSubscriptions = await subscriptionRepository.GetUserGenreSubscriptionsAsync(
            userId, notificationSetting, cancellationToken);

        return new UserSubscriptionsOverviewDto(
            userId,
            authorSubscriptions.Select(s => s.ToAuthorSubscriptionDto()).ToList(),
            genreSubscriptions.Select(s => s.ToGenreSubscriptionDto()).ToList());
    }

    public async Task<PagedResult<AuthorFollowerDto>> GetAuthorFollowersAsync(
        Guid authorId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        await actorGuard.EnsureActiveUserAsync(authorId, cancellationToken);

        if (page < 1)
        {
            throw new DomainValidationException("Номер сторінки має бути не меншим за 1.");
        }

        if (pageSize is < 1 or > 100)
        {
            throw new DomainValidationException("Розмір сторінки має бути в межах від 1 до 100.");
        }

        var (items, totalCount) = await subscriptionRepository.GetAuthorFollowersPagedAsync(
            authorId, page, pageSize, cancellationToken);

        return new PagedResult<AuthorFollowerDto>(
            items.Select(s => s.ToFollowerDto()).ToList(),
            page,
            pageSize,
            totalCount);
    }

    public async Task<AuthorSubscriptionDto> SubscribeToAuthorAsync(
        CreateAuthorSubscriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureValidNotificationSetting(request.NotificationSettings);
        EnsureNotEmpty(request.ActorUserId, "Ідентифікатор виконавця не може бути порожнім.");
        EnsureNotEmpty(request.SubscriberId, "Ідентифікатор підписника не може бути порожнім.");
        EnsureNotEmpty(request.SubscribedOnId, "Ідентифікатор автора не може бути порожнім.");

        if (request.SubscriberId == request.SubscribedOnId)
        {
            throw new DomainValidationException("Користувач не може підписатися сам на себе.");
        }

        await actorGuard.EnsureSelfOrAdminAsync(request.ActorUserId, request.SubscriberId, cancellationToken);
        await actorGuard.EnsureActiveUserAsync(request.SubscriberId, cancellationToken);
        var author = await actorGuard.EnsureActiveUserAsync(request.SubscribedOnId, cancellationToken);

        var subscription = new OnUserSubscription
        {
            SubscriberId = request.SubscriberId,
            SubscribedOnId = request.SubscribedOnId,
            SubscriptionDate = DateTimeOffset.UtcNow,
            NotificationSettings = request.NotificationSettings
        };

        var created = await subscriptionRepository.AddAuthorSubscriptionAsync(subscription, cancellationToken);
        return created.ToAuthorSubscriptionDto(author.Nickname);
    }

    public async Task<AuthorSubscriptionDto> UpdateAuthorSubscriptionNotificationsAsync(
        Guid subscriptionId,
        UpdateSubscriptionNotificationsRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureNotEmpty(subscriptionId, "Ідентифікатор підписки не може бути порожнім.");
        EnsureNotEmpty(request.ActorUserId, "Ідентифікатор виконавця не може бути порожнім.");
        EnsureValidNotificationSetting(request.NotificationSettings);

        var subscription = await subscriptionRepository.GetAuthorSubscriptionByIdAsync(subscriptionId, cancellationToken)
            ?? throw new NotFoundException($"Підписку на автора з ідентифікатором '{subscriptionId}' не знайдено.");

        await actorGuard.EnsureSelfOrAdminAsync(request.ActorUserId, subscription.SubscriberId, cancellationToken);

        subscription.NotificationSettings = request.NotificationSettings;

        var updated = await subscriptionRepository.UpdateAuthorSubscriptionAsync(subscription, cancellationToken);
        return updated.ToAuthorSubscriptionDto(updated.SubscribedOn?.Nickname);
    }

    public async Task UnsubscribeFromAuthorAsync(
        Guid subscriptionId,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        EnsureNotEmpty(subscriptionId, "Ідентифікатор підписки не може бути порожнім.");
        EnsureNotEmpty(actorUserId, "Ідентифікатор виконавця не може бути порожнім.");

        var subscription = await subscriptionRepository.GetAuthorSubscriptionByIdAsync(subscriptionId, cancellationToken)
            ?? throw new NotFoundException($"Підписку на автора з ідентифікатором '{subscriptionId}' не знайдено.");

        await actorGuard.EnsureSelfOrAdminAsync(actorUserId, subscription.SubscriberId, cancellationToken);

        await subscriptionRepository.DeleteAuthorSubscriptionAsync(subscription, cancellationToken);
    }

    public async Task<GenreSubscriptionDto> SubscribeToGenreAsync(
        CreateGenreSubscriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureValidNotificationSetting(request.NotificationSettings);
        EnsureNotEmpty(request.ActorUserId, "Ідентифікатор виконавця не може бути порожнім.");
        EnsureNotEmpty(request.SubscriberId, "Ідентифікатор підписника не може бути порожнім.");
        EnsureNotEmpty(request.GenreId, "Ідентифікатор жанру не може бути порожнім.");

        await actorGuard.EnsureSelfOrAdminAsync(request.ActorUserId, request.SubscriberId, cancellationToken);
        await actorGuard.EnsureActiveUserAsync(request.SubscriberId, cancellationToken);

        var genre = await genreRepository.GetByIdAsync(request.GenreId, cancellationToken)
            ?? throw new NotFoundException($"Жанр із ідентифікатором '{request.GenreId}' не знайдено.");

        var subscription = new OnGenreSubscription
        {
            SubscriberId = request.SubscriberId,
            GenreId = request.GenreId,
            SubscriptionDate = DateTimeOffset.UtcNow,
            NotificationSettings = request.NotificationSettings
        };

        var created = await subscriptionRepository.AddGenreSubscriptionAsync(subscription, cancellationToken);
        return created.ToGenreSubscriptionDto(genre);
    }

    public async Task<GenreSubscriptionDto> UpdateGenreSubscriptionNotificationsAsync(
        Guid subscriptionId,
        UpdateSubscriptionNotificationsRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureNotEmpty(subscriptionId, "Ідентифікатор підписки не може бути порожнім.");
        EnsureNotEmpty(request.ActorUserId, "Ідентифікатор виконавця не може бути порожнім.");
        EnsureValidNotificationSetting(request.NotificationSettings);

        var subscription = await subscriptionRepository.GetGenreSubscriptionByIdAsync(subscriptionId, cancellationToken)
            ?? throw new NotFoundException($"Підписку на жанр із ідентифікатором '{subscriptionId}' не знайдено.");

        await actorGuard.EnsureSelfOrAdminAsync(request.ActorUserId, subscription.SubscriberId, cancellationToken);

        subscription.NotificationSettings = request.NotificationSettings;

        var updated = await subscriptionRepository.UpdateGenreSubscriptionAsync(subscription, cancellationToken);
        return updated.ToGenreSubscriptionDto();
    }

    public async Task UnsubscribeFromGenreAsync(
        Guid subscriptionId,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        EnsureNotEmpty(subscriptionId, "Ідентифікатор підписки не може бути порожнім.");
        EnsureNotEmpty(actorUserId, "Ідентифікатор виконавця не може бути порожнім.");

        var subscription = await subscriptionRepository.GetGenreSubscriptionByIdAsync(subscriptionId, cancellationToken)
            ?? throw new NotFoundException($"Підписку на жанр із ідентифікатором '{subscriptionId}' не знайдено.");

        await actorGuard.EnsureSelfOrAdminAsync(actorUserId, subscription.SubscriberId, cancellationToken);

        await subscriptionRepository.DeleteGenreSubscriptionAsync(subscription, cancellationToken);
    }

    private static void EnsureNotEmpty(Guid id, string errorMessage)
    {
        if (id == Guid.Empty)
        {
            throw new DomainValidationException(errorMessage);
        }
    }

    private static void EnsureValidNotificationSetting(NotificationSetting setting)
    {
        if (!Enum.IsDefined(setting))
        {
            throw new DomainValidationException("Некоректне значення налаштування сповіщень.");
        }
    }
}
