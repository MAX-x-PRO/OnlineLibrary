using OnlineLibrary.Api.DTOs.Rates;
using OnlineLibrary.Api.Models;

namespace OnlineLibrary.Api.Mappers;

public static class RateMapper
{
    public static RateDto ToDto(this Rate rate, string userNickname)
    {
        return new RateDto(
            rate.Id,
            rate.UserId,
            userNickname,
            rate.BookIsbn,
            rate.Type,
            rate.Status,
            rate.Rating,
            rate.Text,
            rate.Version,
            rate.CreatedAt,
            rate.UpdatedAt);
    }

    public static IReadOnlyList<RateDto> ToDtoList(
        this IReadOnlyList<Rate> rates,
        IReadOnlyDictionary<Guid, string> userNicknames)
    {
        return rates
            .Select(rate => rate.ToDto(
                userNicknames.TryGetValue(rate.UserId, out var nickname) ? nickname : "unknown"))
            .ToList();
    }
}
