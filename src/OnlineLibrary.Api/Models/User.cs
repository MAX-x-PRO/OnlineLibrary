using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Models;

public class User
{
    public Guid Id { get; set; }
    public string Nickname { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PassHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.User;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public UserProfile? Profile { get; set; }
    public UserSubscription? Subscription { get; set; }
    public ICollection<Shelf> Shelves { get; set; } = new List<Shelf>();
    public ICollection<Rate> Rates { get; set; } = new List<Rate>();
    public ICollection<BookAuthor> AuthoredBooks { get; set; } = new List<BookAuthor>();
    public ICollection<OnUserSubscription> FollowingUsers { get; set; } = new List<OnUserSubscription>();
    public ICollection<OnUserSubscription> Followers { get; set; } = new List<OnUserSubscription>();
    public ICollection<OnGenreSubscription> GenreSubscriptions { get; set; } = new List<OnGenreSubscription>();
}
