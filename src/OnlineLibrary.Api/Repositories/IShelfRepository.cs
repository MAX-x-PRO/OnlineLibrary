using OnlineLibrary.Api.Models;

namespace OnlineLibrary.Api.Repositories;

public interface IShelfRepository
{
    Task<IReadOnlyList<Shelf>> GetShelvesAsync(
        Guid? userId,
        bool? systemOnly,
        CancellationToken cancellationToken = default);

    Task<Shelf?> GetByIdAsync(
        Guid id,
        bool includeBooks,
        bool asNoTracking,
        CancellationToken cancellationToken = default);

    Task<Book?> GetActiveBookAsync(
        string isbn,
        CancellationToken cancellationToken = default);

    Task<Shelf> AddAsync(
        Shelf shelf,
        CancellationToken cancellationToken = default);

    Task<Shelf> UpdateAsync(
        Shelf shelf,
        CancellationToken cancellationToken = default);

    Task AddBookToShelfAsync(
        BookOnShelf entry,
        Shelf shelfToTouch,
        CancellationToken cancellationToken = default);

    Task RemoveBookFromShelfAsync(
        Guid shelfId,
        string bookIsbn,
        Shelf shelfToTouch,
        CancellationToken cancellationToken = default);

    Task HardDeleteAsync(
        Shelf shelf,
        CancellationToken cancellationToken = default);
}
