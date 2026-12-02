namespace OnlineLibrary.Api.Models;

public class BookAuthor
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string BookIsbn { get; set; } = string.Empty;

    public User? User { get; set; }
    public Book? Book { get; set; }
}
