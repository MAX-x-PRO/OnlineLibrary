using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.DTOs.Users;

public record UserSummaryDto(
    Guid Id,
    string Nickname,
    string Email,
    UserRole Role,
    DateTimeOffset CreatedAt);

public record UserProfileDto(
    Guid UserId,
    string? Name,
    string? Surname,
    string? Phone,
    string? AvatarImageUrl,
    string? ProfileDescription,
    DateTimeOffset UpdatedAt);

public record UserSubscriptionDto(
    Guid UserId,
    SubscriptionPlan Plan,
    DateTimeOffset? SubscriptionDate,
    DateTimeOffset? NextPay,
    DateTimeOffset UpdatedAt,
    int Version);

public record UserDetailsDto(
    Guid Id,
    string Nickname,
    string Email,
    UserRole Role,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    UserProfileDto? Profile,
    UserSubscriptionDto? Subscription);
