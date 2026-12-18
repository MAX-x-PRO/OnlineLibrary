using Microsoft.EntityFrameworkCore;
using Npgsql;
using OnlineLibrary.Api.DTOs.Genres;
using OnlineLibrary.Api.DTOs.Users;
using OnlineLibrary.Api.Exceptions;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Tests.Integration;

[TestClass, DoNotParallelize]
public sealed class UsersAndGenresIntegrationTests : IntegrationTestBase
{
    [TestMethod]
    public async Task RegisterAsync_CreatesUserProfileAndSubscriptionAtomicallyWithPbkdf2Hash()
    {
        UserDetailsDto created;
        await using (var db = CreateDbContext())
        {
            var userService = CreateUserService(db);
            created = await userService.RegisterAsync(new RegisterUserRequest
            {
                Nickname = "olena_reader",
                Email = "  Olena.Reader@Example.UA  ",
                Password = "SecurePassword!2026",
                Name = "Олена",
                Surname = "Коваленко",
                Phone = "+380501234567",
                ProfileDescription = "Читачка фантастики",
                Plan = SubscriptionPlan.Premium,
                DurationMonths = 2
            });
        }

        Assert.AreEqual("olena_reader", created.Nickname);
        Assert.AreEqual("olena.reader@example.ua", created.Email);
        Assert.AreEqual(UserRole.User, created.Role);
        Assert.IsNotNull(created.Profile);
        Assert.AreEqual("+380501234567", created.Profile.Phone);
        Assert.AreEqual("Олена", created.Profile.Name);
        Assert.IsNotNull(created.Subscription);
        Assert.AreEqual(SubscriptionPlan.Premium, created.Subscription.Plan);
        Assert.AreEqual(1, created.Subscription.Version);
        Assert.IsNotNull(created.Subscription.SubscriptionDate);
        Assert.IsNotNull(created.Subscription.NextPay);

        var expectedNextPay = created.Subscription.SubscriptionDate.Value.AddMonths(2);
        Assert.IsLessThan(1.0, Math.Abs((created.Subscription.NextPay.Value - expectedNextPay).TotalSeconds));

        await using var verifyDb = CreateDbContext();
        var user = await verifyDb.Users
            .AsNoTracking()
            .Include(u => u.Profile)
            .Include(u => u.Subscription)
            .SingleAsync(u => u.Id == created.Id);

        Assert.IsTrue(user.PassHash.StartsWith("pbkdf2-sha256$100000$", StringComparison.Ordinal));
        var hasher = CreatePasswordHasher();
        Assert.IsTrue(hasher.VerifyPassword("SecurePassword!2026", user.PassHash));
        Assert.IsFalse(hasher.VerifyPassword("WrongPassword!2026", user.PassHash));
        Assert.IsNotNull(user.Profile);
        Assert.IsNotNull(user.Subscription);
    }

    [TestMethod]
    public async Task RegisterAsync_DuplicatePhone_RollsBackTransactionWithoutPartialRows()
    {
        await using (var db = CreateDbContext())
        {
            var userService = CreateUserService(db);
            await userService.RegisterAsync(new RegisterUserRequest
            {
                Nickname = "first_user",
                Email = "first@example.ua",
                Password = "Password123!",
                Phone = "+380509998877",
                Plan = SubscriptionPlan.Basic
            });
        }

        DbUpdateException? thrown;
        await using (var db = CreateDbContext())
        {
            var userService = CreateUserService(db);
            thrown = await Assert.ThrowsExactlyAsync<DbUpdateException>(() =>
                userService.RegisterAsync(new RegisterUserRequest
                {
                    Nickname = "second_user",
                    Email = "second@example.ua",
                    Password = "Password123!",
                    Phone = "+380509998877",
                    Plan = SubscriptionPlan.Premium,
                    DurationMonths = 1
                }));
        }

        Assert.IsNotNull(thrown);
        var pgEx = thrown.InnerException as PostgresException;
        Assert.IsNotNull(pgEx);
        Assert.AreEqual(PostgresErrorCodes.UniqueViolation, pgEx.SqlState);
        Assert.AreEqual("uq_user_profile_phone", pgEx.ConstraintName);

        await using var verifyDb = CreateDbContext();
        Assert.AreEqual(1, await verifyDb.Users.IgnoreQueryFilters().CountAsync());
        Assert.AreEqual(1, await verifyDb.UserProfiles.IgnoreQueryFilters().CountAsync());
        Assert.AreEqual(1, await verifyDb.UserSubscriptions.IgnoreQueryFilters().CountAsync());
        Assert.IsFalse(await verifyDb.Users.IgnoreQueryFilters().AnyAsync(u => u.Nickname == "second_user"));
    }

    [TestMethod]
    public async Task UpdateSubscriptionAsync_ConcurrentForUpdate_IncrementsVersionAndMonthsWithoutLostUpdate()
    {
        UserDetailsDto registered;
        await using (var db = CreateDbContext())
        {
            var userService = CreateUserService(db);
            registered = await userService.RegisterAsync(new RegisterUserRequest
            {
                Nickname = "concurrent_user",
                Email = "concurrent@example.ua",
                Password = "Password123!",
                Plan = SubscriptionPlan.Premium,
                DurationMonths = 1
            });
        }

        Assert.IsNotNull(registered.Subscription?.NextPay);
        var initialNextPay = registered.Subscription.NextPay.Value;
        var initialVersion = registered.Subscription.Version;

        async Task ExtendAsync(int months)
        {
            await using var taskDb = CreateDbContext();
            var taskService = CreateUserService(taskDb);
            await taskService.UpdateSubscriptionAsync(
                registered.Id,
                new UpdateUserSubscriptionRequest
                {
                    ActorUserId = registered.Id,
                    Plan = SubscriptionPlan.Premium,
                    DurationMonths = months
                });
        }

        await Task.WhenAll(ExtendAsync(1), ExtendAsync(2));

        await using var verifyDb = CreateDbContext();
        var updatedSub = await verifyDb.UserSubscriptions
            .AsNoTracking()
            .SingleAsync(s => s.UserId == registered.Id);

        Assert.AreEqual(initialVersion + 2, updatedSub.Version);
        Assert.AreEqual(SubscriptionPlan.Premium, updatedSub.Plan);
        Assert.IsNotNull(updatedSub.NextPay);

        var expectedNextPay = initialNextPay.AddMonths(3);
        Assert.IsLessThan(1.0, Math.Abs((updatedSub.NextPay.Value - expectedNextPay).TotalSeconds));
    }
}
