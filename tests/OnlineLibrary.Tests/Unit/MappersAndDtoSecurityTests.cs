using System.Reflection;
using OnlineLibrary.Api.DTOs.Common;
using OnlineLibrary.Api.Mappers;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;
using OnlineLibrary.Api.Repositories;

namespace OnlineLibrary.Tests.Unit;

[TestClass]
public sealed class MappersAndDtoSecurityTests
{
    private static readonly string[] ForbiddenPropertyNames =
    [
        "Password",
        "PassHash",
        "Pass_Hash",
        "DeletedAt",
        "Deleted_At"
    ];

    [TestMethod]
    public void OutputDtos_DoNotExposeSensitiveOrSoftDeleteProperties()
    {
        var apiAssembly = typeof(UserMapper).Assembly;

        var outputDtoTypes = apiAssembly.GetTypes()
            .Where(t =>
                t.IsClass &&
                t.Namespace is not null &&
                t.Namespace.StartsWith("OnlineLibrary.Api.DTOs", StringComparison.Ordinal) &&
                !t.Name.EndsWith("Request", StringComparison.Ordinal) &&
                !t.Name.EndsWith("Query", StringComparison.Ordinal) &&
                !t.Name.Contains('<'))
            .ToList();

        Assert.IsNotEmpty(outputDtoTypes, "Список вихідних DTO для перевірки безпеки не може бути порожнім.");

        foreach (var dtoType in outputDtoTypes)
        {
            var properties = dtoType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (var property in properties)
            {
                var isForbidden = ForbiddenPropertyNames.Any(forbidden =>
                    string.Equals(property.Name, forbidden, StringComparison.OrdinalIgnoreCase));

                Assert.IsFalse(
                    isForbidden,
                    $"Вихідний DTO '{dtoType.FullName}' не повинен містити службову властивість '{property.Name}'.");
            }
        }
    }

    [TestMethod]
    public void UserMapper_MapsSummaryProfileSubscriptionAndDetails()
    {
        var userId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var user = new User
        {
            Id = userId,
            Nickname = "reader_ua",
            Email = "reader@example.com",
            PassHash = "secret-hash-must-not-leak",
            Role = UserRole.Mod,
            CreatedAt = now.AddDays(-10),
            UpdatedAt = now,
            DeletedAt = now,
            Profile = new UserProfile
            {
                UserId = userId,
                Name = "Тарас",
                Surname = "Шевченко",
                Phone = "+380501112233",
                AvatarImageUrl = "https://example.com/avatar.png",
                ProfileDescription = "Люблю українську літературу",
                UpdatedAt = now
            },
            Subscription = new UserSubscription
            {
                UserId = userId,
                Plan = SubscriptionPlan.Premium,
                SubscriptionDate = now.AddMonths(-1),
                NextPay = now.AddMonths(1),
                UpdatedAt = now,
                Version = 3
            }
        };

        var summary = user.ToSummaryDto();
        Assert.AreEqual(userId, summary.Id);
        Assert.AreEqual("reader_ua", summary.Nickname);
        Assert.AreEqual("reader@example.com", summary.Email);
        Assert.AreEqual(UserRole.Mod, summary.Role);
        Assert.AreEqual(user.CreatedAt, summary.CreatedAt);

        var details = user.ToDetailsDto();
        Assert.AreEqual(userId, details.Id);
        Assert.AreEqual("reader_ua", details.Nickname);
        Assert.AreEqual(user.UpdatedAt, details.UpdatedAt);
        Assert.IsNotNull(details.Profile);
        Assert.AreEqual("Тарас", details.Profile.Name);
        Assert.AreEqual("Шевченко", details.Profile.Surname);
        Assert.AreEqual("+380501112233", details.Profile.Phone);
        Assert.IsNotNull(details.Subscription);
        Assert.AreEqual(SubscriptionPlan.Premium, details.Subscription.Plan);
        Assert.AreEqual(3, details.Subscription.Version);
    }

