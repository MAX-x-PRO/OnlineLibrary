using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Repositories;

public sealed record BookCatalogFilter(
    string? Search,
    BookStatus? Status,
    SubscriptionLevel? SubscriptionLevel,
    BookLanguage? Language,
    IReadOnlyCollection<Guid>? GenreIds,
    Guid? AuthorId,
    int? MinPages,
    int? MaxPages,
    DateOnly? PublishedFrom,
    DateOnly? PublishedTo,
    string SortBy,
    bool Descending,
    int Page,
    int PageSize);

public sealed record BookUpdateData(
    string Title,
    BookStatus Status,
    SubscriptionLevel SubscriptionLevel,
    string? Description,
    DateOnly? PublicationDate,
    int? Pages,
    BookLanguage Language,
    IReadOnlyCollection<Guid> AuthorIds,
    IReadOnlyCollection<Guid> GenreIds);

public interface IBookRepository
{
    Task<HashSet<Guid>> GetActiveAuthorIdsAsync(
        IReadOnlyCollection<Guid> candidateIds,
        CancellationToken cancellationToken = default);

    Task<HashSet<Guid>> GetExistingGenreIdsAsync(
        IReadOnlyCollection<Guid> candidateIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, string>> GetAuthorNicknamesAsync(
        IReadOnlyCollection<Guid> authorIds,
        CancellationToken cancellationToken = default);

    Task<Book?> GetByIsbnWithRelationsAsync(
        string isbn,
        bool asNoTracking = true,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Book> Items, int TotalCount, IReadOnlyDictionary<Guid, string> AuthorNicknames)> GetCatalogPagedAsync(
        BookCatalogFilter filter,
        CancellationToken cancellationToken = default);

    Task CreateWithDetailsAsync(
        Book book,
        BookMetadata metadata,
        IReadOnlyCollection<Guid> authorIds,
        IReadOnlyCollection<Guid> genreIds,
        CancellationToken cancellationToken = default);

    Task UpdateWithOptimisticLockAsync(
        string isbn,
        int expectedVersion,
        BookUpdateData updateData,
        CancellationToken cancellationToken = default);

    Task ChangeStatusWithOptimisticLockAsync(
        string isbn,
        int expectedVersion,
        BookStatus newStatus,
        DateOnly? publicationDate,
        CancellationToken cancellationToken = default);

    Task DeleteHybridAsync(
        string isbn,
        CancellationToken cancellationToken = default);
}
