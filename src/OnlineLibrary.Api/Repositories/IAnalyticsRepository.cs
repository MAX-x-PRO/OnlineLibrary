using System.ComponentModel.DataAnnotations.Schema;

namespace OnlineLibrary.Api.Repositories;

public sealed class TopBookByRootGenreRow
{
    [Column("root_genre_id")]
    public Guid RootGenreId { get; set; }

    [Column("root_genre_title")]
    public string RootGenreTitle { get; set; } = string.Empty;

    [Column("isbn")]
    public string Isbn { get; set; } = string.Empty;

    [Column("book_title")]
    public string BookTitle { get; set; } = string.Empty;

    [Column("language")]
    public string Language { get; set; } = string.Empty;

    [Column("avg_rating")]
    public decimal AverageRating { get; set; }

    [Column("ratings_count")]
    public int RatingsCount { get; set; }

    [Column("dense_rank_in_genre")]
    public int DenseRankInGenre { get; set; }

    [Column("position_in_genre")]
    public int PositionInGenre { get; set; }
}

public sealed class AuthorAnalyticsRow
{
    [Column("author_id")]
    public Guid AuthorId { get; set; }

    [Column("author_nickname")]
    public string AuthorNickname { get; set; } = string.Empty;

    [Column("published_books_count")]
    public int PublishedBooksCount { get; set; }

    [Column("total_pages")]
    public int TotalPages { get; set; }

    [Column("approved_ratings_count")]
    public int ApprovedRatingsCount { get; set; }

    [Column("avg_book_rating")]
    public decimal? AverageBookRating { get; set; }

    [Column("followers_count")]
    public int FollowersCount { get; set; }

    [Column("author_rank")]
    public int AuthorRank { get; set; }

    [Column("author_segment")]
    public string AuthorSegment { get; set; } = string.Empty;
}

public sealed class MonthlyDynamicsRow
{
    [Column("month")]
    public string Month { get; set; } = string.Empty;

    [Column("new_users_count")]
    public int NewUsersCount { get; set; }

    [Column("new_books_count")]
    public int NewBooksCount { get; set; }

    [Column("new_approved_rates_count")]
    public int NewApprovedRatesCount { get; set; }

    [Column("monthly_avg_rating")]
    public decimal? MonthlyAverageRating { get; set; }

    [Column("total_monthly_activity")]
    public int TotalMonthlyActivity { get; set; }

    [Column("previous_month_activity")]
    public int? PreviousMonthActivity { get; set; }

    [Column("activity_delta")]
    public int? ActivityDelta { get; set; }

    [Column("cumulative_users")]
    public int CumulativeUsers { get; set; }

    [Column("cumulative_books")]
    public int CumulativeBooks { get; set; }
}

public sealed class CatalogMatrixRow
{
    [Column("subscription_level")]
    public string SubscriptionLevel { get; set; } = string.Empty;

    [Column("language")]
    public string Language { get; set; } = string.Empty;

    [Column("books_count")]
    public int BooksCount { get; set; }

    [Column("avg_pages")]
    public decimal? AveragePages { get; set; }

    [Column("min_pages")]
    public int? MinPages { get; set; }

    [Column("max_pages")]
    public int? MaxPages { get; set; }

    [Column("shelf_additions_count")]
    public int ShelfAdditionsCount { get; set; }

    [Column("approved_ratings_count")]
    public int ApprovedRatingsCount { get; set; }

    [Column("avg_rating")]
    public decimal? AverageRating { get; set; }

    [Column("catalog_share_percent")]
    public decimal CatalogSharePercent { get; set; }
}

public interface IAnalyticsRepository
{
    Task<IReadOnlyList<TopBookByRootGenreRow>> GetTopBooksByRootGenreAsync(
        int topN,
        int minRatings,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuthorAnalyticsRow>> GetAuthorAnalyticsAsync(
        int minPublishedBooks,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MonthlyDynamicsRow>> GetMonthlyDynamicsAsync(
        DateOnly startMonth,
        DateOnly endMonth,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CatalogMatrixRow>> GetCatalogMatrixAsync(
        bool includeDrafts,
        CancellationToken cancellationToken = default);
}
