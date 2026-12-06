using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Repositories;

public interface IUserRepository
{
    Task<User?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<User?> GetDetailsByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<User> Items, int TotalCount)> GetPagedAsync(
        UserRole? role,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task CreateWithProfileAndSubscriptionAsync(
        User user,
        UserProfile profile,
        UserSubscription subscription,
        CancellationToken cancellationToken = default);
    Task<UserProfile> UpdateProfileAsync(
        Guid userId,
        string? name,
        string? surname,
        string? phone,
        string? avatarImageUrl,
        string? profileDescription,
        CancellationToken cancellationToken = default);
    Task<UserSubscription> UpdateSubscriptionWithLockAsync(
        Guid userId,
        SubscriptionPlan newPlan,
        int durationMonths,
        CancellationToken cancellationToken = default);
    Task<User> UpdateRoleAsync(
        Guid userId,
        UserRole newRole,
        CancellationToken cancellationToken = default);
    Task SoftDeleteAsync(Guid userId, CancellationToken cancellationToken = default);
}
