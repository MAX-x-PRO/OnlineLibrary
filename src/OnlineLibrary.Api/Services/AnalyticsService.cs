using OnlineLibrary.Api.DTOs.Analytics;
using OnlineLibrary.Api.Exceptions;
using OnlineLibrary.Api.Mappers;
using OnlineLibrary.Api.Repositories;

namespace OnlineLibrary.Api.Services;

public sealed class AnalyticsService(IAnalyticsRepository analyticsRepository) : IAnalyticsService
{
    private const int MaxMonthsSpan = 60;

    public async Task<IReadOnlyList<TopBookByRootGenreDto>> GetTopBooksByRootGenreAsync(
        TopBooksByRootGenreQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.TopN is < 1 or > 20)
        {
            throw new DomainValidationException("Параметр 'topN' має бути в межах від 1 до 20.");
        }

        if (query.MinRatings < 1)
        {
            throw new DomainValidationException("Параметр 'minRatings' має бути не меншим за 1.");
        }

        var rows = await analyticsRepository.GetTopBooksByRootGenreAsync(
            query.TopN,
            query.MinRatings,
            cancellationToken);

        return rows.Select(r => r.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<AuthorAnalyticsDto>> GetAuthorAnalyticsAsync(
        AuthorAnalyticsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.MinPublishedBooks < 0)
        {
            throw new DomainValidationException("Параметр 'minPublishedBooks' не може бути від'ємним.");
        }

        var rows = await analyticsRepository.GetAuthorAnalyticsAsync(
            query.MinPublishedBooks,
            cancellationToken);

        return rows.Select(r => r.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<MonthlyDynamicsDto>> GetMonthlyDynamicsAsync(
        MonthlyDynamicsQuery query,
        CancellationToken cancellationToken = default)
    {
        var currentUtcMonth = new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);

        var rawTo = query.ToMonth.HasValue
            ? new DateOnly(query.ToMonth.Value.Year, query.ToMonth.Value.Month, 1)
            : (query.FromMonth.HasValue && new DateOnly(query.FromMonth.Value.Year, query.FromMonth.Value.Month, 1) > currentUtcMonth
                ? new DateOnly(query.FromMonth.Value.Year, query.FromMonth.Value.Month, 1)
                : currentUtcMonth);

        var rawFrom = query.FromMonth.HasValue
            ? new DateOnly(query.FromMonth.Value.Year, query.FromMonth.Value.Month, 1)
            : rawTo.AddMonths(-5);

        if (rawFrom > rawTo)
        {
            throw new DomainValidationException("Початковий місяць діапазону не може бути пізнішим за кінцевий.");
        }

        var monthsCount = (rawTo.Year - rawFrom.Year) * 12 + (rawTo.Month - rawFrom.Month) + 1;
        if (monthsCount > MaxMonthsSpan)
        {
            throw new DomainValidationException($"Діапазон помісячної аналітики не може перевищувати {MaxMonthsSpan} місяців.");
        }

        var rows = await analyticsRepository.GetMonthlyDynamicsAsync(rawFrom, rawTo, cancellationToken);
        return rows.Select(r => r.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<CatalogMatrixDto>> GetCatalogMatrixAsync(
        CatalogMatrixQuery query,
        CancellationToken cancellationToken = default)
    {
        var rows = await analyticsRepository.GetCatalogMatrixAsync(query.IncludeDrafts, cancellationToken);
        return rows.Select(r => r.ToDto()).ToList();
    }
}
