using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineLibrary.Api.Models;

namespace OnlineLibrary.Api.Data.Configurations;

public class BookGenreConfiguration : IEntityTypeConfiguration<BookGenre>
{
    public void Configure(EntityTypeBuilder<BookGenre> builder)
    {
        builder.ToTable("book_genre");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.BookIsbn)
            .HasColumnName("book_isbn")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.GenreId)
            .HasColumnName("genre_id")
            .IsRequired();

        builder.HasIndex(x => new { x.BookIsbn, x.GenreId })
            .IsUnique()
            .HasDatabaseName("uq_book_genre");

        builder.HasOne(x => x.Book)
            .WithMany(b => b.BookGenres)
            .HasForeignKey(x => x.BookIsbn)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Genre)
            .WithMany(g => g.BookGenres)
            .HasForeignKey(x => x.GenreId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(x => x.Book!.DeletedAt == null);
    }
}
