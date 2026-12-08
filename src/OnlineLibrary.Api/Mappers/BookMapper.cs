using OnlineLibrary.Api.DTOs.Books;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Mappers;

public static class BookMapper
{
    public static BookMetadataDto ToMetadataDto(this BookMetadata? metadata)
    {
        if (metadata is null)
        {
            return new BookMetadataDto(null, null, null, BookLanguage.Uk);
        }

        return new BookMetadataDto(
            metadata.Description,
            metadata.PublicationDate,
            metadata.Pages,
            metadata.Language);
    }

    public static BookSummaryDto ToSummaryDto(
        this Book book,
        IReadOnlyDictionary<Guid, string> authorNicknames)
    {
        return new BookSummaryDto(
            book.Isbn,
            book.Title,
            book.Status,
            book.SubscriptionLevel,
            book.Metadata?.Language ?? BookLanguage.Uk,
            book.Metadata?.Pages,
            book.Metadata?.PublicationDate,
            book.Version,
            book.CreatedAt,
            MapAuthors(book.BookAuthors, authorNicknames),
            MapGenres(book.BookGenres));
    }

    public static BookDetailsDto ToDetailsDto(
        this Book book,
        IReadOnlyDictionary<Guid, string> authorNicknames)
    {
        return new BookDetailsDto(
            book.Isbn,
            book.Title,
            book.Status,
            book.SubscriptionLevel,
            book.Version,
            book.CreatedAt,
            book.UpdatedAt,
            book.Metadata.ToMetadataDto(),
            MapAuthors(book.BookAuthors, authorNicknames),
            MapGenres(book.BookGenres));
    }

    private static IReadOnlyList<BookAuthorDto> MapAuthors(
        ICollection<BookAuthor> bookAuthors,
        IReadOnlyDictionary<Guid, string> authorNicknames)
    {
        return bookAuthors
            .Select(ba => new BookAuthorDto(
                ba.UserId,
                authorNicknames.TryGetValue(ba.UserId, out var nickname) ? nickname : "unknown"))
            .OrderBy(a => a.Nickname, StringComparer.OrdinalIgnoreCase)
            .ThenBy(a => a.UserId)
            .ToList();
    }

    private static IReadOnlyList<BookGenreItemDto> MapGenres(ICollection<BookGenre> bookGenres)
    {
        return bookGenres
            .Where(bg => bg.Genre is not null)
            .Select(bg => new BookGenreItemDto(bg.GenreId, bg.Genre!.Title))
            .OrderBy(g => g.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(g => g.GenreId)
            .ToList();
    }
}
