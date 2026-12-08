namespace OnlineLibrary.Api.DTOs.Genres;

public sealed record GenreDto(
    Guid Id,
    Guid? ParentGenreId,
    string Title,
    string? Description);

public sealed record GenreTreeNodeDto(
    Guid Id,
    Guid? ParentGenreId,
    string Title,
    string? Description,
    int Depth,
    IReadOnlyList<GenreTreeNodeDto> Children);
