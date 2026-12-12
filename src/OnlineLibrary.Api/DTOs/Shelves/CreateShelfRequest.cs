using System.ComponentModel.DataAnnotations;

namespace OnlineLibrary.Api.DTOs.Shelves;

public sealed record CreateShelfRequest
{
    [Required(ErrorMessage = "Ідентифікатор виконавця є обов'язковим.")]
    public Guid ActorUserId { get; init; }

    [Required(ErrorMessage = "Назва полиці є обов'язковою.")]
    [StringLength(150, MinimumLength = 1, ErrorMessage = "Назва полиці має містити від 1 до 150 символів.")]
    public string Title { get; init; } = string.Empty;

    [MaxLength(2000, ErrorMessage = "Опис полиці не може перевищувати 2000 символів.")]
    public string? Description { get; init; }

    public bool IsSystem { get; init; } = false;
}
