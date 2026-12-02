using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Models;

public class Rate
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string BookIsbn { get; set; } = string.Empty;
    public string? Text { get; set; }
    public int? Rating { get; set; }
    public RateType Type { get; set; }
    public RateStatus Status { get; set; } = RateStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public int Version { get; set; } = 1;

    public User? User { get; set; }
    public Book? Book { get; set; }
}
