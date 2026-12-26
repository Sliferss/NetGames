using Microsoft.EntityFrameworkCore;

using NetGames.Application.Abstractions;
using NetGames.Application.Leaderboards;
using NetGames.Domain.Matches;

namespace NetGames.Infrastructure.Persistence.Queries;

/// <summary>Leaderboards are worked out in SQL with GROUP BY / SUM. Nothing is stored separately.</summary>
internal sealed class LeaderboardQueries(AppDbContext db) : ILeaderboardQueries
{
    public async Task<IReadOnlyList<PlayerStats>> GetTopPlayersAsync(Guid? gameId, int take, CancellationToken ct = default)
    {
        var rows = await (
                from part in CompletedResults(gameId)
                join player in db.Players on part.PlayerId equals player.Id
                group part by new { player.Id, player.DisplayName } into g
                select new
                {
                    PlayerId = g.Key.Id,
                    g.Key.DisplayName,
                    Wins = g.Sum(p => p.Outcome == MatchOutcome.Win ? 1 : 0),
                    Losses = g.Sum(p => p.Outcome == MatchOutcome.Loss ? 1 : 0),
                    Draws = g.Sum(p => p.Outcome == MatchOutcome.Draw ? 1 : 0)
                })
            .OrderByDescending(s => s.Wins)
            .ThenByDescending(s => s.Draws)
            .ThenBy(s => s.Wins + s.Losses + s.Draws)
            .ThenBy(s => s.DisplayName)
            .Take(take)
            .ToListAsync(ct);

        return rows.Select(r => new PlayerStats(r.PlayerId, r.DisplayName, r.Wins, r.Losses, r.Draws)).ToList();
    }

    public async Task<PlayerStats?> GetPlayerStatsAsync(Guid playerId, Guid? gameId, CancellationToken ct = default)
    {
        var player = await db.Players
            .Where(p => p.Id == playerId)
            .Select(p => new { p.Id, p.DisplayName })
            .FirstOrDefaultAsync(ct);

        if (player is null)
            return null;

        var counts = await CompletedResults(gameId)
            .Where(r => r.PlayerId == playerId)
            .GroupBy(r => r.Outcome)
            .Select(g => new { Outcome = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        int CountOf(MatchOutcome outcome) => counts.FirstOrDefault(c => c.Outcome == outcome)?.Count ?? 0;

        return new PlayerStats(player.Id, player.DisplayName,
            CountOf(MatchOutcome.Win), CountOf(MatchOutcome.Loss), CountOf(MatchOutcome.Draw));
    }

    /// <summary>Participants of COMPLETED matches only, optionally for one game.</summary>
    private IQueryable<MatchParticipant> CompletedResults(Guid? gameId) =>
        from part in db.MatchParticipants
        join match in db.Matches on part.MatchId equals match.Id
        where match.Status == MatchStatus.Completed && (gameId == null || match.GameId == gameId)
        select part;
}