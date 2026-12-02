namespace OnlineLibrary.Api.Models;

public class BookOnShelf
{
    public Guid Id { get; set; }
    public string BookIsbn { get; set; } = string.Empty;
    public Guid ShelfId { get; set; }
    public DateTimeOffset AddedAt { get; set; }

    public Book? Book { get; set; }
    public Shelf? Shelf { get; set; }
}
