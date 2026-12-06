using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineLibrary.Api.Models;

namespace OnlineLibrary.Api.Data.Configurations;

public class BookAuthorConfiguration : IEntityTypeConfiguration<BookAuthor>
{
    public void Configure(EntityTypeBuilder<BookAuthor> builder)
    {
        builder.ToTable("book_author");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(x => x.BookIsbn)
            .HasColumnName("book_isbn")
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(x => new { x.UserId, x.BookIsbn })
            .IsUnique()
            .HasDatabaseName("uq_book_author");

        builder.HasOne(x => x.User)
            .WithMany(u => u.AuthoredBooks)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Book)
            .WithMany(b => b.BookAuthors)
            .HasForeignKey(x => x.BookIsbn)
            .OnDelete(DeleteBehavior.Cascade);

        // keep co-author link after user soft-delete
        builder.HasQueryFilter(x => x.Book!.DeletedAt == null);
    }
}
