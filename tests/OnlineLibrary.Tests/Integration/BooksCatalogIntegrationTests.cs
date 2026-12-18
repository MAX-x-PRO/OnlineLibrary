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
}
