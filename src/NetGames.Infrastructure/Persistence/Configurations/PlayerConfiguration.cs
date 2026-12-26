using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using NetGames.Domain.Players;
using NetGames.Infrastructure.Identity;

namespace NetGames.Infrastructure.Persistence.Configurations;

internal sealed class PlayerConfiguration : IEntityTypeConfiguration<Player>
{
    public void Configure(EntityTypeBuilder<Player> builder)
    {
        builder.ToTable("Players");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever(); // The Domain creates IDs

        builder.Property(p => p.DisplayName).IsRequired().HasMaxLength(Player.DisplayNameMaxLength);
        builder.Property(p => p.UserId).IsRequired();
        builder.HasIndex(p => p.UserId).IsUnique(); // One player profile per account

        // Each Player belongs to exactly one login account
        builder.HasOne<ApplicationUser>()
               .WithOne()
               .HasForeignKey<Player>(p => p.UserId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}