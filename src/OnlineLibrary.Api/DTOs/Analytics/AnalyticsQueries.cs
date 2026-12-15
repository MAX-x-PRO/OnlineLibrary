namespace OnlineLibrary.Api.DTOs.Analytics;

public sealed class TopBooksByRootGenreQuery
{
    public int TopN { get; init; } = 3;
    public int MinRatings { get; init; } = 1;
}

public sealed class AuthorAnalyticsQuery
{
    public int MinPublishedBooks { get; init; } = 1;
}

public sealed class MonthlyDynamicsQuery
{
    public DateOnly? FromMonth { get; init; }
    public DateOnly? ToMonth { get; init; }
}

public sealed class CatalogMatrixQuery
{
    public bool IncludeDrafts { get; init; } = false;
}
