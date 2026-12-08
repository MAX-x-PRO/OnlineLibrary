using OnlineLibrary.Api.DTOs.Genres;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Repositories;

namespace OnlineLibrary.Api.Mappers;

public static class GenreMapper
{
    public static GenreDto ToDto(this Genre genre)
    {
        return new GenreDto(
            genre.Id,
            genre.ParentGenreId,
            genre.Title,
            genre.Description);
    }

    public static IReadOnlyList<GenreTreeNodeDto> BuildTree(
        IReadOnlyList<GenreTreeRow> rows,
        Guid? rootParentId = null)
    {
        if (rows.Count == 0)
        {
            return [];
        }

        var roots = new List<GenreTreeRow>();
        var childrenByParent = new Dictionary<Guid, List<GenreTreeRow>>();

        foreach (var row in rows)
        {
            if (row.ParentGenreId is null)
            {
                roots.Add(row);
                continue;
            }

            if (!childrenByParent.TryGetValue(row.ParentGenreId.Value, out var children))
            {
                children = [];
                childrenByParent[row.ParentGenreId.Value] = children;
            }

            children.Add(row);
        }

        var initialRows = rootParentId is null
            ? roots
            : childrenByParent.TryGetValue(rootParentId.Value, out var subtreeRoots)
                ? subtreeRoots
                : [];

        var visited = new HashSet<Guid>();
        return BuildLevel(initialRows, childrenByParent, visited);
    }

    private static IReadOnlyList<GenreTreeNodeDto> BuildLevel(
        IReadOnlyList<GenreTreeRow> currentRows,
        IReadOnlyDictionary<Guid, List<GenreTreeRow>> childrenByParent,
        HashSet<Guid> visited)
    {
        var result = new List<GenreTreeNodeDto>(currentRows.Count);

        foreach (var row in currentRows
            .OrderBy(r => r.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(r => r.Id))
        {
            if (!visited.Add(row.Id))
            {
                continue;
            }

            IReadOnlyList<GenreTreeNodeDto> childNodes = childrenByParent.TryGetValue(row.Id, out var childRows)
                ? BuildLevel(childRows, childrenByParent, visited)
                : [];

            result.Add(new GenreTreeNodeDto(
                row.Id,
                row.ParentGenreId,
                row.Title,
                row.Description,
                row.Depth,
                childNodes));
        }

        return result;
    }
}
