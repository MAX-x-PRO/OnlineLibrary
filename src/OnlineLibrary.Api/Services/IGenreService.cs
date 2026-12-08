using OnlineLibrary.Api.DTOs.Genres;

namespace OnlineLibrary.Api.Services;

public interface IGenreService
{
    Task<IReadOnlyList<GenreDto>> GetAllAsync(bool rootsOnly, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GenreTreeNodeDto>> GetFullTreeAsync(CancellationToken cancellationToken = default);
    Task<GenreTreeNodeDto> GetSubtreeByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<GenreDto> CreateAsync(CreateGenreRequest request, CancellationToken cancellationToken = default);
    Task<GenreDto> UpdateAsync(Guid id, UpdateGenreRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, Guid actorUserId, CancellationToken cancellationToken = default);
}
