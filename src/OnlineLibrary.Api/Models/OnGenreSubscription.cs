using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Models;

public class OnGenreSubscription
{
    public Guid SubscriptionId { get; set; }
    public Guid SubscriberId { get; set; }
    public Guid GenreId { get; set; }
    public DateTimeOffset SubscriptionDate { get; set; }
    public NotificationSetting NotificationSettings { get; set; } = NotificationSetting.All;

    public User? Subscriber { get; set; }
    public Genre? Genre { get; set; }
}