    [TestMethod]
    public void GenreMapper_BuildTree_BuildsThreeLevelHierarchyAndGuardsAgainstCycles()
    {
        var rootId = Guid.NewGuid();
        var childId = Guid.NewGuid();
        var grandChildId = Guid.NewGuid();

        var hierarchyRows = new List<GenreTreeRow>
        {
            new() { Id = rootId, ParentGenreId = null, Title = "Художня література", Description = "Корінь", Depth = 0 },
            new() { Id = childId, ParentGenreId = rootId, Title = "Фантастика", Description = "Рівень 1", Depth = 1 },
            new() { Id = grandChildId, ParentGenreId = childId, Title = "Кіберпанк", Description = "Рівень 2", Depth = 2 },
            new() { Id = rootId, ParentGenreId = grandChildId, Title = "Цикл", Depth = 3 }
        };

        var tree = GenreMapper.BuildTree(hierarchyRows);

        Assert.HasCount(1, tree);
        Assert.AreEqual(rootId, tree[0].Id);
        Assert.AreEqual(0, tree[0].Depth);

        Assert.HasCount(1, tree[0].Children);
        Assert.AreEqual(childId, tree[0].Children[0].Id);
        Assert.AreEqual(1, tree[0].Children[0].Depth);

        Assert.HasCount(1, tree[0].Children[0].Children);
        Assert.AreEqual(grandChildId, tree[0].Children[0].Children[0].Id);
        Assert.AreEqual(2, tree[0].Children[0].Children[0].Depth);
        Assert.IsEmpty(tree[0].Children[0].Children[0].Children);

        var cycleA = Guid.NewGuid();
        var cycleB = Guid.NewGuid();
        var mutualCycleRows = new List<GenreTreeRow>
        {
            new() { Id = cycleA, ParentGenreId = cycleB, Title = "A", Depth = 0 },
            new() { Id = cycleB, ParentGenreId = cycleA, Title = "B", Depth = 1 }
        };

        var subtree = GenreMapper.BuildTree(mutualCycleRows, rootParentId: cycleA);
        Assert.HasCount(1, subtree);
        Assert.AreEqual(cycleB, subtree[0].Id);
        Assert.HasCount(1, subtree[0].Children);
        Assert.AreEqual(cycleA, subtree[0].Children[0].Id);
        Assert.IsEmpty(subtree[0].Children[0].Children);
    }

