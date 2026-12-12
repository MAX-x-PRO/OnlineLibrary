using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Repositories;

public interface IRateRepository
{
    Task<IReadOnlyDictionary<Guid, string>> GetUserNicknamesAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default);

    Task<Book?> GetActiveBookAsync(
        string isbn,
        CancellationToken cancellationToken = default);

    Task<Rate?> GetByIdAsync(
        Guid id,
        bool asNoTracking = true,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Rate> Items, int TotalCount)> GetApprovedByBookPagedAsync(
        string bookIsbn,
        RateType? type,
        string sortBy,
        bool descending,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Rate> Items, int TotalCount)> GetByUserPagedAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Rate> Items, int TotalCount)> GetModerationQueuePagedAsync(
        RateStatus status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task AddAsync(Rate rate, CancellationToken cancellationToken = default);

    Task<Rate> UpdateContentWithOptimisticLockAsync(
        Guid id,
        int expectedVersion,
        string? text,
        int? rating,
        RateStatus resultingStatus,
        CancellationToken cancellationToken = default);

    Task<Rate> ModerateWithOptimisticLockAsync(
        Guid id,
        int expectedVersion,
        RateStatus newStatus,
        CancellationToken cancellationToken = default);

    Task SoftDeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
