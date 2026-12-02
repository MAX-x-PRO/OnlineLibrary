namespace OnlineLibrary.Api.Models;

public class UserProfile
{
    public Guid UserId { get; set; }
    public string? AvatarImageUrl { get; set; }
    public string? ProfileDescription { get; set; }
    public string? Name { get; set; }
    public string? Surname { get; set; }
    public string? Phone { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public User? User { get; set; }
}
