using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.DTOs.Books;

public record BookAuthorDto(
    Guid UserId,
    string Nickname);

public record BookGenreItemDto(
    Guid GenreId,
    string Title);

public record BookMetadataDto(
    string? Description,
    DateOnly? PublicationDate,
    int? Pages,
    BookLanguage Language);

public record BookSummaryDto(
    string Isbn,
    string Title,
    BookStatus Status,
    SubscriptionLevel SubscriptionLevel,
    BookLanguage Language,
    int? Pages,
    DateOnly? PublicationDate,
    int Version,
    DateTimeOffset CreatedAt,
    IReadOnlyList<BookAuthorDto> Authors,
    IReadOnlyList<BookGenreItemDto> Genres);

public record BookDetailsDto(
    string Isbn,
    string Title,
    BookStatus Status,
    SubscriptionLevel SubscriptionLevel,
    int Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    BookMetadataDto Metadata,
    IReadOnlyList<BookAuthorDto> Authors,
    IReadOnlyList<BookGenreItemDto> Genres);
