using OnlineLibrary.Api.DTOs.Shelves;
using OnlineLibrary.Api.Exceptions;
using OnlineLibrary.Api.Mappers;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;
using OnlineLibrary.Api.Repositories;

namespace OnlineLibrary.Api.Services;

public sealed class ShelfService(IShelfRepository shelfRepository, IActorGuard actorGuard) : IShelfService
{
    public async Task<IReadOnlyList<ShelfSummaryDto>> GetShelvesAsync(
        Guid? userId,
        bool? systemOnly,
        CancellationToken cancellationToken = default)
    {
        if (userId.HasValue && systemOnly == true)
        {
            throw new DomainValidationException(
                "Не можна одночасно фільтрувати за власником полиці та прапорцем лише системних полиць.");
        }

        if (userId.HasValue && userId.Value == Guid.Empty)
        {
            throw new DomainValidationException("Ідентифікатор користувача не може бути порожнім.");
        }

        var shelves = await shelfRepository.GetShelvesAsync(userId, systemOnly, cancellationToken);
        return shelves.Select(s => s.ToSummaryDto()).ToList();
    }

    public async Task<ShelfDetailsDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureValidShelfId(id);

        var shelf = await shelfRepository.GetByIdAsync(id, includeBooks: true, asNoTracking: true, cancellationToken)
            ?? throw new NotFoundException($"Полицю з ідентифікатором '{id}' не знайдено.");

        return shelf.ToDetailsDto();
    }

    public async Task<ShelfDetailsDto> CreateAsync(CreateShelfRequest request, CancellationToken cancellationToken = default)
    {
        Guid? ownerUserId;
        if (request.IsSystem)
        {
            await actorGuard.EnsureModeratorOrAdminAsync(request.ActorUserId, cancellationToken);
            ownerUserId = null;
        }
        else
        {
            var actor = await actorGuard.EnsureActiveUserAsync(request.ActorUserId, cancellationToken);
            ownerUserId = actor.Id;
        }

        var title = NormalizeAndValidateTitle(request.Title);
        var description = NormalizeDescription(request.Description);
        var now = DateTimeOffset.UtcNow;

        var shelf = new Shelf
        {
            UserId = ownerUserId,
            Title = title,
            Description = description,
            CreatedAt = now,
            UpdatedAt = now
        };

        var created = await shelfRepository.AddAsync(shelf, cancellationToken);
        return created.ToDetailsDto();
    }

    public async Task<ShelfDetailsDto> UpdateAsync(
        Guid id,
        UpdateShelfRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureValidShelfId(id);

        var shelf = await shelfRepository.GetByIdAsync(id, includeBooks: false, asNoTracking: false, cancellationToken)
            ?? throw new NotFoundException($"Полицю з ідентифікатором '{id}' не знайдено.");

        await EnsureCanManageShelfAsync(request.ActorUserId, shelf, cancellationToken);

        shelf.Title = NormalizeAndValidateTitle(request.Title);
        shelf.Description = NormalizeDescription(request.Description);
        shelf.UpdatedAt = DateTimeOffset.UtcNow;

        await shelfRepository.UpdateAsync(shelf, cancellationToken);

        var refreshed = await shelfRepository.GetByIdAsync(id, includeBooks: true, asNoTracking: true, cancellationToken)
            ?? throw new NotFoundException($"Полицю з ідентифікатором '{id}' не знайдено.");

        return refreshed.ToDetailsDto();
    }

    public async Task<ShelfDetailsDto> AddBookAsync(
        Guid shelfId,
        AddBookToShelfRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureValidShelfId(shelfId);

        var shelf = await shelfRepository.GetByIdAsync(shelfId, includeBooks: false, asNoTracking: false, cancellationToken)
            ?? throw new NotFoundException($"Полицю з ідентифікатором '{shelfId}' не знайдено.");

        await EnsureCanManageShelfAsync(request.ActorUserId, shelf, cancellationToken);

        var normalizedIsbn = NormalizeAndValidateIsbn(request.BookIsbn);
        var book = await shelfRepository.GetActiveBookAsync(normalizedIsbn, cancellationToken)
            ?? throw new NotFoundException($"Активну книгу з ISBN '{normalizedIsbn}' не знайдено.");

        if (book.Status == BookStatus.Draft)
        {
            throw new ConflictException("Неопубліковану чернетку книги не можна додати на полицю.");
        }

        var entry = new BookOnShelf
        {
            ShelfId = shelf.Id,
            BookIsbn = book.Isbn,
            AddedAt = DateTimeOffset.UtcNow
        };

        await shelfRepository.AddBookToShelfAsync(entry, shelf, cancellationToken);

        var refreshed = await shelfRepository.GetByIdAsync(shelfId, includeBooks: true, asNoTracking: true, cancellationToken)
            ?? throw new NotFoundException($"Полицю з ідентифікатором '{shelfId}' не знайдено.");

        return refreshed.ToDetailsDto();
    }

    public async Task RemoveBookAsync(
        Guid shelfId,
        string bookIsbn,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        EnsureValidShelfId(shelfId);

        var shelf = await shelfRepository.GetByIdAsync(shelfId, includeBooks: false, asNoTracking: false, cancellationToken)
            ?? throw new NotFoundException($"Полицю з ідентифікатором '{shelfId}' не знайдено.");

        await EnsureCanManageShelfAsync(actorUserId, shelf, cancellationToken);

        var normalizedIsbn = NormalizeAndValidateIsbn(bookIsbn);
        await shelfRepository.RemoveBookFromShelfAsync(shelf.Id, normalizedIsbn, shelf, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        EnsureValidShelfId(id);

        var shelf = await shelfRepository.GetByIdAsync(id, includeBooks: false, asNoTracking: false, cancellationToken)
            ?? throw new NotFoundException($"Полицю з ідентифікатором '{id}' не знайдено.");

        await EnsureCanManageShelfAsync(actorUserId, shelf, cancellationToken);

        await shelfRepository.HardDeleteAsync(shelf, cancellationToken);
    }

    private async Task EnsureCanManageShelfAsync(Guid actorUserId, Shelf shelf, CancellationToken cancellationToken)
    {
        if (shelf.UserId is null)
        {
            await actorGuard.EnsureModeratorOrAdminAsync(actorUserId, cancellationToken);
        }
        else
        {
            await actorGuard.EnsureSelfOrAdminAsync(actorUserId, shelf.UserId.Value, cancellationToken);
        }
    }

    private static void EnsureValidShelfId(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new DomainValidationException("Ідентифікатор полиці не може бути порожнім.");
        }
    }

    private static string NormalizeAndValidateTitle(string title)
    {
        var normalized = title?.Trim() ?? string.Empty;
        if (normalized.Length is < 1 or > 150)
        {
            throw new DomainValidationException("Назва полиці має містити від 1 до 150 символів.");
        }

        return normalized;
    }

    private static string? NormalizeDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        var normalized = description.Trim();
        if (normalized.Length > 2000)
        {
            throw new DomainValidationException("Опис полиці не може перевищувати 2000 символів.");
        }

        return normalized;
    }

    private static string NormalizeAndValidateIsbn(string isbn)
    {
        var normalized = isbn?.Trim() ?? string.Empty;
        if (normalized.Length is < 10 or > 20)
        {
            throw new DomainValidationException("ISBN книги має містити від 10 до 20 символів.");
        }

        return normalized;
    }
}
