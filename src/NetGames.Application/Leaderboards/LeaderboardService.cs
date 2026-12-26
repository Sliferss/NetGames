using NetGames.Application.Abstractions;
using NetGames.Application.Common;

namespace NetGames.Application.Leaderboards;

public class LeaderboardService(ILeaderboardQueries queries, IGameRepository games)
{
    public const int MaxEntries = 100;

    /// <param name="gameSlug">A specific game, or null for the overall leaderboard.</param>
    public async Task<IReadOnlyList<LeaderboardEntry>> GetLeaderboardAsync(
        string? gameSlug = null, int top = 10, CancellationToken ct = default)
    {
        var gameId = await ResolveGameIdAsync(gameSlug, ct);
        var stats = await queries.GetTopPlayersAsync(gameId, Math.Clamp(top, 1, MaxEntries), ct);

        return stats.Select((s, index) => new LeaderboardEntry(index + 1, s)).ToList();
    }

    public async Task<PlayerStats> GetPlayerStatsAsync(Guid playerId, string? gameSlug = null, CancellationToken ct = default)
    {
        var gameId = await ResolveGameIdAsync(gameSlug, ct);
        return await queries.GetPlayerStatsAsync(playerId, gameId, ct)
            ?? throw new NotFoundException("Player not found.");
    }

    private async Task<Guid?> ResolveGameIdAsync(string? gameSlug, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(gameSlug))
            return null;

        var game = await games.GetBySlugAsync(gameSlug.Trim().ToLowerInvariant(), ct)
            ?? throw new NotFoundException($"Game '{gameSlug}' was not found.");

        return game.Id;
    }
}