using OnlineLibrary.Api.Models;

namespace OnlineLibrary.Api.Repositories;

public sealed class GenreTreeRow
{
    public Guid Id { get; set; }
    public Guid? ParentGenreId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Depth { get; set; }
}

public interface IGenreRepository
{
    Task<IReadOnlyList<Genre>> GetAllAsync(bool rootsOnly, CancellationToken cancellationToken = default);
    Task<Genre?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GenreTreeRow>> GetFullTreeRowsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GenreTreeRow>> GetSubtreeRowsAsync(Guid rootId, CancellationToken cancellationToken = default);
    Task<bool> IsDescendantAsync(Guid genreId, Guid candidateParentId, CancellationToken cancellationToken = default);
    Task<Genre> AddAsync(Genre genre, CancellationToken cancellationToken = default);
    Task<Genre> UpdateAsync(Genre genre, CancellationToken cancellationToken = default);
    Task DeleteAsync(Genre genre, CancellationToken cancellationToken = default);
}
