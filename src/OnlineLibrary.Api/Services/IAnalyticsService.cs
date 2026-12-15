using OnlineLibrary.Api.DTOs.Analytics;

namespace OnlineLibrary.Api.Services;

public interface IAnalyticsService
{
    Task<IReadOnlyList<TopBookByRootGenreDto>> GetTopBooksByRootGenreAsync(
        TopBooksByRootGenreQuery query,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuthorAnalyticsDto>> GetAuthorAnalyticsAsync(
        AuthorAnalyticsQuery query,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MonthlyDynamicsDto>> GetMonthlyDynamicsAsync(
        MonthlyDynamicsQuery query,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CatalogMatrixDto>> GetCatalogMatrixAsync(
        CatalogMatrixQuery query,
        CancellationToken cancellationToken = default);
}
