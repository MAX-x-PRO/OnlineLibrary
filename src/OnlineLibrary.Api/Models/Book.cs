using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Models;

public class Book
{
    public string Isbn { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public BookStatus Status { get; set; } = BookStatus.Draft;
    public SubscriptionLevel SubscriptionLevel { get; set; } = SubscriptionLevel.Guest;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public int Version { get; set; } = 1;

    public BookMetadata? Metadata { get; set; }
    public ICollection<BookAuthor> BookAuthors { get; set; } = new List<BookAuthor>();
    public ICollection<BookGenre> BookGenres { get; set; } = new List<BookGenre>();
    public ICollection<BookOnShelf> BookShelves { get; set; } = new List<BookOnShelf>();
    public ICollection<Rate> Rates { get; set; } = new List<Rate>();
}
