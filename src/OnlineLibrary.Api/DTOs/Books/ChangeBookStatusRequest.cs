using System.ComponentModel.DataAnnotations;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.DTOs.Books;

public sealed class ChangeBookStatusRequest
{
    [Required(ErrorMessage = "Необхідно вказати ідентифікатор виконавця.")]
    public Guid ActorUserId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Очікувана версія запису має бути додатним числом.")]
    public int ExpectedVersion { get; set; }

    public BookStatus NewStatus { get; set; }
}
