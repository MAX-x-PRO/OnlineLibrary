using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineLibrary.Api.Models;

namespace OnlineLibrary.Api.Data.Configurations;

public class BookOnShelfConfiguration : IEntityTypeConfiguration<BookOnShelf>
{
    public void Configure(EntityTypeBuilder<BookOnShelf> builder)
    {
        builder.ToTable("book_on_shelf");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.BookIsbn)
            .HasColumnName("book_isbn")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.ShelfId)
            .HasColumnName("shelf_id")
            .IsRequired();

        builder.Property(x => x.AddedAt)
            .HasColumnName("added_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.HasIndex(x => new { x.BookIsbn, x.ShelfId })
            .IsUnique()
            .HasDatabaseName("uq_book_on_shelf");

        builder.HasOne(x => x.Book)
            .WithMany(b => b.BookShelves)
            .HasForeignKey(x => x.BookIsbn)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Shelf)
            .WithMany(s => s.BooksOnShelf)
            .HasForeignKey(x => x.ShelfId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(x => x.Book!.DeletedAt == null);
    }
}
