using System.ComponentModel.DataAnnotations;

namespace OnlineLibrary.Api.DTOs.Genres;

public sealed record CreateGenreRequest
{
    [Required(ErrorMessage = "Ідентифікатор виконавця є обов'язковим.")]
    public Guid ActorUserId { get; init; }

    [Required(ErrorMessage = "Назва жанру є обов'язковою.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Назва жанру має містити від 2 до 100 символів.")]
    public string Title { get; init; } = string.Empty;

    [MaxLength(2000, ErrorMessage = "Опис жанру не може перевищувати 2000 символів.")]
    public string? Description { get; init; }

    public Guid? ParentGenreId { get; init; }
}
