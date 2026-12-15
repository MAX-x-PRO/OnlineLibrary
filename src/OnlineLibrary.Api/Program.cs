using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;
using OnlineLibrary.Api.Data;
using OnlineLibrary.Api.Exceptions;
using OnlineLibrary.Api.Models.Enums;
using OnlineLibrary.Api.Repositories;
using OnlineLibrary.Api.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Не задано рядок підключення до БД у конфігурації 'ConnectionStrings:DefaultConnection'.");
}

var runSeed = builder.Configuration.GetValue<bool>("Database:RunSeed");

var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
dataSourceBuilder.MapEnum<UserRole>("user_role");
dataSourceBuilder.MapEnum<SubscriptionPlan>("subscription_plan");
dataSourceBuilder.MapEnum<BookStatus>("book_status");
dataSourceBuilder.MapEnum<SubscriptionLevel>("subscription_level");
dataSourceBuilder.MapEnum<BookLanguage>("book_language");
dataSourceBuilder.MapEnum<NotificationSetting>("notification_setting");
dataSourceBuilder.MapEnum<RateType>("rate_type");
dataSourceBuilder.MapEnum<RateStatus>("rate_status");
var dataSource = dataSourceBuilder.Build();

builder.Services.AddSingleton(dataSource);

builder.Services.AddDbContext<AppDbContext>(options =>
    options
        .UseNpgsql(dataSource, npgsql =>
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
            warnings.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning)));

builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IGenreRepository, GenreRepository>();
builder.Services.AddScoped<IBookRepository, BookRepository>();
builder.Services.AddScoped<IShelfRepository, ShelfRepository>();
builder.Services.AddScoped<IRateRepository, RateRepository>();
builder.Services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
builder.Services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();
builder.Services.AddScoped<IActorGuard, ActorGuard>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IGenreService, GenreService>();
builder.Services.AddScoped<IBookService, BookService>();
builder.Services.AddScoped<IShelfService, ShelfService>();
builder.Services.AddScoped<IRateService, RateService>();
builder.Services.AddScoped<ISubscriptionService, SubscriptionService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
});

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var problemDetails = new ValidationProblemDetails(context.ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Помилка валідації запиту",
                Detail = "Перевірте коректність введених полів запиту.",
                Instance = context.HttpContext.Request.Path
            };

            return new BadRequestObjectResult(problemDetails)
            {
                ContentTypes = { "application/problem+json" }
            };
        };
    });

builder.Services.AddOpenApi();

var app = builder.Build();

DatabaseInitializer.Initialize(connectionString, runSeed, app.Logger);

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapOpenApi();
app.MapScalarApiReference();

app.UseAuthorization();
app.MapControllers();

app.MapGet("/health", async (AppDbContext dbContext, ILogger<Program> logger, CancellationToken cancellationToken) =>
{
    try
    {
        await dbContext.Database.ExecuteSqlRawAsync("SELECT 1;", cancellationToken);
        var activeUsers = await dbContext.Users.AsNoTracking().CountAsync(cancellationToken);
        var sampleRole = await dbContext.Users
            .AsNoTracking()
            .OrderBy(u => u.CreatedAt)
            .Select(u => u.Role)
            .FirstOrDefaultAsync(cancellationToken);

        return Results.Ok(new
        {
            status = "healthy",
            database = "connected",
            activeUsers,
            sampleRole,
            timestamp = DateTimeOffset.UtcNow
        });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Перевірка стану БД (GET /health) завершилася помилкою.");
        return Results.Problem(
            title: "База даних недоступна",
            detail: "Не вдалося виконати перевірку з'єднання з PostgreSQL.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
.WithName("HealthCheck")
.WithTags("Health");

app.Run();

public partial class Program;
