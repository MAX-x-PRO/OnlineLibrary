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

    public async Task<(IReadOnlyList<Book> Items, int TotalCount, IReadOnlyDictionary<Guid, string> AuthorNicknames)> GetCatalogPagedAsync(
        BookCatalogFilter filter,
        CancellationToken cancellationToken = default)
    {
        var baseQuery = dbContext.Books.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var escaped = EscapeLikePattern(filter.Search.Trim());
            var pattern = $"%{escaped}%";
            baseQuery = baseQuery.Where(b => EF.Functions.ILike(b.Title, pattern, "\\"));
        }

        if (filter.Status.HasValue)
        {
            baseQuery = baseQuery.Where(b => b.Status == filter.Status.Value);
        }

        if (filter.SubscriptionLevel.HasValue)
        {
            baseQuery = baseQuery.Where(b => b.SubscriptionLevel == filter.SubscriptionLevel.Value);
        }

        if (filter.Language.HasValue)
        {
            baseQuery = baseQuery.Where(b => b.Metadata != null && b.Metadata.Language == filter.Language.Value);
        }

        if (filter.MinPages.HasValue)
        {
            baseQuery = baseQuery.Where(b => b.Metadata != null && b.Metadata.Pages >= filter.MinPages.Value);
        }

        if (filter.MaxPages.HasValue)
        {
            baseQuery = baseQuery.Where(b => b.Metadata != null && b.Metadata.Pages <= filter.MaxPages.Value);
        }

        if (filter.PublishedFrom.HasValue)
        {
            baseQuery = baseQuery.Where(b => b.Metadata != null && b.Metadata.PublicationDate >= filter.PublishedFrom.Value);
        }

        if (filter.PublishedTo.HasValue)
        {
            baseQuery = baseQuery.Where(b => b.Metadata != null && b.Metadata.PublicationDate <= filter.PublishedTo.Value);
        }

        if (filter.AuthorId.HasValue)
        {
            var authorId = filter.AuthorId.Value;
            baseQuery = baseQuery.Where(b => b.BookAuthors.Any(ba => ba.UserId == authorId));
        }

        if (filter.GenreIds is { Count: > 0 })
        {
            var genreIds = filter.GenreIds;
            baseQuery = baseQuery.Where(b => b.BookGenres.Any(bg => genreIds.Contains(bg.GenreId)));
        }

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        if (totalCount == 0)
        {
            return ([], 0, new Dictionary<Guid, string>());
        }

        var orderedQuery = ApplySorting(baseQuery, filter.SortBy, filter.Descending);

        var items = await orderedQuery
            .Include(b => b.Metadata)
            .Include(b => b.BookAuthors)
            .Include(b => b.BookGenres)
                .ThenInclude(bg => bg.Genre)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        var authorIds = items
            .SelectMany(b => b.BookAuthors)
            .Select(ba => ba.UserId)
            .Distinct()
            .ToList();

        var authorNicknames = await GetAuthorNicknamesAsync(authorIds, cancellationToken);
        return (items, totalCount, authorNicknames);
    }

    public async Task CreateWithDetailsAsync(
        Book book,
        BookMetadata metadata,
        IReadOnlyCollection<Guid> authorIds,
        IReadOnlyCollection<Guid> genreIds,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        dbContext.Books.Add(book);
        dbContext.BookMetadata.Add(metadata);

        foreach (var authorId in authorIds)
        {
            dbContext.BookAuthors.Add(new BookAuthor
            {
                Id = Guid.NewGuid(),
                UserId = authorId,
                BookIsbn = book.Isbn
            });
        }

        foreach (var genreId in genreIds)
        {
            dbContext.BookGenres.Add(new BookGenre
            {
                Id = Guid.NewGuid(),
                BookIsbn = book.Isbn,
                GenreId = genreId
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
