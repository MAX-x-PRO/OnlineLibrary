using OnlineLibrary.Api.Models;

namespace OnlineLibrary.Api.Services;

public interface IActorGuard
{
    Task<User> EnsureActiveUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<User> EnsureModeratorOrAdminAsync(Guid actorUserId, CancellationToken cancellationToken = default);
    Task<User> EnsureAdminAsync(Guid actorUserId, CancellationToken cancellationToken = default);
    Task<User> EnsureSelfOrAdminAsync(Guid actorUserId, Guid targetUserId, CancellationToken cancellationToken = default);
}
