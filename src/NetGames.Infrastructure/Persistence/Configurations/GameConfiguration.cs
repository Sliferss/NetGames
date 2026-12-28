using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using NetGames.Domain.Games;

namespace NetGames.Infrastructure.Persistence.Configurations;

internal sealed class GameConfiguration : IEntityTypeConfiguration<Game>
{
    public void Configure(EntityTypeBuilder<Game> builder)
    {
        builder.ToTable("Games");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).ValueGeneratedNever();

        builder.Property(g => g.Slug).IsRequired().HasMaxLength(Game.SlugMaxLength);
        builder.HasIndex(g => g.Slug).IsUnique();

        builder.Property(g => g.Name).IsRequired().HasMaxLength(Game.NameMaxLength);
        builder.Property(g => g.Description).IsRequired().HasMaxLength(Game.DescriptionMaxLength);
        builder.Property(g => g.IconUrl).HasMaxLength(Game.IconUrlMaxLength);
    }
}