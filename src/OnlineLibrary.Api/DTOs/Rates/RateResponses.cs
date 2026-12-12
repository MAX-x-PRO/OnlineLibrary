using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.DTOs.Rates;

public record RateDto(
    Guid Id,
    Guid UserId,
    string UserNickname,
    string BookIsbn,
    RateType Type,
    RateStatus Status,
    int? Rating,
    string? Text,
    int Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
