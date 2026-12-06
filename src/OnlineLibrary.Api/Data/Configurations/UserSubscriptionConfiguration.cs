using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Data.Configurations;

public class UserSubscriptionConfiguration : IEntityTypeConfiguration<UserSubscription>
{
    public void Configure(EntityTypeBuilder<UserSubscription> builder)
    {
        builder.ToTable("user_subscription");

        builder.HasKey(x => x.UserId);

        builder.Property(x => x.UserId)
            .HasColumnName("user_id");

        builder.Property(x => x.SubscriptionDate)
            .HasColumnName("subscription_date")
            .HasColumnType("timestamptz");

        builder.Property(x => x.NextPay)
            .HasColumnName("next_pay")
            .HasColumnType("timestamptz");

        builder.Property(x => x.Plan)
            .HasColumnName("plan")
            .HasColumnType("subscription_plan")
            .HasDefaultValue(SubscriptionPlan.Basic)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        // locked via FOR UPDATE, not concurrency token
        builder.Property(x => x.Version)
            .HasColumnName("version")
            .HasDefaultValue(1)
            .IsRequired();

        builder.HasOne(x => x.User)
            .WithOne(u => u.Subscription)
            .HasForeignKey<UserSubscription>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(x => x.User!.DeletedAt == null);
    }
}
