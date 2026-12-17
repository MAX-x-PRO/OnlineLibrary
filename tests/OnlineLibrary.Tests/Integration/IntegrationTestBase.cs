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

    protected static async Task<Book> SeedBookAsync(
        AppDbContext dbContext,
        string isbn,
        string title,
        IReadOnlyCollection<Guid> authorIds,
        IReadOnlyCollection<Guid> genreIds,
        BookStatus status = BookStatus.Published,
        SubscriptionLevel subscriptionLevel = SubscriptionLevel.Guest,
        BookLanguage language = BookLanguage.Uk,
        int? pages = 300,
        DateOnly? publicationDate = null,
        string? description = null)
    {
        var now = DateTimeOffset.UtcNow;
        var resolvedPubDate = publicationDate ??
            (status == BookStatus.Published ? DateOnly.FromDateTime(now.UtcDateTime) : null);

        var book = new Book
        {
            Isbn = isbn,
            Title = title,
            Status = status,
            SubscriptionLevel = subscriptionLevel,
            CreatedAt = now,
            UpdatedAt = now,
            DeletedAt = null,
            Version = 1
        };

        var metadata = new BookMetadata
        {
            BookIsbn = isbn,
            Description = description,
            PublicationDate = resolvedPubDate,
            Pages = pages,
            Language = language
        };

        dbContext.Books.Add(book);
        dbContext.BookMetadata.Add(metadata);

        foreach (var authorId in authorIds.Distinct())
        {
            dbContext.BookAuthors.Add(new BookAuthor
            {
                Id = Guid.NewGuid(),
                UserId = authorId,
                BookIsbn = isbn
            });
        }

        foreach (var genreId in genreIds.Distinct())
        {
            dbContext.BookGenres.Add(new BookGenre
            {
                Id = Guid.NewGuid(),
                BookIsbn = isbn,
                GenreId = genreId
            });
        }

        await dbContext.SaveChangesAsync();
        return book;
    }

    private static async Task EnsureInitializedAsync()
    {
        if (_initialized)
        {
            return;
        }

        await InitLock.WaitAsync();
        try
        {
            if (_initialized)
            {
                return;
            }

            var validatedConnectionString = ValidateTestDatabaseConnectionString(ConnectionString);
            var migrationsPath = MigrationsPath;

            DatabaseInitializer.Initialize(validatedConnectionString, migrationsPath, runSeed: false);

            var dataSourceBuilder = new NpgsqlDataSourceBuilder(validatedConnectionString);
            dataSourceBuilder.MapEnum<UserRole>("user_role");
            dataSourceBuilder.MapEnum<SubscriptionPlan>("subscription_plan");
            dataSourceBuilder.MapEnum<BookStatus>("book_status");
            dataSourceBuilder.MapEnum<SubscriptionLevel>("subscription_level");
            dataSourceBuilder.MapEnum<BookLanguage>("book_language");
            dataSourceBuilder.MapEnum<NotificationSetting>("notification_setting");
            dataSourceBuilder.MapEnum<RateType>("rate_type");
            dataSourceBuilder.MapEnum<RateStatus>("rate_status");

            _dataSource = dataSourceBuilder.Build();
            _initialized = true;
        }
        finally
        {
            InitLock.Release();
        }
    }

    private static string ValidateTestDatabaseConnectionString(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Рядок підключення до тестової БД не може бути порожнім.");
        }

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        if (string.IsNullOrWhiteSpace(builder.Database) ||
            !builder.Database.Contains("test", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Зупинено запуск інтеграційних тестів з міркувань безпеки: цільова БД '{builder.Database}' не містить 'test' у назві.");
        }

        return connectionString;
    }

    private static string ResolveMigrationsPath()
    {
        var outputMigrations = Path.Combine(AppContext.BaseDirectory, "migrations");
        if (File.Exists(Path.Combine(outputMigrations, "001_initial_schema.sql")))
        {
            return outputMigrations;
        }

        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, "migrations");
            if (File.Exists(Path.Combine(candidate, "001_initial_schema.sql")))
            {
                return candidate;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException(
            $"Не вдалося знайти каталог міграцій із файлом '001_initial_schema.sql' відносно '{AppContext.BaseDirectory}'.");
    }
}
