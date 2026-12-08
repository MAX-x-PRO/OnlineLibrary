using Microsoft.EntityFrameworkCore;
using OnlineLibrary.Api.Data;
using OnlineLibrary.Api.Exceptions;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Repositories;

public sealed class BookRepository(AppDbContext dbContext) : IBookRepository
{
    public async Task<HashSet<Guid>> GetActiveAuthorIdsAsync(
        IReadOnlyCollection<Guid> candidateIds,
        CancellationToken cancellationToken = default)
    {
        if (candidateIds.Count == 0)
        {
            return [];
        }

        var existing = await dbContext.Users
            .AsNoTracking()
            .Where(u => candidateIds.Contains(u.Id))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        return existing.ToHashSet();
    }

    public async Task<HashSet<Guid>> GetExistingGenreIdsAsync(
        IReadOnlyCollection<Guid> candidateIds,
        CancellationToken cancellationToken = default)
    {
        if (candidateIds.Count == 0)
        {
            return [];
        }

        var existing = await dbContext.Genres
            .AsNoTracking()
            .Where(g => candidateIds.Contains(g.Id))
            .Select(g => g.Id)
            .ToListAsync(cancellationToken);

        return existing.ToHashSet();
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetAuthorNicknamesAsync(
        IReadOnlyCollection<Guid> authorIds,
        CancellationToken cancellationToken = default)
    {
        if (authorIds.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        return await dbContext.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(u => authorIds.Contains(u.Id))
            .Select(u => new { u.Id, u.Nickname })
            .ToDictionaryAsync(u => u.Id, u => u.Nickname, cancellationToken);
    }

    public Task<Book?> GetByIsbnWithRelationsAsync(
        string isbn,
        bool asNoTracking = true,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Book> query = dbContext.Books
            .Include(b => b.Metadata)
            .Include(b => b.BookAuthors)
            .Include(b => b.BookGenres)
                .ThenInclude(bg => bg.Genre);

        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        return query.FirstOrDefaultAsync(b => b.Isbn == isbn, cancellationToken);
    }
}
