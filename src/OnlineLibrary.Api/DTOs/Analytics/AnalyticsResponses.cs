namespace OnlineLibrary.Api.DTOs.Analytics;

public record TopBookByRootGenreDto(
    Guid RootGenreId,
    string RootGenreTitle,
    string Isbn,
    string BookTitle,
    string Language,
    decimal AverageRating,
    int RatingsCount,
    int DenseRankInGenre,
    int PositionInGenre);

public record AuthorAnalyticsDto(
    Guid AuthorId,
    string AuthorNickname,
    int PublishedBooksCount,
    int TotalPages,
    int ApprovedRatingsCount,
    decimal? AverageBookRating,
    int FollowersCount,
    int AuthorRank,
    string AuthorSegment);

public record MonthlyDynamicsDto(
    string Month,
    int NewUsersCount,
    int NewBooksCount,
    int NewApprovedRatesCount,
    decimal? MonthlyAverageRating,
    int TotalMonthlyActivity,
    int? PreviousMonthActivity,
    int? ActivityDelta,
    int CumulativeUsers,
    int CumulativeBooks);

public record CatalogMatrixDto(
    string SubscriptionLevel,
    string Language,
    int BooksCount,
    decimal? AveragePages,
    int? MinPages,
    int? MaxPages,
    int ShelfAdditionsCount,
    int ApprovedRatingsCount,
    decimal? AverageRating,
    decimal CatalogSharePercent);
