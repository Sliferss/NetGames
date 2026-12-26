using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using NetGames.Domain.Games;
using NetGames.Domain.Matches;

namespace NetGames.Infrastructure.Persistence.Configurations;

internal sealed class MatchConfiguration : IEntityTypeConfiguration<Match>
{
    public void Configure(EntityTypeBuilder<Match> builder)
    {
        builder.ToTable("Matches");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();

        builder.Property(m => m.Status).HasConversion<string>().HasMaxLength(20); // Stored as "Completed", not 1

        builder.HasOne<Game>()
               .WithMany()
               .HasForeignKey(m => m.GameId)
               .OnDelete(DeleteBehavior.Restrict); // Can't delete a game that has match history

        // Participants is read-only in the Domain, so EF writes to the private _participants field
        builder.HasMany(m => m.Participants)
               .WithOne()
               .HasForeignKey(p => p.MatchId)
               .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(m => m.Participants).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(m => new { m.GameId, m.Status }); // Speeds up leaderboard queries
    }
}