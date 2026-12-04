using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineLibrary.Api.Models;

namespace OnlineLibrary.Api.Data.Configurations;

public class GenreConfiguration : IEntityTypeConfiguration<Genre>
{
    public void Configure(EntityTypeBuilder<Genre> builder)
    {
        builder.ToTable("genre");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.ParentGenreId)
            .HasColumnName("parent_genre_id");

        builder.Property(x => x.Title)
            .HasColumnName("title")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasColumnName("description");

        builder.HasOne(x => x.ParentGenre)
            .WithMany(g => g.SubGenres)
            .HasForeignKey(x => x.ParentGenreId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
