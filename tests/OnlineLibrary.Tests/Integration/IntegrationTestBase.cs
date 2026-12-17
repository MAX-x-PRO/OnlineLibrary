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
}
