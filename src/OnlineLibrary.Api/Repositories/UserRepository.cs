using Microsoft.EntityFrameworkCore;
using OnlineLibrary.Api.Data;
using OnlineLibrary.Api.Exceptions;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Repositories;

public class UserRepository(AppDbContext dbContext) : IUserRepository
{
    public async Task<User?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public async Task<User?> GetDetailsByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Users
            .AsNoTracking()
            .Include(u => u.Profile)
            .Include(u => u.Subscription)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public async Task<(IReadOnlyList<User> Items, int TotalCount)> GetPagedAsync(
        UserRole? role,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<User> query = dbContext.Users.AsNoTracking();

        if (role.HasValue)
        {
            query = query.Where(u => u.Role == role.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{EscapeLikePattern(search.Trim())}%";
            query = query.Where(u =>
                EF.Functions.ILike(u.Nickname, pattern, "\\") ||
                EF.Functions.ILike(u.Email, pattern, "\\"));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(u => u.CreatedAt)
            .ThenBy(u => u.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task CreateWithProfileAndSubscriptionAsync(
        User user,
        UserProfile profile,
        UserSubscription subscription,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        dbContext.Users.Add(user);
        dbContext.UserProfiles.Add(profile);
        dbContext.UserSubscriptions.Add(subscription);

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<UserProfile> UpdateProfileAsync(
        Guid userId,
        string? name,
        string? surname,
        string? phone,
        string? avatarImageUrl,
        string? profileDescription,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException($"Активного користувача з ідентифікатором '{userId}' не знайдено.");

        var now = DateTimeOffset.UtcNow;
        var profile = user.Profile;
        if (profile is null)
        {
            profile = new UserProfile
            {
                UserId = user.Id
            };
            dbContext.UserProfiles.Add(profile);
        }

        profile.Name = name;
        profile.Surname = surname;
        profile.Phone = phone;
        profile.AvatarImageUrl = avatarImageUrl;
        profile.ProfileDescription = profileDescription;
        profile.UpdatedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);
        return profile;
    }

    public async Task<UserSubscription> UpdateSubscriptionWithLockAsync(
        Guid userId,
        SubscriptionPlan newPlan,
        int durationMonths,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var activeUserExists = await dbContext.Users
            .AnyAsync(u => u.Id == userId, cancellationToken);

        if (!activeUserExists)
        {
            throw new NotFoundException($"Активного користувача з ідентифікатором '{userId}' не знайдено.");
        }

        // avoid EF subquery/JOIN wrapper around FOR UPDATE
        var lockedRows = await dbContext.UserSubscriptions
            .FromSqlInterpolated($"SELECT user_id, subscription_date, next_pay, plan, updated_at, version FROM user_subscription WHERE user_id = {userId} FOR UPDATE")
            .IgnoreQueryFilters()
            .ToListAsync(cancellationToken);

        var subscription = lockedRows.SingleOrDefault()
            ?? throw new NotFoundException($"Підписку користувача з ідентифікатором '{userId}' не знайдено.");

        var now = DateTimeOffset.UtcNow;

        if (newPlan == SubscriptionPlan.Basic)
        {
            subscription.Plan = SubscriptionPlan.Basic;
            subscription.SubscriptionDate = null;
            subscription.NextPay = null;
        }
        else if (subscription.Plan == SubscriptionPlan.Premium &&
                 subscription.NextPay.HasValue &&
                 subscription.NextPay.Value > now)
        {
            subscription.NextPay = subscription.NextPay.Value.AddMonths(durationMonths);
            subscription.SubscriptionDate ??= now;
        }
        else
        {
            subscription.Plan = SubscriptionPlan.Premium;
            subscription.SubscriptionDate = now;
            subscription.NextPay = now.AddMonths(durationMonths);
        }

        subscription.UpdatedAt = now;
        subscription.Version += 1;

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return subscription;
    }

    public async Task<User> UpdateRoleAsync(
        Guid userId,
        UserRole newRole,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .Include(u => u.Profile)
            .Include(u => u.Subscription)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException($"Активного користувача з ідентифікатором '{userId}' не знайдено.");

        user.Role = newRole;
        user.UpdatedAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return user;
    }

    public async Task SoftDeleteAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException($"Активного користувача з ідентифікатором '{userId}' не знайдено.");

        var now = DateTimeOffset.UtcNow;
        user.DeletedAt = now;
        user.UpdatedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string EscapeLikePattern(string value) =>
        value
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
}
