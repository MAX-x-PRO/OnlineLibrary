using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Data.Configurations;

public class BookMetadataConfiguration : IEntityTypeConfiguration<BookMetadata>
{
    public void Configure(EntityTypeBuilder<BookMetadata> builder)
    {
        builder.ToTable("book_metadata");

        builder.HasKey(x => x.BookIsbn);

        builder.Property(x => x.BookIsbn)
            .HasColumnName("book_isbn")
            .HasMaxLength(20)
            .ValueGeneratedNever();

        builder.Property(x => x.Description)
            .HasColumnName("description");

        builder.Property(x => x.PublicationDate)
            .HasColumnName("publication_date")
            .HasColumnType("date");

        builder.Property(x => x.Pages)
            .HasColumnName("pages");

        builder.Property(x => x.Language)
            .HasColumnName("language")
            .HasColumnType("book_language")
            .HasDefaultValue(BookLanguage.Uk)
            .IsRequired();

        builder.HasOne(x => x.Book)
            .WithOne(b => b.Metadata)
            .HasForeignKey<BookMetadata>(x => x.BookIsbn)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(x => x.Book!.DeletedAt == null);
    }
}
