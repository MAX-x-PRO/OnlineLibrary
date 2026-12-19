using OnlineLibrary.Api.Data;
using OnlineLibrary.Api.DTOs.Analytics;
using OnlineLibrary.Api.Exceptions;

namespace OnlineLibrary.Tests.Integration;

[TestClass, DoNotParallelize]
public sealed class AnalyticsIntegrationTests : IntegrationTestBase
{
    [TestMethod]
    public async Task GetTopBooksByRootGenreAsync_SeedData_MatchesDocsQueries()
    {
        DatabaseInitializer.Initialize(ConnectionString, MigrationsPath, runSeed: true);

        await using var db = CreateDbContext();
        var analyticsService = CreateAnalyticsService(db);

        var rows = await analyticsService.GetTopBooksByRootGenreAsync(new TopBooksByRootGenreQuery
        {
            TopN = 3,
            MinRatings = 1
        });

        Assert.HasCount(5, rows);

        Assert.AreEqual("Нехудожня література", rows[0].RootGenreTitle);
        Assert.AreEqual("978-966-02-0006-5", rows[0].Isbn);
        Assert.AreEqual("Практичний PostgreSQL для бекенду", rows[0].BookTitle);
        Assert.AreEqual("uk", rows[0].Language);
        Assert.AreEqual(5.00m, rows[0].AverageRating);
        Assert.AreEqual(2, rows[0].RatingsCount);
        Assert.AreEqual(1, rows[0].DenseRankInGenre);
        Assert.AreEqual(1, rows[0].PositionInGenre);

        Assert.AreEqual("Нехудожня література", rows[1].RootGenreTitle);
        Assert.AreEqual("978-1-4920-5635-5", rows[1].Isbn);
        Assert.AreEqual("Designing Reliable Data Systems", rows[1].BookTitle);
        Assert.AreEqual("en", rows[1].Language);
        Assert.AreEqual(5.00m, rows[1].AverageRating);
        Assert.AreEqual(1, rows[1].RatingsCount);
        Assert.AreEqual(2, rows[1].DenseRankInGenre);
        Assert.AreEqual(2, rows[1].PositionInGenre);

        Assert.AreEqual("Художня література", rows[2].RootGenreTitle);
        Assert.AreEqual("978-966-01-0003-5", rows[2].Isbn);
        Assert.AreEqual("Справа загубленого архіву", rows[2].BookTitle);
        Assert.AreEqual("uk", rows[2].Language);
        Assert.AreEqual(5.00m, rows[2].AverageRating);
        Assert.AreEqual(1, rows[2].RatingsCount);
        Assert.AreEqual(1, rows[2].DenseRankInGenre);
        Assert.AreEqual(1, rows[2].PositionInGenre);

        Assert.AreEqual("Художня література", rows[3].RootGenreTitle);
        Assert.AreEqual("978-7-111-60005-2", rows[3].Isbn);
        Assert.AreEqual("星际编年史：沉默的轨道", rows[3].BookTitle);
        Assert.AreEqual("zh", rows[3].Language);
        Assert.AreEqual(5.00m, rows[3].AverageRating);
        Assert.AreEqual(1, rows[3].RatingsCount);
        Assert.AreEqual(1, rows[3].DenseRankInGenre);
        Assert.AreEqual(2, rows[3].PositionInGenre);

        Assert.AreEqual("Художня література", rows[4].RootGenreTitle);
        Assert.AreEqual("978-966-01-0001-1", rows[4].Isbn);
        Assert.AreEqual("Тіні зоряного Києва", rows[4].BookTitle);
        Assert.AreEqual("uk", rows[4].Language);
        Assert.AreEqual(4.50m, rows[4].AverageRating);
        Assert.AreEqual(2, rows[4].RatingsCount);
        Assert.AreEqual(2, rows[4].DenseRankInGenre);
        Assert.AreEqual(3, rows[4].PositionInGenre);
    }

