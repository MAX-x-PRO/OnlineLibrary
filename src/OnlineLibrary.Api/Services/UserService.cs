using OnlineLibrary.Api.DTOs.Common;
using OnlineLibrary.Api.DTOs.Users;
using OnlineLibrary.Api.Exceptions;
using OnlineLibrary.Api.Mappers;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;
using OnlineLibrary.Api.Repositories;

namespace OnlineLibrary.Api.Services;

public class UserService(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IActorGuard actorGuard) : IUserService
{
    private const int MinNicknameLength = 3;
    private const int MaxNicknameLength = 50;
    private const int MinPasswordLength = 8;
    private const int MaxPageSize = 100;
    private const int MinDurationMonths = 1;
    private const int MaxDurationMonths = 24;

    public async Task<UserDetailsDto> RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken = default)
    {
        var nickname = request.Nickname?.Trim() ?? string.Empty;
        if (nickname.Length < MinNicknameLength || nickname.Length > MaxNicknameLength)
        {
            throw new DomainValidationException($"Нікнейм має містити від {MinNicknameLength} до {MaxNicknameLength} символів.");
        }

        var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        var atIndex = email.IndexOf('@');
        if (email.Length == 0 || email.Length > 255 || atIndex <= 1 || atIndex == email.Length - 1)
        {
            throw new DomainValidationException("Вкажіть коректну адресу електронної пошти.");
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < MinPasswordLength)
        {
            throw new DomainValidationException($"Пароль має містити щонайменше {MinPasswordLength} символів.");
        }

        if (!Enum.IsDefined(request.Plan))
        {
            throw new DomainValidationException("Вказано непідтримуваний тарифний план підписки.");
        }

        if (request.Plan == SubscriptionPlan.Premium &&
            request.DurationMonths is < MinDurationMonths or > MaxDurationMonths)
        {
            throw new DomainValidationException($"Тривалість преміум-підписки має бути від {MinDurationMonths} до {MaxDurationMonths} місяців.");
        }

        var now = DateTimeOffset.UtcNow;
        var userId = Guid.NewGuid();

        var user = new User
        {
            Id = userId,
            Nickname = nickname,
            Email = email,
            PassHash = passwordHasher.HashPassword(request.Password),
            Role = UserRole.User,
            CreatedAt = now,
            UpdatedAt = now
        };

        var profile = new UserProfile
        {
            UserId = userId,
            Name = NormalizeOptionalText(request.Name),
            Surname = NormalizeOptionalText(request.Surname),
            Phone = NormalizeOptionalText(request.Phone),
            AvatarImageUrl = NormalizeOptionalText(request.AvatarImageUrl),
            ProfileDescription = NormalizeOptionalText(request.ProfileDescription),
            UpdatedAt = now
        };

        var subscription = new UserSubscription
        {
            UserId = userId,
            Plan = request.Plan,
            SubscriptionDate = request.Plan == SubscriptionPlan.Premium ? now : null,
            NextPay = request.Plan == SubscriptionPlan.Premium ? now.AddMonths(request.DurationMonths) : null,
            UpdatedAt = now,
            Version = 1
        };

        user.Profile = profile;
        user.Subscription = subscription;

        await userRepository.CreateWithProfileAndSubscriptionAsync(user, profile, subscription, cancellationToken);

        return user.ToDetailsDto();
    }

    public async Task<PagedResult<UserSummaryDto>> GetPagedAsync(
        UserRole? role,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
        {
            throw new DomainValidationException("Номер сторінки має бути не менше 1.");
        }

        if (pageSize is < 1 or > MaxPageSize)
        {
            throw new DomainValidationException($"Розмір сторінки має бути в діапазоні від 1 до {MaxPageSize}.");
        }

        if (role.HasValue && !Enum.IsDefined(role.Value))
        {
            throw new DomainValidationException("Вказано некоректну роль користувача для фільтрації.");
        }

        var (items, totalCount) = await userRepository.GetPagedAsync(role, search, page, pageSize, cancellationToken);
        var mapped = items.Select(u => u.ToSummaryDto()).ToList();

        return new PagedResult<UserSummaryDto>(mapped, page, pageSize, totalCount);
    }

    public async Task<UserDetailsDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            throw new DomainValidationException("Ідентифікатор користувача не може бути порожнім.");
        }

        var user = await userRepository.GetDetailsByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Активного користувача з ідентифікатором '{id}' не знайдено.");

        return user.ToDetailsDto();
    }

    public async Task<UserProfileDto> UpdateProfileAsync(
        Guid targetUserId,
        UpdateUserProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        await actorGuard.EnsureSelfOrAdminAsync(request.ActorUserId, targetUserId, cancellationToken);

        var profile = await userRepository.UpdateProfileAsync(
            targetUserId,
            NormalizeOptionalText(request.Name),
            NormalizeOptionalText(request.Surname),
            NormalizeOptionalText(request.Phone),
            NormalizeOptionalText(request.AvatarImageUrl),
            NormalizeOptionalText(request.ProfileDescription),
            cancellationToken);

        return profile.ToProfileDto();
    }

    public async Task<UserSubscriptionDto> UpdateSubscriptionAsync(
        Guid targetUserId,
        UpdateUserSubscriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        await actorGuard.EnsureSelfOrAdminAsync(request.ActorUserId, targetUserId, cancellationToken);

        if (!Enum.IsDefined(request.Plan))
        {
            throw new DomainValidationException("Вказано непідтримуваний тарифний план підписки.");
        }

        if (request.Plan == SubscriptionPlan.Premium &&
            request.DurationMonths is < MinDurationMonths or > MaxDurationMonths)
        {
            throw new DomainValidationException($"Тривалість преміум-підписки має бути від {MinDurationMonths} до {MaxDurationMonths} місяців.");
        }

        var subscription = await userRepository.UpdateSubscriptionWithLockAsync(
            targetUserId,
            request.Plan,
            request.DurationMonths,
            cancellationToken);

        return subscription.ToSubscriptionDto();
    }

    public async Task<UserDetailsDto> UpdateRoleAsync(
        Guid targetUserId,
        UpdateUserRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        await actorGuard.EnsureAdminAsync(request.AdminActorId, cancellationToken);

        if (!Enum.IsDefined(request.NewRole))
        {
            throw new DomainValidationException("Вказано непідтримувану роль користувача.");
        }

        await actorGuard.EnsureActiveUserAsync(targetUserId, cancellationToken);

        if (request.AdminActorId == targetUserId && request.NewRole != UserRole.Admin)
        {
            throw new ConflictException("Адміністратор не може самостійно знизити власну роль.");
        }

        var updatedUser = await userRepository.UpdateRoleAsync(targetUserId, request.NewRole, cancellationToken);
        return updatedUser.ToDetailsDto();
    }

    public async Task SoftDeleteAsync(Guid targetUserId, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        await actorGuard.EnsureSelfOrAdminAsync(actorUserId, targetUserId, cancellationToken);
        await actorGuard.EnsureActiveUserAsync(targetUserId, cancellationToken);

        await userRepository.SoftDeleteAsync(targetUserId, cancellationToken);
    }

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
