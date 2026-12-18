using Microsoft.EntityFrameworkCore;
using Npgsql;
using OnlineLibrary.Api.DTOs.Books;
using OnlineLibrary.Api.Exceptions;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Tests.Integration;

[TestClass, DoNotParallelize]
public sealed class BooksCatalogIntegrationTests : IntegrationTestBase
{
    [TestMethod]
    public async Task CreateBookAsync_Transactional_CreatesBookMetadataTwoAuthorsAndTwoGenres()
    {
        Guid author1Id;
        Guid author2Id;
        Guid genre1Id;
        Guid genre2Id;

        await using (var db = CreateDbContext())
        {
            var author1 = await SeedUserAsync(db, "author_one", "author1@example.ua");
            var author2 = await SeedUserAsync(db, "author_two", "author2@example.ua");
            var genre1 = await SeedGenreAsync(db, "Фантастика");
            var genre2 = await SeedGenreAsync(db, "Детектив");

            author1Id = author1.Id;
            author2Id = author2.Id;
            genre1Id = genre1.Id;
            genre2Id = genre2.Id;
        }

        BookDetailsDto created;
        await using (var db = CreateDbContext())
        {
            var bookService = CreateBookService(db);
            created = await bookService.CreateAsync(new CreateBookRequest
            {
                ActorUserId = author1Id,
                Isbn = "978-966-10-0001-1",
                Title = "Співавторський роман",
                Status = BookStatus.Published,
                SubscriptionLevel = SubscriptionLevel.Basic,
                Description = "Тестовий опис книги",
                PublicationDate = null,
                Pages = 420,
                Language = BookLanguage.Uk,
                AuthorIds = [author1Id, author2Id],
                GenreIds = [genre1Id, genre2Id]
            });
        }

        Assert.AreEqual("978-966-10-0001-1", created.Isbn);
        Assert.AreEqual("Співавторський роман", created.Title);
        Assert.AreEqual(BookStatus.Published, created.Status);
        Assert.AreEqual(1, created.Version);
        Assert.AreEqual(DateOnly.FromDateTime(DateTime.UtcNow), created.Metadata.PublicationDate);
        Assert.AreEqual(420, created.Metadata.Pages);
        Assert.HasCount(2, created.Authors);
        Assert.HasCount(2, created.Genres);

        await using var verifyDb = CreateDbContext();
        Assert.AreEqual(1, await verifyDb.Books.CountAsync());
        Assert.AreEqual(1, await verifyDb.BookMetadata.CountAsync());
        Assert.AreEqual(2, await verifyDb.BookAuthors.CountAsync());
        Assert.AreEqual(2, await verifyDb.BookGenres.CountAsync());
    }

    [TestMethod]
    public async Task CreateBookAsync_DuplicateTitle_RollsBackWithoutOrphanRows()
    {
        Guid authorId;
        Guid genreId;

        await using (var db = CreateDbContext())
        {
            var author = await SeedUserAsync(db, "dup_author", "dup.author@example.ua");
            var genre = await SeedGenreAsync(db, "Проза");
            await SeedBookAsync(db, "978-966-10-0002-1", "Унікальна назва", [author.Id], [genre.Id]);
            authorId = author.Id;
            genreId = genre.Id;
        }

        DbUpdateException? thrown;
        await using (var db = CreateDbContext())
        {
            var bookService = CreateBookService(db);
            thrown = await Assert.ThrowsExactlyAsync<DbUpdateException>(() =>
                bookService.CreateAsync(new CreateBookRequest
                {
                    ActorUserId = authorId,
                    Isbn = "978-966-10-0002-2",
                    Title = "Унікальна назва",
                    Status = BookStatus.Draft,
                    SubscriptionLevel = SubscriptionLevel.Guest,
                    Pages = 200,
                    Language = BookLanguage.Uk,
                    AuthorIds = [authorId],
                    GenreIds = [genreId]
                }));
        }

        Assert.IsNotNull(thrown);
        var pgEx = thrown.InnerException as PostgresException;
        Assert.IsNotNull(pgEx);
        Assert.AreEqual(PostgresErrorCodes.UniqueViolation, pgEx.SqlState);
        Assert.AreEqual("uq_book_title", pgEx.ConstraintName);

        await using var verifyDb = CreateDbContext();
        Assert.AreEqual(1, await verifyDb.Books.IgnoreQueryFilters().CountAsync());
        Assert.AreEqual(1, await verifyDb.BookMetadata.IgnoreQueryFilters().CountAsync());
        Assert.AreEqual(1, await verifyDb.BookAuthors.IgnoreQueryFilters().CountAsync());
        Assert.AreEqual(1, await verifyDb.BookGenres.IgnoreQueryFilters().CountAsync());
    }

