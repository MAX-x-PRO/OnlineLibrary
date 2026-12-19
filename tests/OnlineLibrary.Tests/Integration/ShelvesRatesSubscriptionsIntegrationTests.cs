using Microsoft.EntityFrameworkCore;
using Npgsql;
using OnlineLibrary.Api.DTOs.Rates;
using OnlineLibrary.Api.DTOs.Shelves;
using OnlineLibrary.Api.DTOs.Subscriptions;
using OnlineLibrary.Api.Exceptions;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Tests.Integration;

[TestClass, DoNotParallelize]
public sealed class ShelvesRatesSubscriptionsIntegrationTests : IntegrationTestBase
{
    [TestMethod]
    public async Task Shelves_SystemVsUserCreation_AndRejectsDraftBook()
    {
        const string draftIsbn = "978-966-20-0001-1";
        const string publishedIsbn = "978-966-20-0001-2";

        await using var db = CreateDbContext();
        var reader = await SeedUserAsync(db, "shelf_reader", "shelf.reader@example.ua", UserRole.User);
        var moderator = await SeedUserAsync(db, "shelf_mod", "shelf.mod@example.ua", UserRole.Mod);
        var genre = await SeedGenreAsync(db, "Фентезі");
        await SeedBookAsync(db, draftIsbn, "Чернетка", [reader.Id], [genre.Id], BookStatus.Draft);
        await SeedBookAsync(db, publishedIsbn, "Опублікована", [reader.Id], [genre.Id], BookStatus.Published);

        var shelfService = CreateShelfService(db);

        await Assert.ThrowsExactlyAsync<ForbiddenException>(() =>
            shelfService.CreateAsync(new CreateShelfRequest
            {
                ActorUserId = reader.Id,
                Title = "Недозволена системна полиця",
                IsSystem = true
            }));

        var systemShelf = await shelfService.CreateAsync(new CreateShelfRequest
        {
            ActorUserId = moderator.Id,
            Title = "Вибір редакції",
            IsSystem = true
        });
        Assert.IsTrue(systemShelf.IsSystem);
        Assert.IsNull(systemShelf.UserId);

        var userShelf = await shelfService.CreateAsync(new CreateShelfRequest
        {
            ActorUserId = reader.Id,
            Title = "Читаю зараз",
            IsSystem = false
        });
        Assert.IsFalse(userShelf.IsSystem);
        Assert.AreEqual(reader.Id, userShelf.UserId);

        await Assert.ThrowsExactlyAsync<ConflictException>(() =>
            shelfService.AddBookAsync(userShelf.Id, new AddBookToShelfRequest
            {
                ActorUserId = reader.Id,
                BookIsbn = draftIsbn
            }));

        var updatedUserShelf = await shelfService.AddBookAsync(userShelf.Id, new AddBookToShelfRequest
        {
            ActorUserId = reader.Id,
            BookIsbn = publishedIsbn
        });
        Assert.HasCount(1, updatedUserShelf.Books);

        var updatedSystemShelf = await shelfService.AddBookAsync(systemShelf.Id, new AddBookToShelfRequest
        {
            ActorUserId = moderator.Id,
            BookIsbn = publishedIsbn
        });
        Assert.HasCount(1, updatedSystemShelf.Books);

        var onlySystem = await shelfService.GetShelvesAsync(userId: null, systemOnly: true);
        Assert.HasCount(1, onlySystem);
        Assert.AreEqual(systemShelf.Id, onlySystem[0].Id);

        var onlyUser = await shelfService.GetShelvesAsync(userId: reader.Id, systemOnly: null);
        Assert.HasCount(1, onlyUser);
        Assert.AreEqual(userShelf.Id, onlyUser[0].Id);
    }

