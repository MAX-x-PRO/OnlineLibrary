using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.DTOs.Books;

public sealed class BookCatalogQuery
{
    public string? Search { get; init; }
    public BookStatus? Status { get; init; }
    public SubscriptionLevel? SubscriptionLevel { get; init; }
    public BookLanguage? Language { get; init; }
    public Guid? GenreId { get; init; }
    public bool IncludeSubgenres { get; init; } = true;
    public Guid? AuthorId { get; init; }
    public int? MinPages { get; init; }
    public int? MaxPages { get; init; }
    public DateOnly? PublishedFrom { get; init; }
    public DateOnly? PublishedTo { get; init; }
    public string SortBy { get; init; } = "createdAt";
    public string SortDirection { get; init; } = "desc";
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}
