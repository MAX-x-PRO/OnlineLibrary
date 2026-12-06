using System.ComponentModel.DataAnnotations;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.DTOs.Users;

public class UpdateUserRoleRequest
{
    [Required(ErrorMessage = "Ідентифікатор адміністратора є обов'язковим.")]
    public Guid AdminActorId { get; set; }

    public UserRole NewRole { get; set; }
}
