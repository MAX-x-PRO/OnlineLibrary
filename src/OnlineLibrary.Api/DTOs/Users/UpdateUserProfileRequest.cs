using System.ComponentModel.DataAnnotations;

namespace OnlineLibrary.Api.DTOs.Users;

public class UpdateUserProfileRequest
{
    [Required(ErrorMessage = "Ідентифікатор ініціатора дії є обов'язковим.")]
    public Guid ActorUserId { get; set; }

    [MaxLength(100, ErrorMessage = "Ім'я не може перевищувати 100 символів.")]
    public string? Name { get; set; }

    [MaxLength(100, ErrorMessage = "Прізвище не може перевищувати 100 символів.")]
    public string? Surname { get; set; }

    [MaxLength(20, ErrorMessage = "Номер телефону не може перевищувати 20 символів.")]
    public string? Phone { get; set; }

    [MaxLength(2048, ErrorMessage = "URL аватара не може перевищувати 2048 символів.")]
    public string? AvatarImageUrl { get; set; }

    [MaxLength(4000, ErrorMessage = "Опис профілю не може перевищувати 4000 символів.")]
    public string? ProfileDescription { get; set; }
}
