using Microsoft.EntityFrameworkCore;
using OnlineLibrary.Api.Data;
using OnlineLibrary.Api.Models;

namespace OnlineLibrary.Api.Repositories;

public sealed class GenreRepository(AppDbContext dbContext) : IGenreRepository
{
    public async Task<IReadOnlyList<Genre>> GetAllAsync(bool rootsOnly, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Genres.AsNoTracking();

        if (rootsOnly)
        {
            query = query.Where(g => g.ParentGenreId == null);
        }

        return await query
            .OrderBy(g => g.Title)
            .ToListAsync(cancellationToken);
    }

    public Task<Genre?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.Genres.FirstOrDefaultAsync(g => g.Id == id, cancellationToken);
    }

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.Genres
            .AsNoTracking()
            .AnyAsync(g => g.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<GenreTreeRow>> GetFullTreeRowsAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Database
            .SqlQuery<GenreTreeRow>($"""
                WITH RECURSIVE genre_tree AS (
                    SELECT g.id, g.parent_genre_id, g.title, g.description, 0 AS depth
                    FROM genre AS g
                    WHERE g.parent_genre_id IS NULL
                    UNION ALL
                    SELECT c.id, c.parent_genre_id, c.title, c.description, gt.depth + 1 AS depth
                    FROM genre AS c
                    INNER JOIN genre_tree AS gt ON c.parent_genre_id = gt.id
                )
                SELECT id, parent_genre_id, title, description, depth
                FROM genre_tree
                ORDER BY depth, title
                """)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<GenreTreeRow>> GetSubtreeRowsAsync(Guid rootId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Database
            .SqlQuery<GenreTreeRow>($"""
                WITH RECURSIVE genre_tree AS (
                    SELECT g.id, g.parent_genre_id, g.title, g.description, 0 AS depth
                    FROM genre AS g
                    WHERE g.id = {rootId}
                    UNION ALL
                    SELECT c.id, c.parent_genre_id, c.title, c.description, gt.depth + 1 AS depth
                    FROM genre AS c
                    INNER JOIN genre_tree AS gt ON c.parent_genre_id = gt.id
                )
                SELECT id, parent_genre_id, title, description, depth
                FROM genre_tree
                ORDER BY depth, title
                """)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> IsDescendantAsync(Guid genreId, Guid candidateParentId, CancellationToken cancellationToken = default)
    {
        // UNION prevents infinite recursion on cyclic data
        return dbContext.Database
            .SqlQuery<bool>($"""
                WITH RECURSIVE descendants AS (
                    SELECT g.id AS "Id"
                    FROM genre AS g
                    WHERE g.parent_genre_id = {genreId}
                    UNION
                    SELECT c.id AS "Id"
                    FROM genre AS c
                    INNER JOIN descendants AS d ON c.parent_genre_id = d."Id"
                )
                SELECT EXISTS (
                    SELECT 1
                    FROM descendants
                    WHERE "Id" = {candidateParentId}
                ) AS "Value"
                """)
            .SingleAsync(cancellationToken);
    }

    public async Task<Genre> AddAsync(Genre genre, CancellationToken cancellationToken = default)
    {
        dbContext.Genres.Add(genre);
        await dbContext.SaveChangesAsync(cancellationToken);
        return genre;
    }

    public async Task<Genre> UpdateAsync(Genre genre, CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
        return genre;
    }

    public async Task DeleteAsync(Genre genre, CancellationToken cancellationToken = default)
    {
        dbContext.Genres.Remove(genre);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
