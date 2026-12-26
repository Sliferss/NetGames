using NetGames.Domain.Players;

namespace NetGames.Application.Players;

public sealed record PlayerProfile(Guid Id, string DisplayName, DateTime JoinedAtUtc)
{
    public static PlayerProfile From(Player player) =>
        new(player.Id, player.DisplayName, player.JoinedAtUtc);
}