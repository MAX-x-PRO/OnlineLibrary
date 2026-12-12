using OnlineLibrary.Api.DTOs.Shelves;

namespace OnlineLibrary.Api.Services;

public interface IShelfService
{
    Task<IReadOnlyList<ShelfSummaryDto>> GetShelvesAsync(
        Guid? userId,
        bool? systemOnly,
        CancellationToken cancellationToken = default);

    Task<ShelfDetailsDto> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<ShelfDetailsDto> CreateAsync(
        CreateShelfRequest request,
        CancellationToken cancellationToken = default);

    Task<ShelfDetailsDto> UpdateAsync(
        Guid id,
        UpdateShelfRequest request,
        CancellationToken cancellationToken = default);

    Task<ShelfDetailsDto> AddBookAsync(
        Guid shelfId,
        AddBookToShelfRequest request,
        CancellationToken cancellationToken = default);

    Task RemoveBookAsync(
        Guid shelfId,
        string bookIsbn,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid id,
        Guid actorUserId,
        CancellationToken cancellationToken = default);
}
