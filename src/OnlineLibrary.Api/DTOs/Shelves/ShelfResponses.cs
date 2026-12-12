using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.DTOs.Shelves;

public sealed record ShelfSummaryDto(
    Guid Id,
    Guid? UserId,
    bool IsSystem,
    string Title,
    string? Description,
    int BookCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record ShelfBookItemDto(
    string BookIsbn,
    string Title,
    BookStatus Status,
    SubscriptionLevel SubscriptionLevel,
    DateTimeOffset AddedAt);

public sealed record ShelfDetailsDto(
    Guid Id,
    Guid? UserId,
    bool IsSystem,
    string Title,
    string? Description,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<ShelfBookItemDto> Books);
