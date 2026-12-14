using System.ComponentModel.DataAnnotations;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.DTOs.Subscriptions;

public sealed record UpdateSubscriptionNotificationsRequest
{
    [Required(ErrorMessage = "Ідентифікатор виконавця є обов'язковим.")]
    public Guid ActorUserId { get; init; }

    public NotificationSetting NotificationSettings { get; init; }
}
