using OnlineLibrary.Api.DTOs.Analytics;
using OnlineLibrary.Api.Repositories;

namespace OnlineLibrary.Api.Mappers;

public static class AnalyticsMapper
{
    public static TopBookByRootGenreDto ToDto(this TopBookByRootGenreRow row) => new(
        row.RootGenreId,
        row.RootGenreTitle,
        row.Isbn,
        row.BookTitle,
        row.Language,
        row.AverageRating,
        row.RatingsCount,
        row.DenseRankInGenre,
        row.PositionInGenre);

    public static AuthorAnalyticsDto ToDto(this AuthorAnalyticsRow row) => new(
        row.AuthorId,
        row.AuthorNickname,
        row.PublishedBooksCount,
        row.TotalPages,
        row.ApprovedRatingsCount,
        row.AverageBookRating,
        row.FollowersCount,
        row.AuthorRank,
        row.AuthorSegment);

    public static MonthlyDynamicsDto ToDto(this MonthlyDynamicsRow row) => new(
        row.Month,
        row.NewUsersCount,
        row.NewBooksCount,
        row.NewApprovedRatesCount,
        row.MonthlyAverageRating,
        row.TotalMonthlyActivity,
        row.PreviousMonthActivity,
        row.ActivityDelta,
        row.CumulativeUsers,
        row.CumulativeBooks);

    public static CatalogMatrixDto ToDto(this CatalogMatrixRow row) => new(
        row.SubscriptionLevel,
        row.Language,
        row.BooksCount,
        row.AveragePages,
        row.MinPages,
        row.MaxPages,
        row.ShelfAdditionsCount,
        row.ApprovedRatingsCount,
        row.AverageRating,
        row.CatalogSharePercent);
}