    [TestMethod]
    public async Task UpdateBookAsync_StaleExpectedVersion_ThrowsConflictException()
    {
        const string isbn = "978-966-10-0003-1";
        Guid authorId;
        Guid genreId;

        await using (var db = CreateDbContext())
        {
            var author = await SeedUserAsync(db, "opt_author", "opt.author@example.ua");
            var genre = await SeedGenreAsync(db, "Роман");
            await SeedBookAsync(db, isbn, "Початкова назва", [author.Id], [genre.Id], BookStatus.Published);
            authorId = author.Id;
            genreId = genre.Id;
        }

        await using (var db = CreateDbContext())
        {
            var bookService = CreateBookService(db);
            var updated = await bookService.UpdateAsync(isbn, new UpdateBookRequest
            {
                ActorUserId = authorId,
                ExpectedVersion = 1,
                Title = "Оновлена назва",
                Status = BookStatus.Published,
                SubscriptionLevel = SubscriptionLevel.Basic,
                Pages = 350,
                Language = BookLanguage.Uk,
                AuthorIds = [authorId],
                GenreIds = [genreId]
            });

            Assert.AreEqual(2, updated.Version);
            Assert.AreEqual("Оновлена назва", updated.Title);
        }

        await using (var db = CreateDbContext())
        {
            var bookService = CreateBookService(db);
            await Assert.ThrowsExactlyAsync<ConflictException>(() =>
                bookService.UpdateAsync(isbn, new UpdateBookRequest
                {
                    ActorUserId = authorId,
                    ExpectedVersion = 1,
                    Title = "Застаріле оновлення",
                    Status = BookStatus.Published,
                    SubscriptionLevel = SubscriptionLevel.Premium,
                    Pages = 360,
                    Language = BookLanguage.En,
                    AuthorIds = [authorId],
                    GenreIds = [genreId]
                }));
        }

        await using var verifyDb = CreateDbContext();
        var persisted = await verifyDb.Books.AsNoTracking().SingleAsync(b => b.Isbn == isbn);
        Assert.AreEqual(2, persisted.Version);
        Assert.AreEqual("Оновлена назва", persisted.Title);
    }

    [TestMethod]
    public async Task ChangeStatusAsync_ValidAndInvalidTransitions_SetsPublicationDateOnFirstPublish()
    {
        const string isbn = "978-966-10-0004-1";
        Guid authorId;

        await using (var db = CreateDbContext())
        {
            var author = await SeedUserAsync(db, "status_author", "status.author@example.ua");
            var genre = await SeedGenreAsync(db, "Наукпоп");
            await SeedBookAsync(
                db,
                isbn,
                "Життєвий цикл книги",
                [author.Id],
                [genre.Id],
                status: BookStatus.Draft,
                publicationDate: null);
            authorId = author.Id;
        }

        await using var serviceDb = CreateDbContext();
        var bookService = CreateBookService(serviceDb);

        await Assert.ThrowsExactlyAsync<ConflictException>(() =>
            bookService.ChangeStatusAsync(isbn, new ChangeBookStatusRequest
            {
                ActorUserId = authorId,
                ExpectedVersion = 1,
                NewStatus = BookStatus.Archived
            }));

        var published = await bookService.ChangeStatusAsync(isbn, new ChangeBookStatusRequest
        {
            ActorUserId = authorId,
            ExpectedVersion = 1,
            NewStatus = BookStatus.Published
        });

        Assert.AreEqual(BookStatus.Published, published.Status);
        Assert.AreEqual(2, published.Version);
        Assert.AreEqual(DateOnly.FromDateTime(DateTime.UtcNow), published.Metadata.PublicationDate);
        var originalPublicationDate = published.Metadata.PublicationDate;

        await Assert.ThrowsExactlyAsync<ConflictException>(() =>
            bookService.ChangeStatusAsync(isbn, new ChangeBookStatusRequest
            {
                ActorUserId = authorId,
                ExpectedVersion = 2,
                NewStatus = BookStatus.Draft
            }));

        var archived = await bookService.ChangeStatusAsync(isbn, new ChangeBookStatusRequest
        {
            ActorUserId = authorId,
            ExpectedVersion = 2,
            NewStatus = BookStatus.Archived
        });
        Assert.AreEqual(BookStatus.Archived, archived.Status);
        Assert.AreEqual(3, archived.Version);
        Assert.AreEqual(originalPublicationDate, archived.Metadata.PublicationDate);

        await Assert.ThrowsExactlyAsync<ConflictException>(() =>
            bookService.ChangeStatusAsync(isbn, new ChangeBookStatusRequest
            {
                ActorUserId = authorId,
                ExpectedVersion = 3,
                NewStatus = BookStatus.Draft
            }));

        var republished = await bookService.ChangeStatusAsync(isbn, new ChangeBookStatusRequest
        {
            ActorUserId = authorId,
            ExpectedVersion = 3,
            NewStatus = BookStatus.Published
        });
        Assert.AreEqual(BookStatus.Published, republished.Status);
        Assert.AreEqual(4, republished.Version);
        Assert.AreEqual(originalPublicationDate, republished.Metadata.PublicationDate);
    }
}
