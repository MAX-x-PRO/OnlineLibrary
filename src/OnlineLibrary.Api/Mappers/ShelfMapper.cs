using OnlineLibrary.Api.DTOs.Shelves;
using OnlineLibrary.Api.Models;

namespace OnlineLibrary.Api.Mappers;

public static class ShelfMapper
{
    public static ShelfSummaryDto ToSummaryDto(this Shelf shelf)
    {
        return new ShelfSummaryDto(
            shelf.Id,
            shelf.UserId,
            IsSystem: shelf.UserId is null,
            shelf.Title,
            shelf.Description,
            BookCount: shelf.BooksOnShelf.Count(bs => bs.Book is not null),
            shelf.CreatedAt,
            shelf.UpdatedAt);
    }

    public static ShelfDetailsDto ToDetailsDto(this Shelf shelf)
    {
        var books = shelf.BooksOnShelf
            .Where(bs => bs.Book is not null)
            .OrderByDescending(bs => bs.AddedAt)
            .ThenBy(bs => bs.BookIsbn, StringComparer.Ordinal)
            .Select(bs => new ShelfBookItemDto(
                bs.BookIsbn,
                bs.Book!.Title,
                bs.Book.Status,
                bs.Book.SubscriptionLevel,
                bs.AddedAt))
            .ToList();

        return new ShelfDetailsDto(
            shelf.Id,
            shelf.UserId,
            IsSystem: shelf.UserId is null,
            shelf.Title,
            shelf.Description,
            shelf.CreatedAt,
            shelf.UpdatedAt,
            books);
    }
}
