using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using NetGames.Domain.Matches;
using NetGames.Domain.Players;

namespace NetGames.Infrastructure.Persistence.Configurations;

internal sealed class MatchParticipantConfiguration : IEntityTypeConfiguration<MatchParticipant>
{
    public void Configure(EntityTypeBuilder<MatchParticipant> builder)
    {
        builder.ToTable("MatchParticipants");
        builder.HasKey(p => new { p.MatchId, p.PlayerId }); // A player appears once per match

        builder.Property(p => p.Outcome).HasConversion<string>().HasMaxLength(20);

        builder.HasOne<Player>()
               .WithMany()
               .HasForeignKey(p => p.PlayerId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => new { p.PlayerId, p.Outcome });
    }
}