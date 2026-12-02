namespace OnlineLibrary.Api.Models;

public class BookGenre
{
    public Guid Id { get; set; }
    public string BookIsbn { get; set; } = string.Empty;
    public Guid GenreId { get; set; }

    public Book? Book { get; set; }
    public Genre? Genre { get; set; }
}
