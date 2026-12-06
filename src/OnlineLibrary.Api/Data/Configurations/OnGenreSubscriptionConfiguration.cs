using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Data.Configurations;

public class OnGenreSubscriptionConfiguration : IEntityTypeConfiguration<OnGenreSubscription>
{
    public void Configure(EntityTypeBuilder<OnGenreSubscription> builder)
    {
        builder.ToTable("on_genre_subscription");

        builder.HasKey(x => x.SubscriptionId);

        builder.Property(x => x.SubscriptionId)
            .HasColumnName("subscription_id")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.SubscriberId)
            .HasColumnName("subscriber_id")
            .IsRequired();

        builder.Property(x => x.GenreId)
            .HasColumnName("genre_id")
            .IsRequired();

        builder.Property(x => x.SubscriptionDate)
            .HasColumnName("subscription_date")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.Property(x => x.NotificationSettings)
            .HasColumnName("notification_settings")
            .HasColumnType("notification_setting")
            .HasDefaultValue(NotificationSetting.All)
            .IsRequired();

        builder.HasIndex(x => new { x.SubscriberId, x.GenreId })
            .IsUnique()
            .HasDatabaseName("uq_genre_subscription");

        builder.HasOne(x => x.Subscriber)
            .WithMany(u => u.GenreSubscriptions)
            .HasForeignKey(x => x.SubscriberId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Genre)
            .WithMany(g => g.Subscribers)
            .HasForeignKey(x => x.GenreId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(x => x.Subscriber!.DeletedAt == null);
    }
}