    [TestMethod]
    public async Task GetAuthorAnalyticsAsync_SeedData_MatchesDocsQueries()
    {
        DatabaseInitializer.Initialize(ConnectionString, MigrationsPath, runSeed: true);

        await using var db = CreateDbContext();
        var analyticsService = CreateAnalyticsService(db);

        var rows = await analyticsService.GetAuthorAnalyticsAsync(new AuthorAnalyticsQuery
        {
            MinPublishedBooks = 1
        });

        Assert.HasCount(3, rows);

        Assert.AreEqual("taras_koval", rows[0].AuthorNickname);
        Assert.AreEqual(3, rows[0].PublishedBooksCount);
        Assert.AreEqual(1098, rows[0].TotalPages);
        Assert.AreEqual(5, rows[0].ApprovedRatingsCount);
        Assert.AreEqual(4.60m, rows[0].AverageBookRating);
        Assert.AreEqual(4, rows[0].FollowersCount);
        Assert.AreEqual(1, rows[0].AuthorRank);
        Assert.AreEqual("Топ-автор", rows[0].AuthorSegment);

        Assert.AreEqual("chen_wei", rows[1].AuthorNickname);
        Assert.AreEqual(4, rows[1].PublishedBooksCount);
        Assert.AreEqual(1728, rows[1].TotalPages);
        Assert.AreEqual(5, rows[1].ApprovedRatingsCount);
        Assert.AreEqual(4.80m, rows[1].AverageBookRating);
        Assert.AreEqual(2, rows[1].FollowersCount);
        Assert.AreEqual(2, rows[1].AuthorRank);
        Assert.AreEqual("Активний автор", rows[1].AuthorSegment);

        Assert.AreEqual("iryna_melnyk", rows[2].AuthorNickname);
        Assert.AreEqual(3, rows[2].PublishedBooksCount);
        Assert.AreEqual(1064, rows[2].TotalPages);
        Assert.AreEqual(4, rows[2].ApprovedRatingsCount);
        Assert.AreEqual(4.50m, rows[2].AverageBookRating);
        Assert.AreEqual(2, rows[2].FollowersCount);
        Assert.AreEqual(3, rows[2].AuthorRank);
        Assert.AreEqual("Активний автор", rows[2].AuthorSegment);
    }

    [TestMethod]
    public async Task GetMonthlyDynamicsAsync_SeedData_MatchesFullRangeAndSubRangeInitialBalances()
    {
        DatabaseInitializer.Initialize(ConnectionString, MigrationsPath, runSeed: true);

        await using var db = CreateDbContext();
        var analyticsService = CreateAnalyticsService(db);

        var fullRows = await analyticsService.GetMonthlyDynamicsAsync(new MonthlyDynamicsQuery
        {
            FromMonth = new DateOnly(2026, 7, 1),
            ToMonth = new DateOnly(2026, 12, 1)
        });

        Assert.HasCount(6, fullRows);

        AssertMonthlyRow(fullRows[0], "2026-07", 2, 2, 1, 5.00m, 5, null, null, 2, 2);
        AssertMonthlyRow(fullRows[1], "2026-08", 2, 2, 3, 4.00m, 7, 5, 2, 4, 4);
        AssertMonthlyRow(fullRows[2], "2026-09", 1, 1, 3, 5.00m, 5, 7, -2, 5, 5);
        AssertMonthlyRow(fullRows[3], "2026-10", 1, 2, 2, 4.50m, 5, 5, 0, 6, 7);
        AssertMonthlyRow(fullRows[4], "2026-11", 1, 1, 2, 5.00m, 4, 5, -1, 7, 8);
        AssertMonthlyRow(fullRows[5], "2026-12", 1, 2, 1, null, 4, 4, 0, 8, 10);

        var subRows = await analyticsService.GetMonthlyDynamicsAsync(new MonthlyDynamicsQuery
        {
            FromMonth = new DateOnly(2026, 10, 1),
            ToMonth = new DateOnly(2026, 12, 1)
        });

        Assert.HasCount(3, subRows);

        AssertMonthlyRow(subRows[0], "2026-10", 1, 2, 2, 4.50m, 5, null, null, 6, 7);
        AssertMonthlyRow(subRows[1], "2026-11", 1, 1, 2, 5.00m, 4, 5, -1, 7, 8);
        AssertMonthlyRow(subRows[2], "2026-12", 1, 2, 1, null, 4, 4, 0, 8, 10);
    }

    [TestMethod]
    public async Task GetCatalogMatrixAsync_SeedData_MatchesDocsQueriesAndSumsToHundredPercent()
    {
        DatabaseInitializer.Initialize(ConnectionString, MigrationsPath, runSeed: true);

        await using var db = CreateDbContext();
        var analyticsService = CreateAnalyticsService(db);

        var rows = await analyticsService.GetCatalogMatrixAsync(new CatalogMatrixQuery
        {
            IncludeDrafts = false
        });

        Assert.HasCount(4, rows);

        AssertMatrixRow(rows[0], "guest", "uk", 2, 280.0m, 240, 320, 2, 3, 4.33m, 25.00m);
        AssertMatrixRow(rows[1], "basic", "uk", 3, 355.3m, 288, 410, 4, 4, 4.75m, 37.50m);
        AssertMatrixRow(rows[2], "premium", "en", 2, 484.0m, 456, 512, 3, 2, 4.50m, 25.00m);
        AssertMatrixRow(rows[3], "premium", "zh", 1, 392.0m, 392, 392, 1, 1, 5.00m, 12.50m);

        Assert.AreEqual(100.00m, rows.Sum(r => r.CatalogSharePercent));
    }

