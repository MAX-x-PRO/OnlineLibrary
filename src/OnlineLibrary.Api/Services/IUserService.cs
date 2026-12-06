using OnlineLibrary.Api.DTOs.Common;
using OnlineLibrary.Api.DTOs.Users;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Services;

public interface IUserService
{
    Task<UserDetailsDto> RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<UserSummaryDto>> GetPagedAsync(
        UserRole? role,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<UserDetailsDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<UserProfileDto> UpdateProfileAsync(
        Guid targetUserId,
        UpdateUserProfileRequest request,
        CancellationToken cancellationToken = default);
    Task<UserSubscriptionDto> UpdateSubscriptionAsync(
        Guid targetUserId,
        UpdateUserSubscriptionRequest request,
        CancellationToken cancellationToken = default);
    Task<UserDetailsDto> UpdateRoleAsync(
        Guid targetUserId,
        UpdateUserRoleRequest request,
        CancellationToken cancellationToken = default);
    Task SoftDeleteAsync(Guid targetUserId, Guid actorUserId, CancellationToken cancellationToken = default);
}
