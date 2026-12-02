namespace OnlineLibrary.Api.Models;

public class Genre
{
    public Guid Id { get; set; }
    public Guid? ParentGenreId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public Genre? ParentGenre { get; set; }
    public ICollection<Genre> SubGenres { get; set; } = new List<Genre>();
    public ICollection<BookGenre> BookGenres { get; set; } = new List<BookGenre>();
    public ICollection<OnGenreSubscription> Subscribers { get; set; } = new List<OnGenreSubscription>();
}
