using Microsoft.EntityFrameworkCore;
using OnlineLibrary.Api.Data;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Repositories;

public sealed class SubscriptionRepository(AppDbContext dbContext) : ISubscriptionRepository
{
    public async Task<IReadOnlyList<OnUserSubscription>> GetUserAuthorSubscriptionsAsync(
        Guid subscriberId,
        NotificationSetting? notificationSetting,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.OnUserSubscriptions
            .AsNoTracking()
            .Include(s => s.SubscribedOn)
            .Where(s => s.SubscriberId == subscriberId);

        if (notificationSetting.HasValue)
        {
            query = query.Where(s => s.NotificationSettings == notificationSetting.Value);
        }

        return await query
            .OrderByDescending(s => s.SubscriptionDate)
            .ThenBy(s => s.SubscriptionId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OnGenreSubscription>> GetUserGenreSubscriptionsAsync(
        Guid subscriberId,
        NotificationSetting? notificationSetting,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.OnGenreSubscriptions
            .AsNoTracking()
            .Include(s => s.Genre)
            .Where(s => s.SubscriberId == subscriberId);

        if (notificationSetting.HasValue)
        {
            query = query.Where(s => s.NotificationSettings == notificationSetting.Value);
        }

        return await query
            .OrderByDescending(s => s.SubscriptionDate)
            .ThenBy(s => s.SubscriptionId)
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<OnUserSubscription> Items, int TotalCount)> GetAuthorFollowersPagedAsync(
        Guid authorId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.OnUserSubscriptions
            .AsNoTracking()
            .Include(s => s.Subscriber)
            .Where(s => s.SubscribedOnId == authorId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(s => s.SubscriptionDate)
            .ThenBy(s => s.SubscriptionId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<OnUserSubscription?> GetAuthorSubscriptionByIdAsync(
        Guid subscriptionId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.OnUserSubscriptions
            .Include(s => s.SubscribedOn)
            .FirstOrDefaultAsync(s => s.SubscriptionId == subscriptionId, cancellationToken);
    }

    public Task<OnGenreSubscription?> GetGenreSubscriptionByIdAsync(
        Guid subscriptionId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.OnGenreSubscriptions
            .Include(s => s.Genre)
            .FirstOrDefaultAsync(s => s.SubscriptionId == subscriptionId, cancellationToken);
    }

    public async Task<OnUserSubscription> AddAuthorSubscriptionAsync(
        OnUserSubscription subscription,
        CancellationToken cancellationToken = default)
    {
        dbContext.OnUserSubscriptions.Add(subscription);
        await dbContext.SaveChangesAsync(cancellationToken);
        return subscription;
    }

    public async Task<OnGenreSubscription> AddGenreSubscriptionAsync(
        OnGenreSubscription subscription,
        CancellationToken cancellationToken = default)
    {
        dbContext.OnGenreSubscriptions.Add(subscription);
        await dbContext.SaveChangesAsync(cancellationToken);
        return subscription;
    }

    public async Task<OnUserSubscription> UpdateAuthorSubscriptionAsync(
        OnUserSubscription subscription,
        CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
        return subscription;
    }

    public async Task<OnGenreSubscription> UpdateGenreSubscriptionAsync(
        OnGenreSubscription subscription,
        CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
        return subscription;
    }

    public async Task DeleteAuthorSubscriptionAsync(
        OnUserSubscription subscription,
        CancellationToken cancellationToken = default)
    {
        dbContext.OnUserSubscriptions.Remove(subscription);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteGenreSubscriptionAsync(
        OnGenreSubscription subscription,
        CancellationToken cancellationToken = default)
    {
        dbContext.OnGenreSubscriptions.Remove(subscription);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
