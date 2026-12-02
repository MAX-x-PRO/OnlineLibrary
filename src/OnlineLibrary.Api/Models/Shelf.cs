namespace OnlineLibrary.Api.Models;

public class Shelf
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public User? User { get; set; }
    public ICollection<BookOnShelf> BooksOnShelf { get; set; } = new List<BookOnShelf>();
}
