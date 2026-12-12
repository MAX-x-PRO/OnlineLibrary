using System.ComponentModel.DataAnnotations;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.DTOs.Rates;

public sealed class ModerateRateRequest
{
    [Required(ErrorMessage = "Необхідно вказати ідентифікатор модератора.")]
    public Guid ModeratorUserId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Очікувана версія відгуку має бути не меншою за 1.")]
    public int ExpectedVersion { get; set; }

    public RateStatus NewStatus { get; set; }
}
