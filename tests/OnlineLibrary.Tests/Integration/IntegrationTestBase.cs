using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;
using OnlineLibrary.Api.Data;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;
using OnlineLibrary.Api.Repositories;
using OnlineLibrary.Api.Services;

namespace OnlineLibrary.Tests.Integration;

public abstract class IntegrationTestBase
{
    private const string ConnectionStringEnvVar = "ONLINE_LIBRARY_TEST_DB";
    private const string DefaultTestConnectionString =
        "Host=localhost;Port=5433;Database=online_library_test;Username=postgres;Password=postgres";

    private static readonly SemaphoreSlim InitLock = new(1, 1);
    private static readonly SemaphoreSlim TestExecutionLock = new(1, 1);

    private static bool _initialized;
    private static string? _connectionString;
    private static string? _migrationsPath;
    private static NpgsqlDataSource? _dataSource;

    private bool _executionLockHeld;

    protected static string ConnectionString =>
        _connectionString ??= ValidateTestDatabaseConnectionString(
            Environment.GetEnvironmentVariable(ConnectionStringEnvVar) ?? DefaultTestConnectionString);

    protected static string MigrationsPath =>
        _migrationsPath ??= ResolveMigrationsPath();

    protected static NpgsqlDataSource DataSource =>
        _dataSource ?? throw new InvalidOperationException("NpgsqlDataSource ще не ініціалізовано.");

    [TestInitialize]
    public async Task BaseTestInitializeAsync()
    {
        _ = ValidateTestDatabaseConnectionString(ConnectionString);

        await TestExecutionLock.WaitAsync();
        _executionLockHeld = true;

        try
        {
            await EnsureInitializedAsync();
            await TruncateDomainTablesAsync();
        }
        catch
        {
            _executionLockHeld = false;
            TestExecutionLock.Release();
            throw;
        }
    }

    [TestCleanup]
    public async Task BaseTestCleanupAsync()
    {
        try
        {
            if (_initialized)
            {
                await TruncateDomainTablesAsync();
            }
        }
        finally
        {
            if (_executionLockHeld)
            {
                _executionLockHeld = false;
                TestExecutionLock.Release();
            }
        }
    }

    protected static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(DataSource, npgsql =>
            {
                npgsql.MapEnum<UserRole>("user_role");
                npgsql.MapEnum<SubscriptionPlan>("subscription_plan");
                npgsql.MapEnum<BookStatus>("book_status");
                npgsql.MapEnum<SubscriptionLevel>("subscription_level");
                npgsql.MapEnum<BookLanguage>("book_language");
                npgsql.MapEnum<NotificationSetting>("notification_setting");
                npgsql.MapEnum<RateType>("rate_type");
                npgsql.MapEnum<RateStatus>("rate_status");
            })
            .UseSnakeCaseNamingConvention()
            .ConfigureWarnings(warnings =>
                warnings.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning))
            .Options;

        return new AppDbContext(options);
    }

    protected static IPasswordHasher CreatePasswordHasher() => new PasswordHasher();

    protected static IActorGuard CreateActorGuard(AppDbContext dbContext) =>
        new ActorGuard(new UserRepository(dbContext));

    protected static IUserService CreateUserService(AppDbContext dbContext) =>
        new UserService(new UserRepository(dbContext), CreatePasswordHasher(), CreateActorGuard(dbContext));

    protected static IGenreService CreateGenreService(AppDbContext dbContext) =>
        new GenreService(new GenreRepository(dbContext), CreateActorGuard(dbContext));

    protected static IBookService CreateBookService(AppDbContext dbContext) =>
        new BookService(new BookRepository(dbContext), new GenreRepository(dbContext), CreateActorGuard(dbContext));

    protected static IShelfService CreateShelfService(AppDbContext dbContext) =>
        new ShelfService(new ShelfRepository(dbContext), CreateActorGuard(dbContext));

    protected static IRateService CreateRateService(AppDbContext dbContext) =>
        new RateService(new RateRepository(dbContext), CreateActorGuard(dbContext));

    protected static ISubscriptionService CreateSubscriptionService(AppDbContext dbContext) =>
        new SubscriptionService(new SubscriptionRepository(dbContext), new GenreRepository(dbContext), CreateActorGuard(dbContext));

    protected static IAnalyticsService CreateAnalyticsService(AppDbContext dbContext) =>
        new AnalyticsService(new AnalyticsRepository(dbContext));

    protected static async Task TruncateDomainTablesAsync()
    {
        var validatedConnectionString = ValidateTestDatabaseConnectionString(ConnectionString);
        await using var connection = new NpgsqlConnection(validatedConnectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            TRUNCATE TABLE
                on_genre_subscription,
                on_user_subscription,
                book_genre,
                book_on_shelf,
                book_author,
                rate,
                shelf,
                genre,
                book_metadata,
                book,
                user_subscription,
                user_profile,
                users
            RESTART IDENTITY CASCADE;
            """;
        await command.ExecuteNonQueryAsync();
    }

    protected static async Task<User> SeedUserAsync(
        AppDbContext dbContext,
        string nickname,
        string email,
        UserRole role = UserRole.User,
        string? phone = null,
        SubscriptionPlan plan = SubscriptionPlan.Basic,
        int durationMonths = 1,
        string password = "StrongPassword123!")
    {
        var now = DateTimeOffset.UtcNow;
        var userId = Guid.NewGuid();
        var hasher = CreatePasswordHasher();

        var user = new User
        {
            Id = userId,
            Nickname = nickname,
            Email = email.Trim().ToLowerInvariant(),
            PassHash = hasher.HashPassword(password),
            Role = role,
            CreatedAt = now,
            UpdatedAt = now,
            DeletedAt = null
        };

        var profile = new UserProfile
        {
            UserId = userId,
            Phone = phone,
            UpdatedAt = now
        };

        var subscription = new UserSubscription
        {
            UserId = userId,
            Plan = plan,
            SubscriptionDate = plan == SubscriptionPlan.Premium ? now : null,
            NextPay = plan == SubscriptionPlan.Premium ? now.AddMonths(durationMonths) : null,
            UpdatedAt = now,
            Version = 1
        };

        dbContext.Users.Add(user);
        dbContext.UserProfiles.Add(profile);
        dbContext.UserSubscriptions.Add(subscription);
        await dbContext.SaveChangesAsync();

        return user;
    }

    protected static async Task<Genre> SeedGenreAsync(
        AppDbContext dbContext,
        string title,
        Guid? parentGenreId = null,
        string? description = null)
    {
        var genre = new Genre
        {
            Id = Guid.NewGuid(),
            Title = title,
            ParentGenreId = parentGenreId,
            Description = description
        };

        dbContext.Genres.Add(genre);
        await dbContext.SaveChangesAsync();

        return genre;
    }
}
