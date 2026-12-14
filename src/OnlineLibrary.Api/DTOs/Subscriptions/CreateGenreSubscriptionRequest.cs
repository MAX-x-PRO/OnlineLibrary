using System.ComponentModel.DataAnnotations;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.DTOs.Subscriptions;

public sealed record CreateGenreSubscriptionRequest
{
    [Required(ErrorMessage = "Ідентифікатор виконавця є обов'язковим.")]
    public Guid ActorUserId { get; init; }

    [Required(ErrorMessage = "Ідентифікатор підписника є обов'язковим.")]
    public Guid SubscriberId { get; init; }

    [Required(ErrorMessage = "Ідентифікатор жанру є обов'язковим.")]
    public Guid GenreId { get; init; }

    public NotificationSetting NotificationSettings { get; init; } = NotificationSetting.All;
}
