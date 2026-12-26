using NetGames.Application.Abstractions;
using NetGames.Application.Common;
using NetGames.Domain.Matches;

namespace NetGames.Application.Matches;

/// <summary>The API every team game uses to start matches and report results.</summary>
public class MatchService(
    IGameRepository games,
    IPlayerRepository players,
    IMatchRepository matches,
    IUnitOfWork unitOfWork,
    TimeProvider time)
{
    public async Task<Guid> StartMatchAsync(string gameSlug, IReadOnlyCollection<Guid> playerIds, CancellationToken ct = default)
    {
        var game = await games.GetBySlugAsync(gameSlug.Trim().ToLowerInvariant(), ct)
            ?? throw new NotFoundException($"Game '{gameSlug}' was not found.");

        var foundPlayers = await players.GetByIdsAsync(playerIds, ct);
        if (foundPlayers.Count != playerIds.Distinct().Count())
            throw new NotFoundException("One or more players were not found.");

        var match = Match.Start(game, foundPlayers, Now());
        matches.Add(match);
        await unitOfWork.SaveChangesAsync(ct);

        return match.Id;
    }

    public async Task CompleteMatchAsync(Guid matchId, IReadOnlyCollection<ParticipantResult> results, CancellationToken ct = default)
    {
        var match = await GetMatchAsync(matchId, ct);
        match.Complete(results, Now());
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task AbandonMatchAsync(Guid matchId, CancellationToken ct = default)
    {
        var match = await GetMatchAsync(matchId, ct);
        match.Abandon(Now());
        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task<Match> GetMatchAsync(Guid matchId, CancellationToken ct) =>
        await matches.GetByIdAsync(matchId, ct)
            ?? throw new NotFoundException("Match not found.");

    private DateTime Now() => time.GetUtcNow().UtcDateTime;
}