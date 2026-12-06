using System.ComponentModel.DataAnnotations;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.DTOs.Users;

public class UpdateUserSubscriptionRequest
{
    [Required(ErrorMessage = "Ідентифікатор ініціатора дії є обов'язковим.")]
    public Guid ActorUserId { get; set; }

    public SubscriptionPlan Plan { get; set; }

    [Range(1, 24, ErrorMessage = "Тривалість підписки має бути від 1 до 24 місяців.")]
    public int DurationMonths { get; set; } = 1;
}
