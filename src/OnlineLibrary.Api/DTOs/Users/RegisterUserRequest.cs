using System.ComponentModel.DataAnnotations;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.DTOs.Users;

public class RegisterUserRequest
{
    [Required(ErrorMessage = "Нікнейм є обов'язковим.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Нікнейм має містити від 3 до 50 символів.")]
    public string Nickname { get; set; } = string.Empty;

    [Required(ErrorMessage = "Електронна пошта є обов'язковою.")]
    [EmailAddress(ErrorMessage = "Вкажіть коректну адресу електронної пошти.")]
    [MaxLength(255, ErrorMessage = "Електронна пошта не може перевищувати 255 символів.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Пароль є обов'язковим.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Пароль має містити від 8 до 100 символів.")]
    public string Password { get; set; } = string.Empty;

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

    public SubscriptionPlan Plan { get; set; } = SubscriptionPlan.Basic;

    [Range(1, 24, ErrorMessage = "Тривалість підписки має бути від 1 до 24 місяців.")]
    public int DurationMonths { get; set; } = 1;
}
