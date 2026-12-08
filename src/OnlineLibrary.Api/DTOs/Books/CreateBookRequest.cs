using System.ComponentModel.DataAnnotations;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.DTOs.Books;

public sealed class CreateBookRequest
{
    [Required(ErrorMessage = "Необхідно вказати ідентифікатор виконавця.")]
    public Guid ActorUserId { get; set; }

    [Required(ErrorMessage = "ISBN книги є обов'язковим.")]
    [StringLength(20, MinimumLength = 10, ErrorMessage = "ISBN має містити від 10 до 20 символів.")]
    public string Isbn { get; set; } = string.Empty;

    [Required(ErrorMessage = "Назва книги є обов'язковою.")]
    [StringLength(255, MinimumLength = 1, ErrorMessage = "Назва книги має містити від 1 до 255 символів.")]
    public string Title { get; set; } = string.Empty;

    public BookStatus Status { get; set; } = BookStatus.Draft;

    public SubscriptionLevel SubscriptionLevel { get; set; } = SubscriptionLevel.Guest;

    [MaxLength(10000, ErrorMessage = "Опис книги не може перевищувати 10 000 символів.")]
    public string? Description { get; set; }

    public DateOnly? PublicationDate { get; set; }

    [Range(1, 50000, ErrorMessage = "Кількість сторінок має бути в межах від 1 до 50 000.")]
    public int? Pages { get; set; }

    public BookLanguage Language { get; set; } = BookLanguage.Uk;

    [Required(ErrorMessage = "Потрібно вказати щонайменше одного автора книги.")]
    [MinLength(1, ErrorMessage = "Книга повинна мати щонайменше одного автора.")]
    public IReadOnlyList<Guid> AuthorIds { get; set; } = [];

    [Required(ErrorMessage = "Потрібно вказати щонайменше один жанр книги.")]
    [MinLength(1, ErrorMessage = "Книга повинна належати щонайменше до одного жанру.")]
    public IReadOnlyList<Guid> GenreIds { get; set; } = [];
}
