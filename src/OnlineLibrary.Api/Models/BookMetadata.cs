using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Models;

public class BookMetadata
{
    public string BookIsbn { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateOnly? PublicationDate { get; set; }
    public int? Pages { get; set; }
    public BookLanguage Language { get; set; } = BookLanguage.Uk;

    public Book? Book { get; set; }
}
