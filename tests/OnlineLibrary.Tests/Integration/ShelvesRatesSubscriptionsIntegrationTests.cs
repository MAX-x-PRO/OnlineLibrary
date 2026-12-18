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
}