    [TestMethod]
    public void DomainMappers_BookShelfRateSubscriptionAnalytics_MapExpectedFields()
    {
        var now = DateTimeOffset.UtcNow;
        var authorId = Guid.NewGuid();
        var knownAuthorId = Guid.NewGuid();
        var genreId = Guid.NewGuid();
        var shelfId = Guid.NewGuid();
        var rateId = Guid.NewGuid();
        var subId = Guid.NewGuid();

        var book = new Book
        {
            Isbn = "978-966-01-0001-1",
            Title = "Тіні забутих предків",
            Status = BookStatus.Published,
            SubscriptionLevel = SubscriptionLevel.Basic,
            Version = 2,
            CreatedAt = now.AddDays(-5),
            UpdatedAt = now,
            Metadata = new BookMetadata
            {
                BookIsbn = "978-966-01-0001-1",
                Description = "Класична повість",
                PublicationDate = new DateOnly(1911, 1, 1),
                Pages = 160,
                Language = BookLanguage.Uk
            },
            BookAuthors =
            [
                new BookAuthor { Id = Guid.NewGuid(), UserId = knownAuthorId, BookIsbn = "978-966-01-0001-1" },
                new BookAuthor { Id = Guid.NewGuid(), UserId = authorId, BookIsbn = "978-966-01-0001-1" }
            ],
            BookGenres =
            [
                new BookGenre
                {
                    Id = Guid.NewGuid(),
                    BookIsbn = "978-966-01-0001-1",
                    GenreId = genreId,
                    Genre = new Genre { Id = genreId, Title = "Класика" }
                }
            ]
        };

        var authorMap = new Dictionary<Guid, string> { [knownAuthorId] = "kotsyubynsky" };

        var bookSummary = book.ToSummaryDto(authorMap);
        Assert.AreEqual(book.Isbn, bookSummary.Isbn);
        Assert.AreEqual(BookLanguage.Uk, bookSummary.Language);
        Assert.AreEqual(160, bookSummary.Pages);
        Assert.HasCount(2, bookSummary.Authors);
        Assert.AreEqual("kotsyubynsky", bookSummary.Authors[0].Nickname);
        Assert.AreEqual("unknown", bookSummary.Authors[1].Nickname);
        Assert.HasCount(1, bookSummary.Genres);
        Assert.AreEqual("Класика", bookSummary.Genres[0].Title);

        var bookDetails = book.ToDetailsDto(authorMap);
        Assert.AreEqual("Класична повість", bookDetails.Metadata.Description);
        Assert.AreEqual(2, bookDetails.Version);

        var systemShelf = new Shelf
        {
            Id = shelfId,
            UserId = null,
            Title = "Вибір редакції",
            Description = "Системна полиця",
            CreatedAt = now.AddDays(-2),
            UpdatedAt = now,
            BooksOnShelf =
            [
                new BookOnShelf { Id = Guid.NewGuid(), ShelfId = shelfId, BookIsbn = book.Isbn, Book = book, AddedAt = now },
                new BookOnShelf { Id = Guid.NewGuid(), ShelfId = shelfId, BookIsbn = "missing", Book = null, AddedAt = now.AddHours(-1) }
            ]
        };

        var shelfSummary = systemShelf.ToSummaryDto();
        Assert.IsTrue(shelfSummary.IsSystem);
        Assert.AreEqual(1, shelfSummary.BookCount);

        var shelfDetails = systemShelf.ToDetailsDto();
        Assert.HasCount(1, shelfDetails.Books);
        Assert.AreEqual(book.Isbn, shelfDetails.Books[0].BookIsbn);

        var rate = new Rate
        {
            Id = rateId,
            UserId = knownAuthorId,
            BookIsbn = book.Isbn,
            Type = RateType.Review,
            Status = RateStatus.Approved,
            Rating = 5,
            Text = "Чудова книга",
            Version = 4,
            CreatedAt = now.AddDays(-1),
            UpdatedAt = now
        };

        var rateDtos = new List<Rate> { rate }.ToDtoList(authorMap);
        Assert.HasCount(1, rateDtos);
        Assert.AreEqual("kotsyubynsky", rateDtos[0].UserNickname);
        Assert.AreEqual(5, rateDtos[0].Rating);
        Assert.AreEqual(RateStatus.Approved, rateDtos[0].Status);

        var authorSub = new OnUserSubscription
        {
            SubscriptionId = subId,
            SubscriberId = authorId,
            SubscribedOnId = knownAuthorId,
            NotificationSettings = NotificationSetting.Recommend,
            SubscriptionDate = now,
            Subscriber = new User { Id = authorId, Nickname = "fan_user" },
            SubscribedOn = new User { Id = knownAuthorId, Nickname = "kotsyubynsky" }
        };

        var authorSubDto = authorSub.ToAuthorSubscriptionDto();
        Assert.AreEqual("kotsyubynsky", authorSubDto.AuthorNickname);
        Assert.AreEqual(NotificationSetting.Recommend, authorSubDto.NotificationSettings);

        var followerDto = authorSub.ToFollowerDto();
        Assert.AreEqual("fan_user", followerDto.SubscriberNickname);

        var genreSub = new OnGenreSubscription
        {
            SubscriptionId = Guid.NewGuid(),
            SubscriberId = authorId,
            GenreId = genreId,
            NotificationSettings = NotificationSetting.All,
            SubscriptionDate = now,
            Genre = new Genre { Id = genreId, Title = "Класика", ParentGenreId = null }
        };

        var genreSubDto = genreSub.ToGenreSubscriptionDto();
        Assert.AreEqual("Класика", genreSubDto.GenreTitle);

        var topBookDto = new TopBookByRootGenreRow
        {
            RootGenreId = genreId,
            RootGenreTitle = "Класика",
            Isbn = book.Isbn,
            BookTitle = book.Title,
            Language = "uk",
            AverageRating = 4.9m,
            RatingsCount = 12,
            DenseRankInGenre = 1,
            PositionInGenre = 1
        }.ToDto();
        Assert.AreEqual(4.9m, topBookDto.AverageRating);

        var authorAnalyticsDto = new AuthorAnalyticsRow
        {
            AuthorId = knownAuthorId,
            AuthorNickname = "kotsyubynsky",
            PublishedBooksCount = 3,
            TotalPages = 500,
            ApprovedRatingsCount = 20,
            AverageBookRating = 4.8m,
            FollowersCount = 50,
            AuthorRank = 1,
            AuthorSegment = "Top"
        }.ToDto();
        Assert.AreEqual("Top", authorAnalyticsDto.AuthorSegment);

        var monthlyDto = new MonthlyDynamicsRow
        {
            Month = "2026-12",
            NewUsersCount = 10,
            NewBooksCount = 4,
            NewApprovedRatesCount = 25,
            MonthlyAverageRating = 4.5m,
            TotalMonthlyActivity = 39,
            PreviousMonthActivity = 30,
            ActivityDelta = 9,
            CumulativeUsers = 100,
            CumulativeBooks = 40
        }.ToDto();
        Assert.AreEqual(9, monthlyDto.ActivityDelta);

        var matrixDto = new CatalogMatrixRow
        {
            SubscriptionLevel = "basic",
            Language = "uk",
            BooksCount = 15,
            AveragePages = 220.5m,
            MinPages = 100,
            MaxPages = 450,
            ShelfAdditionsCount = 33,
            ApprovedRatingsCount = 19,
            AverageRating = 4.4m,
            CatalogSharePercent = 37.5m
        }.ToDto();
        Assert.AreEqual(37.5m, matrixDto.CatalogSharePercent);
    }

    [TestMethod]
    public void PagedResult_TotalPages_ComputesExpectedValues()
    {
        var empty = new PagedResult<string>([], Page: 1, PageSize: 10, TotalCount: 0);
        Assert.AreEqual(0, empty.TotalPages);

        var exact = new PagedResult<string>(["a"], Page: 1, PageSize: 10, TotalCount: 20);
        Assert.AreEqual(2, exact.TotalPages);

        var remainder = new PagedResult<string>(["a"], Page: 1, PageSize: 10, TotalCount: 21);
        Assert.AreEqual(3, remainder.TotalPages);

        var singleItem = new PagedResult<string>(["a"], Page: 1, PageSize: 10, TotalCount: 1);
        Assert.AreEqual(1, singleItem.TotalPages);

        var nonPositivePageSize = new PagedResult<string>([], Page: 1, PageSize: 0, TotalCount: 25);
        Assert.AreEqual(0, nonPositivePageSize.TotalPages);
    }
}
