using System.ComponentModel.DataAnnotations;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.DTOs.Subscriptions;

public sealed record CreateAuthorSubscriptionRequest
{
    [Required(ErrorMessage = "Ідентифікатор виконавця є обов'язковим.")]
    public Guid ActorUserId { get; init; }

    [Required(ErrorMessage = "Ідентифікатор підписника є обов'язковим.")]
    public Guid SubscriberId { get; init; }

    [Required(ErrorMessage = "Ідентифікатор автора є обов'язковим.")]
    public Guid SubscribedOnId { get; init; }

    public NotificationSetting NotificationSettings { get; init; } = NotificationSetting.All;
}
