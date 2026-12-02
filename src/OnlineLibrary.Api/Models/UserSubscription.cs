using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Models;

public class UserSubscription
{
    public Guid UserId { get; set; }
    public DateTimeOffset? SubscriptionDate { get; set; }
    public DateTimeOffset? NextPay { get; set; }
    public SubscriptionPlan Plan { get; set; } = SubscriptionPlan.Basic;
    public DateTimeOffset UpdatedAt { get; set; }
    public int Version { get; set; } = 1;

    public User? User { get; set; }
}
