using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Models;

public class OnUserSubscription
{
    public Guid SubscriptionId { get; set; }
    public Guid SubscriberId { get; set; }
    public Guid SubscribedOnId { get; set; }
    public DateTimeOffset SubscriptionDate { get; set; }
    public NotificationSetting NotificationSettings { get; set; } = NotificationSetting.All;

    public User? Subscriber { get; set; }
    public User? SubscribedOn { get; set; }
}
