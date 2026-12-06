using OnlineLibrary.Api.Exceptions;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;
using OnlineLibrary.Api.Repositories;

namespace OnlineLibrary.Api.Services;

public class ActorGuard(IUserRepository userRepository) : IActorGuard
{
    public async Task<User> EnsureActiveUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            throw new DomainValidationException("Ідентифікатор користувача не може бути порожнім.");
        }

        return await userRepository.GetActiveByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException($"Активного користувача з ідентифікатором '{userId}' не знайдено.");
    }

    public async Task<User> EnsureModeratorOrAdminAsync(Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var actor = await EnsureActiveUserAsync(actorUserId, cancellationToken);

        if (actor.Role is not (UserRole.Mod or UserRole.Admin))
        {
            throw new ForbiddenException("Для виконання цієї дії потрібні права модератора або адміністратора.");
        }

        return actor;
    }

    public async Task<User> EnsureAdminAsync(Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var actor = await EnsureActiveUserAsync(actorUserId, cancellationToken);

        if (actor.Role != UserRole.Admin)
        {
            throw new ForbiddenException("Для виконання цієї дії потрібні права адміністратора.");
        }

        return actor;
    }

    public async Task<User> EnsureSelfOrAdminAsync(Guid actorUserId, Guid targetUserId, CancellationToken cancellationToken = default)
    {
        if (targetUserId == Guid.Empty)
        {
            throw new DomainValidationException("Ідентифікатор цільового користувача не може бути порожнім.");
        }

        var actor = await EnsureActiveUserAsync(actorUserId, cancellationToken);

        if (actorUserId != targetUserId && actor.Role != UserRole.Admin)
        {
            throw new ForbiddenException("Недостатньо прав для виконання дії над іншим користувачем.");
        }

        return actor;
    }
}
