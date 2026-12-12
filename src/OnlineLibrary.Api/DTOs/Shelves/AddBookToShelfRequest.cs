using System.ComponentModel.DataAnnotations;

namespace OnlineLibrary.Api.DTOs.Shelves;

public sealed record AddBookToShelfRequest
{
    [Required(ErrorMessage = "Ідентифікатор виконавця є обов'язковим.")]
    public Guid ActorUserId { get; init; }

    [Required(ErrorMessage = "ISBN книги є обов'язковим.")]
    [StringLength(20, MinimumLength = 10, ErrorMessage = "ISBN книги має містити від 10 до 20 символів.")]
    public string BookIsbn { get; init; } = string.Empty;
}
