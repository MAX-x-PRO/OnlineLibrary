using System.ComponentModel.DataAnnotations;

namespace OnlineLibrary.Api.DTOs.Rates;

public sealed class UpdateRateRequest
{
    [Required(ErrorMessage = "Необхідно вказати ідентифікатор користувача.")]
    public Guid ActorUserId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Очікувана версія відгуку має бути не меншою за 1.")]
    public int ExpectedVersion { get; set; }

    [MaxLength(10000, ErrorMessage = "Текст відгуку не може перевищувати 10 000 символів.")]
    public string? Text { get; set; }

    [Range(1, 5, ErrorMessage = "Оцінка має бути в межах від 1 до 5.")]
    public int? Rating { get; set; }
}
