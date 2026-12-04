using Microsoft.EntityFrameworkCore;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<UserSubscription> UserSubscriptions => Set<UserSubscription>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<BookMetadata> BookMetadata => Set<BookMetadata>();
    public DbSet<Genre> Genres => Set<Genre>();
    public DbSet<Shelf> Shelves => Set<Shelf>();
    public DbSet<Rate> Rates => Set<Rate>();
    public DbSet<BookAuthor> BookAuthors => Set<BookAuthor>();
    public DbSet<BookOnShelf> BooksOnShelves => Set<BookOnShelf>();
    public DbSet<BookGenre> BookGenres => Set<BookGenre>();
    public DbSet<OnUserSubscription> OnUserSubscriptions => Set<OnUserSubscription>();
    public DbSet<OnGenreSubscription> OnGenreSubscriptions => Set<OnGenreSubscription>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasPostgresEnum<UserRole>("user_role");
        modelBuilder.HasPostgresEnum<SubscriptionPlan>("subscription_plan");
        modelBuilder.HasPostgresEnum<BookStatus>("book_status");
        modelBuilder.HasPostgresEnum<SubscriptionLevel>("subscription_level");
        modelBuilder.HasPostgresEnum<BookLanguage>("book_language");
        modelBuilder.HasPostgresEnum<NotificationSetting>("notification_setting");
        modelBuilder.HasPostgresEnum<RateType>("rate_type");
        modelBuilder.HasPostgresEnum<RateStatus>("rate_status");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
