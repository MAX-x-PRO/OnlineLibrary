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

    public async Task UpdateWithOptimisticLockAsync(
        string isbn,
        int expectedVersion,
        BookUpdateData updateData,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var book = await GetByIsbnWithRelationsAsync(isbn, asNoTracking: false, cancellationToken)
            ?? throw new NotFoundException($"Активну книгу з ISBN '{isbn}' не знайдено.");

        EnsureExpectedVersion(book, expectedVersion);

        var now = DateTimeOffset.UtcNow;

        // force WHERE version = @expectedVersion on UPDATE
        dbContext.Entry(book).Property(b => b.Version).OriginalValue = expectedVersion;
        book.Title = updateData.Title;
        book.Status = updateData.Status;
        book.SubscriptionLevel = updateData.SubscriptionLevel;
        book.UpdatedAt = now;
        book.Version = expectedVersion + 1;

        if (book.Metadata is null)
        {
            book.Metadata = new BookMetadata
            {
                BookIsbn = book.Isbn,
                Description = updateData.Description,
                PublicationDate = updateData.PublicationDate,
                Pages = updateData.Pages,
                Language = updateData.Language
            };
            dbContext.BookMetadata.Add(book.Metadata);
        }
        else
        {
            book.Metadata.Description = updateData.Description;
            book.Metadata.PublicationDate = updateData.PublicationDate;
            book.Metadata.Pages = updateData.Pages;
            book.Metadata.Language = updateData.Language;
        }

        var targetAuthorIds = updateData.AuthorIds.ToHashSet();
        var authorsToRemove = book.BookAuthors.Where(ba => !targetAuthorIds.Contains(ba.UserId)).ToList();
        if (authorsToRemove.Count > 0)
        {
            dbContext.BookAuthors.RemoveRange(authorsToRemove);
        }

        var existingAuthorIds = book.BookAuthors.Select(ba => ba.UserId).ToHashSet();
        foreach (var authorId in targetAuthorIds.Where(id => !existingAuthorIds.Contains(id)))
        {
            dbContext.BookAuthors.Add(new BookAuthor
            {
                Id = Guid.NewGuid(),
                UserId = authorId,
                BookIsbn = book.Isbn
            });
        }

        var targetGenreIds = updateData.GenreIds.ToHashSet();
        var genresToRemove = book.BookGenres.Where(bg => !targetGenreIds.Contains(bg.GenreId)).ToList();
        if (genresToRemove.Count > 0)
        {
            dbContext.BookGenres.RemoveRange(genresToRemove);
        }

        var existingGenreIds = book.BookGenres.Select(bg => bg.GenreId).ToHashSet();
        foreach (var genreId in targetGenreIds.Where(id => !existingGenreIds.Contains(id)))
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

    public async Task ChangeStatusWithOptimisticLockAsync(
        string isbn,
        int expectedVersion,
        BookStatus newStatus,
        DateOnly? publicationDate,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var book = await dbContext.Books
            .Include(b => b.Metadata)
            .FirstOrDefaultAsync(b => b.Isbn == isbn, cancellationToken)
            ?? throw new NotFoundException($"Активну книгу з ISBN '{isbn}' не знайдено.");

        EnsureExpectedVersion(book, expectedVersion);

        var now = DateTimeOffset.UtcNow;
        dbContext.Entry(book).Property(b => b.Version).OriginalValue = expectedVersion;
        book.Status = newStatus;
        book.UpdatedAt = now;
        book.Version = expectedVersion + 1;

        if (book.Metadata is not null && publicationDate.HasValue)
        {
            book.Metadata.PublicationDate = publicationDate.Value;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task DeleteHybridAsync(string isbn, CancellationToken cancellationToken = default)
    {
        var book = await dbContext.Books
            .FirstOrDefaultAsync(b => b.Isbn == isbn, cancellationToken)
            ?? throw new NotFoundException($"Активну книгу з ISBN '{isbn}' не знайдено.");

        if (book.Status == BookStatus.Draft)
        {
            dbContext.Books.Remove(book);
        }
        else
        {
            var now = DateTimeOffset.UtcNow;
            book.DeletedAt = now;
            book.UpdatedAt = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static void EnsureExpectedVersion(Book book, int expectedVersion)
    {
        if (book.Version != expectedVersion)
        {
            throw new ConflictException(
                $"Версія книги '{book.Isbn}' застаріла (очікувалась {expectedVersion}, поточна {book.Version}). Оновіть дані та повторіть спробу.");
        }
    }

    private static IQueryable<Book> ApplySorting(IQueryable<Book> query, string sortBy, bool descending)
    {
        return (sortBy.ToLowerInvariant(), descending) switch
        {
            ("title", false) => query.OrderBy(b => b.Title).ThenBy(b => b.Isbn),
            ("title", true) => query.OrderByDescending(b => b.Title).ThenBy(b => b.Isbn),
            ("publicationdate", false) => query.OrderBy(b => b.Metadata!.PublicationDate).ThenBy(b => b.Isbn),
            ("publicationdate", true) => query.OrderByDescending(b => b.Metadata!.PublicationDate).ThenBy(b => b.Isbn),
            ("pages", false) => query.OrderBy(b => b.Metadata!.Pages).ThenBy(b => b.Isbn),
            ("pages", true) => query.OrderByDescending(b => b.Metadata!.Pages).ThenBy(b => b.Isbn),
            (_, false) => query.OrderBy(b => b.CreatedAt).ThenBy(b => b.Isbn),
            _ => query.OrderByDescending(b => b.CreatedAt).ThenBy(b => b.Isbn)
        };
    }

    private static string EscapeLikePattern(string value)
    {
        return value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
    }
}