    [TestMethod]
    public async Task AnalyticsQueries_InvalidParameters_ThrowDomainValidationException()
    {
        await using var db = CreateDbContext();
        var analyticsService = CreateAnalyticsService(db);

        await Assert.ThrowsExactlyAsync<DomainValidationException>(() =>
            analyticsService.GetTopBooksByRootGenreAsync(new TopBooksByRootGenreQuery { TopN = 0, MinRatings = 1 }));

        await Assert.ThrowsExactlyAsync<DomainValidationException>(() =>
            analyticsService.GetTopBooksByRootGenreAsync(new TopBooksByRootGenreQuery { TopN = 21, MinRatings = 1 }));

        await Assert.ThrowsExactlyAsync<DomainValidationException>(() =>
            analyticsService.GetTopBooksByRootGenreAsync(new TopBooksByRootGenreQuery { TopN = 3, MinRatings = 0 }));

        await Assert.ThrowsExactlyAsync<DomainValidationException>(() =>
            analyticsService.GetAuthorAnalyticsAsync(new AuthorAnalyticsQuery { MinPublishedBooks = -1 }));

        await Assert.ThrowsExactlyAsync<DomainValidationException>(() =>
            analyticsService.GetMonthlyDynamicsAsync(new MonthlyDynamicsQuery
            {
                FromMonth = new DateOnly(2026, 12, 1),
                ToMonth = new DateOnly(2026, 7, 1)
            }));

        await Assert.ThrowsExactlyAsync<DomainValidationException>(() =>
            analyticsService.GetMonthlyDynamicsAsync(new MonthlyDynamicsQuery
            {
                FromMonth = new DateOnly(2020, 1, 1),
                ToMonth = new DateOnly(2026, 1, 1)
            }));
    }

    private static void AssertMonthlyRow(
        MonthlyDynamicsDto actual,
        string month,
        int newUsers,
        int newBooks,
        int newApprovedRates,
        decimal? avgRating,
        int totalActivity,
        int? previousActivity,
        int? activityDelta,
        int cumulativeUsers,
        int cumulativeBooks)
    {
        Assert.AreEqual(month, actual.Month);
        Assert.AreEqual(newUsers, actual.NewUsersCount);
        Assert.AreEqual(newBooks, actual.NewBooksCount);
        Assert.AreEqual(newApprovedRates, actual.NewApprovedRatesCount);
        Assert.AreEqual(avgRating, actual.MonthlyAverageRating);
        Assert.AreEqual(totalActivity, actual.TotalMonthlyActivity);
        Assert.AreEqual(previousActivity, actual.PreviousMonthActivity);
        Assert.AreEqual(activityDelta, actual.ActivityDelta);
        Assert.AreEqual(cumulativeUsers, actual.CumulativeUsers);
        Assert.AreEqual(cumulativeBooks, actual.CumulativeBooks);
    }

    private static void AssertMatrixRow(
        CatalogMatrixDto actual,
        string subscriptionLevel,
        string language,
        int booksCount,
        decimal? avgPages,
        int? minPages,
        int? maxPages,
        int shelfAdditions,
        int approvedRatings,
        decimal? avgRating,
        decimal sharePercent)
    {
        Assert.AreEqual(subscriptionLevel, actual.SubscriptionLevel);
        Assert.AreEqual(language, actual.Language);
        Assert.AreEqual(booksCount, actual.BooksCount);
        Assert.AreEqual(avgPages, actual.AveragePages);
        Assert.AreEqual(minPages, actual.MinPages);
        Assert.AreEqual(maxPages, actual.MaxPages);
        Assert.AreEqual(shelfAdditions, actual.ShelfAdditionsCount);
        Assert.AreEqual(approvedRatings, actual.ApprovedRatingsCount);
        Assert.AreEqual(avgRating, actual.AverageRating);
        Assert.AreEqual(sharePercent, actual.CatalogSharePercent);
    }
}
