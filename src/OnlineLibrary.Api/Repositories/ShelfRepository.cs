using Microsoft.EntityFrameworkCore;
using OnlineLibrary.Api.Data;
using OnlineLibrary.Api.Exceptions;
using OnlineLibrary.Api.Models;

namespace OnlineLibrary.Api.Repositories;

public sealed class ShelfRepository(AppDbContext dbContext) : IShelfRepository
{
    public async Task<IReadOnlyList<Shelf>> GetShelvesAsync(
        Guid? userId,
        bool? systemOnly,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Shelf> query = dbContext.Shelves
            .AsNoTracking()
            .Where(s => s.UserId == null || dbContext.Users.Any(u => u.Id == s.UserId))
            .Include(s => s.BooksOnShelf)
            .ThenInclude(bs => bs.Book);

        if (userId.HasValue)
        {
            query = query.Where(s => s.UserId == userId.Value);
        }

        if (systemOnly == true)
        {
            query = query.Where(s => s.UserId == null);
        }
        else if (systemOnly == false)
        {
            query = query.Where(s => s.UserId != null);
        }

        return await query
            .OrderByDescending(s => s.UserId == null)
            .ThenByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<Shelf?> GetByIdAsync(
        Guid id,
        bool includeBooks,
        bool asNoTracking,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Shelf> query = dbContext.Shelves
            .Where(s => s.UserId == null || dbContext.Users.Any(u => u.Id == s.UserId));

        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        if (includeBooks)
        {
            query = query
                .Include(s => s.BooksOnShelf)
                .ThenInclude(bs => bs.Book);
        }

        return query.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public Task<Book?> GetActiveBookAsync(string isbn, CancellationToken cancellationToken = default)
    {
        return dbContext.Books
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Isbn == isbn, cancellationToken);
    }

    public async Task<Shelf> AddAsync(Shelf shelf, CancellationToken cancellationToken = default)
    {
        dbContext.Shelves.Add(shelf);
        await dbContext.SaveChangesAsync(cancellationToken);
        return shelf;
    }

    public async Task<Shelf> UpdateAsync(Shelf shelf, CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
        return shelf;
    }

    public async Task AddBookToShelfAsync(
        BookOnShelf entry,
        Shelf shelfToTouch,
        CancellationToken cancellationToken = default)
    {
        dbContext.BooksOnShelves.Add(entry);
        shelfToTouch.UpdatedAt = entry.AddedAt;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveBookFromShelfAsync(
        Guid shelfId,
        string bookIsbn,
        Shelf shelfToTouch,
        CancellationToken cancellationToken = default)
    {
        var entry = await dbContext.BooksOnShelves
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(bs => bs.ShelfId == shelfId && bs.BookIsbn == bookIsbn, cancellationToken)
            ?? throw new NotFoundException($"Книгу з ISBN '{bookIsbn}' не знайдено на полиці '{shelfId}'.");

        dbContext.BooksOnShelves.Remove(entry);
        shelfToTouch.UpdatedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task HardDeleteAsync(Shelf shelf, CancellationToken cancellationToken = default)
    {
        dbContext.Shelves.Remove(shelf);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
