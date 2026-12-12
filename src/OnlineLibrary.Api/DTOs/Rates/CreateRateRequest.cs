using System.ComponentModel.DataAnnotations;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.DTOs.Rates;

public sealed class CreateRateRequest
{
    [Required(ErrorMessage = "Необхідно вказати ідентифікатор користувача.")]
    public Guid ActorUserId { get; set; }

    [Required(ErrorMessage = "ISBN книги є обов'язковим.")]
    [StringLength(20, MinimumLength = 10, ErrorMessage = "ISBN книги має містити від 10 до 20 символів.")]
    public string BookIsbn { get; set; } = string.Empty;

    public RateType Type { get; set; } = RateType.Comment;

    [MaxLength(10000, ErrorMessage = "Текст відгуку не може перевищувати 10 000 символів.")]
    public string? Text { get; set; }

    [Range(1, 5, ErrorMessage = "Оцінка має бути в межах від 1 до 5.")]
    public int? Rating { get; set; }
}
