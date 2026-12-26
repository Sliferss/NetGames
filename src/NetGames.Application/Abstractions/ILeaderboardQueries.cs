using NetGames.Application.Leaderboards;

namespace NetGames.Application.Abstractions;

/// <summary>
/// Read-only statistics calculated from COMPLETED matches only (abandoned matches never count).
/// Ranking order: most wins, then most draws, then fewest games played, then display name.
/// </summary>
public interface ILeaderboardQueries
{
    /// <param name="gameId">A specific game, or null for all games combined.</param>
    Task<IReadOnlyList<PlayerStats>> GetTopPlayersAsync(Guid? gameId, int take, CancellationToken ct = default);

    /// <summary>Returns zeros for a player with no completed matches; null only if the player doesn't exist.</summary>
    Task<PlayerStats?> GetPlayerStatsAsync(Guid playerId, Guid? gameId, CancellationToken ct = default);
}