    [TestMethod]
    public async Task HardDeleteShelf_CascadesJoinPreservingBook_AndSoftDeletedBookHiddenFromShelf()
    {
        const string book1Isbn = "978-966-20-0002-1";
        const string book2Isbn = "978-966-20-0002-2";
        Guid ownerId;
        Guid shelf1Id;
        Guid shelf2Id;

        await using (var db = CreateDbContext())
        {
            var owner = await SeedUserAsync(db, "shelf_owner", "shelf.owner@example.ua");
            var genre = await SeedGenreAsync(db, "Пригоди");
            await SeedBookAsync(db, book1Isbn, "Книга перша", [owner.Id], [genre.Id], BookStatus.Published);
            await SeedBookAsync(db, book2Isbn, "Книга друга", [owner.Id], [genre.Id], BookStatus.Published);

            var shelfService = CreateShelfService(db);
            var shelf1 = await shelfService.CreateAsync(new CreateShelfRequest { ActorUserId = owner.Id, Title = "Полиця 1" });
            var shelf2 = await shelfService.CreateAsync(new CreateShelfRequest { ActorUserId = owner.Id, Title = "Полиця 2" });

            await shelfService.AddBookAsync(shelf1.Id, new AddBookToShelfRequest { ActorUserId = owner.Id, BookIsbn = book1Isbn });
            await shelfService.AddBookAsync(shelf2.Id, new AddBookToShelfRequest { ActorUserId = owner.Id, BookIsbn = book2Isbn });

            ownerId = owner.Id;
            shelf1Id = shelf1.Id;
            shelf2Id = shelf2.Id;
        }

        await using (var db = CreateDbContext())
        {
            var shelfService = CreateShelfService(db);
            var bookService = CreateBookService(db);

            await shelfService.DeleteAsync(shelf1Id, ownerId);
            await bookService.DeleteAsync(book2Isbn, ownerId);
        }

        await using var verifyDb = CreateDbContext();
        Assert.IsNull(await verifyDb.Shelves.AsNoTracking().FirstOrDefaultAsync(s => s.Id == shelf1Id));
        Assert.IsEmpty(await verifyDb.BooksOnShelves.IgnoreQueryFilters().Where(bs => bs.ShelfId == shelf1Id).ToListAsync());
        Assert.IsNotNull(await verifyDb.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Isbn == book1Isbn));

