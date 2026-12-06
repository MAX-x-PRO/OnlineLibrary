using OnlineLibrary.Api.DTOs.Users;
using OnlineLibrary.Api.Models;

namespace OnlineLibrary.Api.Mappers;

public static class UserMapper
{
    public static UserSummaryDto ToSummaryDto(this User user) =>
        new(
            user.Id,
            user.Nickname,
            user.Email,
            user.Role,
            user.CreatedAt);

    public static UserProfileDto ToProfileDto(this UserProfile profile) =>
        new(
            profile.UserId,
            profile.Name,
            profile.Surname,
            profile.Phone,
            profile.AvatarImageUrl,
            profile.ProfileDescription,
            profile.UpdatedAt);

    public static UserSubscriptionDto ToSubscriptionDto(this UserSubscription subscription) =>
        new(
            subscription.UserId,
            subscription.Plan,
            subscription.SubscriptionDate,
            subscription.NextPay,
            subscription.UpdatedAt,
            subscription.Version);

    public static UserDetailsDto ToDetailsDto(this User user) =>
        new(
            user.Id,
            user.Nickname,
            user.Email,
            user.Role,
            user.CreatedAt,
            user.UpdatedAt,
            user.Profile?.ToProfileDto(),
            user.Subscription?.ToSubscriptionDto());
}
