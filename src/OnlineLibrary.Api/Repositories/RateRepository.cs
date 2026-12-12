using Microsoft.EntityFrameworkCore;
using OnlineLibrary.Api.Data;
using OnlineLibrary.Api.Exceptions;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Repositories;

public sealed class RateRepository(AppDbContext dbContext) : IRateRepository
{
    public async Task<IReadOnlyDictionary<Guid, string>> GetUserNicknamesAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        if (userIds.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        return await dbContext.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new { u.Id, u.Nickname })
            .ToDictionaryAsync(u => u.Id, u => u.Nickname, cancellationToken);
    }

    public Task<Book?> GetActiveBookAsync(
        string isbn,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Books
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Isbn == isbn, cancellationToken);
    }

    public Task<Rate?> GetByIdAsync(
        Guid id,
        bool asNoTracking = true,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Rate> query = ActiveRates();
        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        return query.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<(IReadOnlyList<Rate> Items, int TotalCount)> GetApprovedByBookPagedAsync(
        string bookIsbn,
        RateType? type,
        string sortBy,
        bool descending,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var baseQuery = ActiveRates()
            .AsNoTracking()
            .Where(r => r.BookIsbn == bookIsbn && r.Status == RateStatus.Approved);

        if (type.HasValue)
        {
            baseQuery = baseQuery.Where(r => r.Type == type.Value);
        }

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        if (totalCount == 0)
        {
            return ([], 0);
        }

        var orderedQuery = ApplyBookRatesSorting(baseQuery, sortBy, descending);

        var items = await orderedQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<Rate> Items, int TotalCount)> GetByUserPagedAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var baseQuery = ActiveRates()
            .AsNoTracking()
            .Where(r => r.UserId == userId);

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        if (totalCount == 0)
        {
            return ([], 0);
        }

        var items = await baseQuery
            .OrderByDescending(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<Rate> Items, int TotalCount)> GetModerationQueuePagedAsync(
        RateStatus status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var baseQuery = ActiveRates()
            .AsNoTracking()
            .Where(r => r.Status == status);

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        if (totalCount == 0)
        {
            return ([], 0);
        }

        var orderedQuery = status == RateStatus.Pending
            ? baseQuery.OrderBy(r => r.CreatedAt).ThenBy(r => r.Id)
            : baseQuery.OrderByDescending(r => r.CreatedAt).ThenBy(r => r.Id);

        var items = await orderedQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task AddAsync(Rate rate, CancellationToken cancellationToken = default)
    {
        dbContext.Rates.Add(rate);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Rate> UpdateContentWithOptimisticLockAsync(
        Guid id,
        int expectedVersion,
        string? text,
        int? rating,
        RateStatus resultingStatus,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var rate = await ActiveRates()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Активний відгук з ідентифікатором '{id}' не знайдено.");

        EnsureExpectedVersion(rate, expectedVersion);

        dbContext.Entry(rate).Property(r => r.Version).OriginalValue = expectedVersion;
        rate.Text = text;
        rate.Rating = rating;
        rate.Status = resultingStatus;
        rate.UpdatedAt = DateTimeOffset.UtcNow;
        rate.Version = expectedVersion + 1;

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return rate;
    }

    public async Task<Rate> ModerateWithOptimisticLockAsync(
        Guid id,
        int expectedVersion,
        RateStatus newStatus,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var rate = await ActiveRates()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Активний відгук з ідентифікатором '{id}' не знайдено.");

        EnsureExpectedVersion(rate, expectedVersion);

        dbContext.Entry(rate).Property(r => r.Version).OriginalValue = expectedVersion;
        rate.Status = newStatus;
        rate.UpdatedAt = DateTimeOffset.UtcNow;
        rate.Version = expectedVersion + 1;

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return rate;
    }

    public async Task SoftDeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var rate = await ActiveRates()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Активний відгук з ідентифікатором '{id}' не знайдено.");

        var now = DateTimeOffset.UtcNow;
        rate.DeletedAt = now;
        rate.UpdatedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // exclude rates of soft-deleted books via Books filter
    private IQueryable<Rate> ActiveRates()
    {
        return dbContext.Rates.Where(r => dbContext.Books.Any(b => b.Isbn == r.BookIsbn));
    }

    private static IQueryable<Rate> ApplyBookRatesSorting(
        IQueryable<Rate> query,
        string sortBy,
        bool descending)
    {
        return (sortBy.ToLowerInvariant(), descending) switch
        {
            ("rating", false) => query
                .OrderByDescending(r => r.Rating.HasValue)
                .ThenBy(r => r.Rating)
                .ThenBy(r => r.Id),
            ("rating", true) => query
                .OrderByDescending(r => r.Rating.HasValue)
                .ThenByDescending(r => r.Rating)
                .ThenBy(r => r.Id),
            (_, false) => query.OrderBy(r => r.CreatedAt).ThenBy(r => r.Id),
            _ => query.OrderByDescending(r => r.CreatedAt).ThenBy(r => r.Id)
        };
    }

    private static void EnsureExpectedVersion(Rate rate, int expectedVersion)
    {
        if (rate.Version != expectedVersion)
        {
            throw new ConflictException(
                $"Версія відгуку '{rate.Id}' застаріла (очікувалась {expectedVersion}, поточна {rate.Version}). Оновіть дані та повторіть спробу.");
        }
    }
}
