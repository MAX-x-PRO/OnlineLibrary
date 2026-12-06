using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Data.Configurations;

public class OnUserSubscriptionConfiguration : IEntityTypeConfiguration<OnUserSubscription>
{
    public void Configure(EntityTypeBuilder<OnUserSubscription> builder)
    {
        builder.ToTable("on_user_subscription");

        builder.HasKey(x => x.SubscriptionId);

        builder.Property(x => x.SubscriptionId)
            .HasColumnName("subscription_id")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.SubscriberId)
            .HasColumnName("subscriber_id")
            .IsRequired();

        builder.Property(x => x.SubscribedOnId)
            .HasColumnName("subscribed_on_id")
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

        builder.HasIndex(x => new { x.SubscriberId, x.SubscribedOnId })
            .IsUnique()
            .HasDatabaseName("uq_user_subscription");

        builder.HasOne(x => x.Subscriber)
            .WithMany(u => u.FollowingUsers)
            .HasForeignKey(x => x.SubscriberId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.SubscribedOn)
            .WithMany(u => u.Followers)
            .HasForeignKey(x => x.SubscribedOnId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(x => x.Subscriber!.DeletedAt == null && x.SubscribedOn!.DeletedAt == null);
    }
}
