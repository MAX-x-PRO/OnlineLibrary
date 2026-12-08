using OnlineLibrary.Api.DTOs.Genres;
using OnlineLibrary.Api.Exceptions;
using OnlineLibrary.Api.Mappers;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Repositories;

namespace OnlineLibrary.Api.Services;

public sealed class GenreService(IGenreRepository genreRepository, IActorGuard actorGuard) : IGenreService
{
    public async Task<IReadOnlyList<GenreDto>> GetAllAsync(bool rootsOnly, CancellationToken cancellationToken = default)
    {
        var genres = await genreRepository.GetAllAsync(rootsOnly, cancellationToken);
        return genres.Select(g => g.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<GenreTreeNodeDto>> GetFullTreeAsync(CancellationToken cancellationToken = default)
    {
        var rows = await genreRepository.GetFullTreeRowsAsync(cancellationToken);
        return GenreMapper.BuildTree(rows);
    }

    public async Task<GenreTreeNodeDto> GetSubtreeByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureValidGenreId(id);

        var rows = await genreRepository.GetSubtreeRowsAsync(id, cancellationToken);
        if (rows.Count == 0)
        {
            throw new NotFoundException($"Жанр із ідентифікатором '{id}' не знайдено.");
        }

        var rootRow = rows.FirstOrDefault(r => r.Id == id) ?? rows[0];
        var tree = GenreMapper.BuildTree(rows, rootRow.ParentGenreId);
        return tree[0];
    }

    public async Task<GenreDto> CreateAsync(CreateGenreRequest request, CancellationToken cancellationToken = default)
    {
        await actorGuard.EnsureModeratorOrAdminAsync(request.ActorUserId, cancellationToken);

        var title = NormalizeTitle(request.Title);
        var description = NormalizeDescription(request.Description);

        if (request.ParentGenreId.HasValue)
        {
            await EnsureParentExistsAsync(request.ParentGenreId.Value, cancellationToken);
        }

        var genre = new Genre
        {
            Title = title,
            Description = description,
            ParentGenreId = request.ParentGenreId
        };

        var created = await genreRepository.AddAsync(genre, cancellationToken);
        return created.ToDto();
    }

    public async Task<GenreDto> UpdateAsync(Guid id, UpdateGenreRequest request, CancellationToken cancellationToken = default)
    {
        await actorGuard.EnsureModeratorOrAdminAsync(request.ActorUserId, cancellationToken);
        EnsureValidGenreId(id);

        var genre = await genreRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Жанр із ідентифікатором '{id}' не знайдено.");

        var title = NormalizeTitle(request.Title);
        var description = NormalizeDescription(request.Description);

        if (request.ParentGenreId.HasValue)
        {
            var parentId = request.ParentGenreId.Value;

            if (parentId == Guid.Empty)
            {
                throw new DomainValidationException("Некоректний ідентифікатор батьківського жанру.");
            }

            if (parentId == id)
            {
                throw new DomainValidationException("Жанр не може бути батьківським сам для себе.");
            }

            if (!await genreRepository.ExistsAsync(parentId, cancellationToken))
            {
                throw new NotFoundException($"Батьківський жанр із ідентифікатором '{parentId}' не знайдено.");
            }

            if (await genreRepository.IsDescendantAsync(id, parentId, cancellationToken))
            {
                throw new DomainValidationException("Неможливо змінити батьківський жанр: обраний жанр є піджанром поточного, що призведе до циклу в ієрархії.");
            }
        }

        genre.Title = title;
        genre.Description = description;
        genre.ParentGenreId = request.ParentGenreId;

        var updated = await genreRepository.UpdateAsync(genre, cancellationToken);
        return updated.ToDto();
    }

    public async Task DeleteAsync(Guid id, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        await actorGuard.EnsureModeratorOrAdminAsync(actorUserId, cancellationToken);
        EnsureValidGenreId(id);

        var genre = await genreRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Жанр із ідентифікатором '{id}' не знайдено.");

        await genreRepository.DeleteAsync(genre, cancellationToken);
    }

    private async Task EnsureParentExistsAsync(Guid parentGenreId, CancellationToken cancellationToken)
    {
        if (parentGenreId == Guid.Empty)
        {
            throw new DomainValidationException("Некоректний ідентифікатор батьківського жанру.");
        }

        if (!await genreRepository.ExistsAsync(parentGenreId, cancellationToken))
        {
            throw new NotFoundException($"Батьківський жанр із ідентифікатором '{parentGenreId}' не знайдено.");
        }
    }

    private static void EnsureValidGenreId(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new DomainValidationException("Некоректний ідентифікатор жанру.");
        }
    }

    private static string NormalizeTitle(string title)
    {
        var normalized = title?.Trim() ?? string.Empty;
        if (normalized.Length is < 2 or > 100)
        {
            throw new DomainValidationException("Назва жанру має містити від 2 до 100 символів.");
        }

        return normalized;
    }

    private static string? NormalizeDescription(string? description)
    {
        return string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }
}
