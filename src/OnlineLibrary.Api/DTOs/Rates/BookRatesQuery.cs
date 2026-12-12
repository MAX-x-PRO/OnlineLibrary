using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.DTOs.Rates;

public sealed class BookRatesQuery
{
    public RateType? Type { get; init; }
    public string SortBy { get; init; } = "createdAt";
    public string SortDirection { get; init; } = "desc";
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}