        var verifyShelfService = CreateShelfService(verifyDb);
        var shelf2Details = await verifyShelfService.GetByIdAsync(shelf2Id);
        Assert.IsEmpty(shelf2Details.Books);
        Assert.HasCount(1, await verifyDb.BooksOnShelves.IgnoreQueryFilters().Where(bs => bs.ShelfId == shelf2Id).ToListAsync());
    }

    [TestMethod]
    public async Task CreateRateAsync_CommentApprovedVsReviewPending_AndValidatesContent()
    {
        const string isbn = "978-966-20-0003-1";

        await using var db = CreateDbContext();
        var reader = await SeedUserAsync(db, "rate_reader", "rate.reader@example.ua");
        var genre = await SeedGenreAsync(db, "Драма");
        await SeedBookAsync(db, isbn, "Книга для відгуків", [reader.Id], [genre.Id], BookStatus.Published);

        var rateService = CreateRateService(db);

        await Assert.ThrowsExactlyAsync<DomainValidationException>(() =>
            rateService.CreateAsync(new CreateRateRequest
            {
                ActorUserId = reader.Id,
                BookIsbn = isbn,
                Type = RateType.Comment,
                Text = "   ",
                Rating = null
            }));

        await Assert.ThrowsExactlyAsync<DomainValidationException>(() =>
            rateService.CreateAsync(new CreateRateRequest
            {
                ActorUserId = reader.Id,
                BookIsbn = isbn,
                Type = RateType.Review,
                Text = "Рецензія без оцінки",
                Rating = null
            }));

        await Assert.ThrowsExactlyAsync<DomainValidationException>(() =>
            rateService.CreateAsync(new CreateRateRequest
            {
                ActorUserId = reader.Id,
                BookIsbn = isbn,
                Type = RateType.Review,
                Text = "   ",
                Rating = 5
            }));

        var comment = await rateService.CreateAsync(new CreateRateRequest
        {
            ActorUserId = reader.Id,
            BookIsbn = isbn,
            Type = RateType.Comment,
            Text = "Короткий коментар без оцінки",
            Rating = null
        });
        Assert.AreEqual(RateStatus.Approved, comment.Status);
        Assert.AreEqual(1, comment.Version);

        var review = await rateService.CreateAsync(new CreateRateRequest
        {
            ActorUserId = reader.Id,
            BookIsbn = isbn,
            Type = RateType.Review,
            Text = "Розгорнута рецензія на книгу",
            Rating = 5
        });
        Assert.AreEqual(RateStatus.Pending, review.Status);
        Assert.AreEqual(1, review.Version);
    }

    [TestMethod]
    public async Task CreateRateAsync_SecondActiveReview_FailsWithUniqueIndex23505()
    {
        const string isbn = "978-966-20-0004-1";
        Guid readerId;

        await using (var db = CreateDbContext())
        {
            var reader = await SeedUserAsync(db, "uniq_reviewer", "uniq.rev@example.ua");
            var genre = await SeedGenreAsync(db, "Містика");
            await SeedBookAsync(db, isbn, "Книга для рецензій", [reader.Id], [genre.Id], BookStatus.Published);
            readerId = reader.Id;

            var rateService = CreateRateService(db);
            await rateService.CreateAsync(new CreateRateRequest
            {
                ActorUserId = readerId,
                BookIsbn = isbn,
                Type = RateType.Review,
                Text = "Перша активна рецензія",
                Rating = 4
            });
        }

        // 23505 bubbles up to GlobalExceptionHandler in runtime
        DbUpdateException? thrown;
        await using (var db = CreateDbContext())
        {
            var rateService = CreateRateService(db);
            thrown = await Assert.ThrowsExactlyAsync<DbUpdateException>(() =>
                rateService.CreateAsync(new CreateRateRequest
                {
                    ActorUserId = readerId,
                    BookIsbn = isbn,
                    Type = RateType.Review,
                    Text = "Друга активна рецензія",
                    Rating = 5
                }));
        }

        Assert.IsNotNull(thrown);
        var pgEx = thrown.InnerException as PostgresException;
        Assert.IsNotNull(pgEx);
        Assert.AreEqual(PostgresErrorCodes.UniqueViolation, pgEx.SqlState);
        Assert.AreEqual("uq_rate_active_review", pgEx.ConstraintName);

        await using var verifyDb = CreateDbContext();
        var secondCommentService = CreateRateService(verifyDb);
        var comment = await secondCommentService.CreateAsync(new CreateRateRequest
        {
            ActorUserId = readerId,
            BookIsbn = isbn,
            Type = RateType.Comment,
            Text = "Коментар поруч із рецензією",
            Rating = 4
        });
        Assert.AreEqual(RateStatus.Approved, comment.Status);
    }

    [TestMethod]
    public async Task ModerateRateAsync_EnforcesRbacAndOptimisticLocking()
    {
        const string isbn = "978-966-20-0005-1";
        Guid readerId;
        Guid moderatorId;
        Guid reviewId;

        await using (var db = CreateDbContext())
        {
            var reader = await SeedUserAsync(db, "mod_test_reader", "mtr@example.ua", UserRole.User);
            var moderator = await SeedUserAsync(db, "mod_test_mod", "mtm@example.ua", UserRole.Mod);
            var genre = await SeedGenreAsync(db, "Біографія");
            await SeedBookAsync(db, isbn, "Біографічна книга", [reader.Id], [genre.Id], BookStatus.Published);

            var rateService = CreateRateService(db);
            var review = await rateService.CreateAsync(new CreateRateRequest
            {
                ActorUserId = reader.Id,
                BookIsbn = isbn,
                Type = RateType.Review,
                Text = "Рецензія на модерацію",
                Rating = 5
            });

            readerId = reader.Id;
            moderatorId = moderator.Id;
            reviewId = review.Id;
        }

        await using (var db = CreateDbContext())
        {
            var rateService = CreateRateService(db);

            await Assert.ThrowsExactlyAsync<ForbiddenException>(() =>
                rateService.ModerateAsync(reviewId, new ModerateRateRequest
                {
                    ModeratorUserId = readerId,
                    ExpectedVersion = 1,
                    NewStatus = RateStatus.Approved
                }));

            var approved = await rateService.ModerateAsync(reviewId, new ModerateRateRequest
            {
                ModeratorUserId = moderatorId,
                ExpectedVersion = 1,
                NewStatus = RateStatus.Approved
            });
            Assert.AreEqual(RateStatus.Approved, approved.Status);
            Assert.AreEqual(2, approved.Version);

            await Assert.ThrowsExactlyAsync<ConflictException>(() =>
                rateService.ModerateAsync(reviewId, new ModerateRateRequest
                {
                    ModeratorUserId = moderatorId,
                    ExpectedVersion = 1,
                    NewStatus = RateStatus.Rejected
                }));
        }

        await using var verifyDb = CreateDbContext();
        var persisted = await verifyDb.Rates.AsNoTracking().SingleAsync(r => r.Id == reviewId);
        Assert.AreEqual(RateStatus.Approved, persisted.Status);
        Assert.AreEqual(2, persisted.Version);
    }

    [TestMethod]
    public async Task SoftDeleteReview_FreesPartialUniqueIndexForNewActiveReview()
    {
        const string isbn = "978-966-20-0006-1";
        Guid readerId;
        Guid firstReviewId;

        await using (var db = CreateDbContext())
        {
            var reader = await SeedUserAsync(db, "re_reviewer", "re.rev@example.ua");
            var genre = await SeedGenreAsync(db, "Есеїстика");
            await SeedBookAsync(db, isbn, "Збірка есеїв", [reader.Id], [genre.Id], BookStatus.Published);
            readerId = reader.Id;

            var rateService = CreateRateService(db);
            var first = await rateService.CreateAsync(new CreateRateRequest
            {
                ActorUserId = readerId,
                BookIsbn = isbn,
                Type = RateType.Review,
                Text = "Перша версія рецензії",
                Rating = 3
            });
            firstReviewId = first.Id;
        }

        await using (var db = CreateDbContext())
        {
            var rateService = CreateRateService(db);
            await rateService.SoftDeleteAsync(firstReviewId, readerId);

            var second = await rateService.CreateAsync(new CreateRateRequest
            {
                ActorUserId = readerId,
                BookIsbn = isbn,
                Type = RateType.Review,
                Text = "Нова рецензія після видалення старої",
                Rating = 5
            });
            Assert.AreNotEqual(firstReviewId, second.Id);
            Assert.AreEqual(RateStatus.Pending, second.Status);
        }

        await using var verifyDb = CreateDbContext();
        var allReviews = await verifyDb.Rates
            .IgnoreQueryFilters()
            .Where(r => r.UserId == readerId && r.BookIsbn == isbn && r.Type == RateType.Review)
            .ToListAsync();

        Assert.HasCount(2, allReviews);
        Assert.AreEqual(1, allReviews.Count(r => r.DeletedAt != null));
        Assert.AreEqual(1, allReviews.Count(r => r.DeletedAt == null));
    }

    [TestMethod]
    public async Task GetApprovedByBookAsync_FiltersPublicFeed_AndSortsRatingNullsLast()
    {
        const string isbn = "978-966-20-0007-1";

        await using (var db = CreateDbContext())
        {
            var u1 = await SeedUserAsync(db, "feed_user1", "fu1@example.ua");
            var u2 = await SeedUserAsync(db, "feed_user2", "fu2@example.ua");
            var u3 = await SeedUserAsync(db, "feed_user3", "fu3@example.ua");
            var u4 = await SeedUserAsync(db, "feed_user4", "fu4@example.ua");
            var mod = await SeedUserAsync(db, "feed_mod", "fmod@example.ua", UserRole.Mod);
            var genre = await SeedGenreAsync(db, "Поезія");
            await SeedBookAsync(db, isbn, "Збірка поезій", [u1.Id], [genre.Id], BookStatus.Published);

            var rateService = CreateRateService(db);

            await rateService.CreateAsync(new CreateRateRequest
            {
                ActorUserId = u1.Id,
                BookIsbn = isbn,
                Type = RateType.Comment,
                Text = "Коментар без оцінки",
                Rating = null
            });

            await rateService.CreateAsync(new CreateRateRequest
            {
                ActorUserId = u2.Id,
                BookIsbn = isbn,
                Type = RateType.Comment,
                Text = "Коментар з оцінкою 3",
                Rating = 3
            });

            var r5 = await rateService.CreateAsync(new CreateRateRequest
            {
                ActorUserId = u1.Id,
                BookIsbn = isbn,
                Type = RateType.Review,
                Text = "Чудова книга!",
                Rating = 5
            });
            await rateService.ModerateAsync(r5.Id, new ModerateRateRequest
            {
                ModeratorUserId = mod.Id,
                ExpectedVersion = 1,
                NewStatus = RateStatus.Approved
            });

            await rateService.CreateAsync(new CreateRateRequest
            {
                ActorUserId = u3.Id,
                BookIsbn = isbn,
                Type = RateType.Review,
                Text = "Очікує модерації",
                Rating = 4
            });

            var rejected = await rateService.CreateAsync(new CreateRateRequest
            {
                ActorUserId = u4.Id,
                BookIsbn = isbn,
                Type = RateType.Review,
                Text = "Відхилено",
                Rating = 2
            });
            await rateService.ModerateAsync(rejected.Id, new ModerateRateRequest
            {
                ModeratorUserId = mod.Id,
                ExpectedVersion = 1,
                NewStatus = RateStatus.Rejected
            });

            var deleted = await rateService.CreateAsync(new CreateRateRequest
            {
                ActorUserId = u4.Id,
                BookIsbn = isbn,
                Type = RateType.Comment,
                Text = "Буде видалено",
                Rating = 1
            });
            await rateService.SoftDeleteAsync(deleted.Id, u4.Id);
        }

        await using var verifyDb = CreateDbContext();
        var readService = CreateRateService(verifyDb);

        var descResult = await readService.GetApprovedByBookAsync(isbn, new BookRatesQuery
        {
            SortBy = "rating",
            SortDirection = "desc"
        });
        Assert.AreEqual(3, descResult.TotalCount);
        CollectionAssert.AreEqual(
            new int?[] { 5, 3, null },
            descResult.Items.Select(r => r.Rating).ToArray());

        var ascResult = await readService.GetApprovedByBookAsync(isbn, new BookRatesQuery
        {
            SortBy = "rating",
            SortDirection = "asc"
        });
        Assert.AreEqual(3, ascResult.TotalCount);
        CollectionAssert.AreEqual(
            new int?[] { 3, 5, null },
            ascResult.Items.Select(r => r.Rating).ToArray());
    }

    [TestMethod]
    public async Task SubscriptionsLifecycle_AuthorAndGenre_SelfSubscribe_Notifications_Paging_Unsubscribe()
    {
        await using var db = CreateDbContext();
        var sub1 = await SeedUserAsync(db, "sub_one", "sub1@example.ua");
        var sub2 = await SeedUserAsync(db, "sub_two", "sub2@example.ua");
        var sub3 = await SeedUserAsync(db, "sub_three", "sub3@example.ua");
        var author = await SeedUserAsync(db, "popular_author", "pop@example.ua");
        var rootGenre = await SeedGenreAsync(db, "Технічна");
        var childGenre = await SeedGenreAsync(db, "Бази даних", rootGenre.Id);

        var subscriptionService = CreateSubscriptionService(db);

        await Assert.ThrowsExactlyAsync<DomainValidationException>(() =>
            subscriptionService.SubscribeToAuthorAsync(new CreateAuthorSubscriptionRequest
            {
                ActorUserId = sub1.Id,
                SubscriberId = sub1.Id,
                SubscribedOnId = sub1.Id,
                NotificationSettings = NotificationSetting.All
            }));

        var authorSub1 = await subscriptionService.SubscribeToAuthorAsync(new CreateAuthorSubscriptionRequest
        {
            ActorUserId = sub1.Id,
            SubscriberId = sub1.Id,
            SubscribedOnId = author.Id,
            NotificationSettings = NotificationSetting.All
        });

        await subscriptionService.SubscribeToAuthorAsync(new CreateAuthorSubscriptionRequest
        {
            ActorUserId = sub2.Id,
            SubscriberId = sub2.Id,
            SubscribedOnId = author.Id,
            NotificationSettings = NotificationSetting.All
        });

        await subscriptionService.SubscribeToAuthorAsync(new CreateAuthorSubscriptionRequest
        {
            ActorUserId = sub3.Id,
            SubscriberId = sub3.Id,
            SubscribedOnId = author.Id,
            NotificationSettings = NotificationSetting.Nothing
        });

        var genreSub1 = await subscriptionService.SubscribeToGenreAsync(new CreateGenreSubscriptionRequest
        {
            ActorUserId = sub1.Id,
            SubscriberId = sub1.Id,
            GenreId = childGenre.Id,
            NotificationSettings = NotificationSetting.All
        });

        var updatedAuthorSub = await subscriptionService.UpdateAuthorSubscriptionNotificationsAsync(
            authorSub1.SubscriptionId,
            new UpdateSubscriptionNotificationsRequest
            {
                ActorUserId = sub1.Id,
                NotificationSettings = NotificationSetting.Recommend
            });
        Assert.AreEqual(NotificationSetting.Recommend, updatedAuthorSub.NotificationSettings);

        var updatedGenreSub = await subscriptionService.UpdateGenreSubscriptionNotificationsAsync(
            genreSub1.SubscriptionId,
            new UpdateSubscriptionNotificationsRequest
            {
                ActorUserId = sub1.Id,
                NotificationSettings = NotificationSetting.Recommend
            });
        Assert.AreEqual(NotificationSetting.Recommend, updatedGenreSub.NotificationSettings);

        var recommendOverview = await subscriptionService.GetUserSubscriptionsAsync(sub1.Id, NotificationSetting.Recommend);
        Assert.HasCount(1, recommendOverview.Authors);
        Assert.AreEqual("popular_author", recommendOverview.Authors[0].AuthorNickname);
        Assert.HasCount(1, recommendOverview.Genres);
        Assert.AreEqual("Бази даних", recommendOverview.Genres[0].GenreTitle);
        Assert.AreEqual(rootGenre.Id, recommendOverview.Genres[0].ParentGenreId);

        var allOverview = await subscriptionService.GetUserSubscriptionsAsync(sub1.Id, NotificationSetting.All);
        Assert.IsEmpty(allOverview.Authors);
        Assert.IsEmpty(allOverview.Genres);

        var followersPage1 = await subscriptionService.GetAuthorFollowersAsync(author.Id, page: 1, pageSize: 2);
        Assert.AreEqual(3, followersPage1.TotalCount);
        Assert.AreEqual(2, followersPage1.TotalPages);
        Assert.HasCount(2, followersPage1.Items);

        var followersPage2 = await subscriptionService.GetAuthorFollowersAsync(author.Id, page: 2, pageSize: 2);
        Assert.HasCount(1, followersPage2.Items);

        await subscriptionService.UnsubscribeFromAuthorAsync(authorSub1.SubscriptionId, sub1.Id);
        await subscriptionService.UnsubscribeFromGenreAsync(genreSub1.SubscriptionId, sub1.Id);

        var afterUnsubscribe = await subscriptionService.GetUserSubscriptionsAsync(sub1.Id, notificationSetting: null);
        Assert.IsEmpty(afterUnsubscribe.Authors);
        Assert.IsEmpty(afterUnsubscribe.Genres);

        var remainingFollowers = await subscriptionService.GetAuthorFollowersAsync(author.Id, page: 1, pageSize: 10);
        Assert.AreEqual(2, remainingFollowers.TotalCount);
    }
}
