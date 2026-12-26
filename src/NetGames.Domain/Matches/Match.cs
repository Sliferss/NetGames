using NetGames.Domain.Common;
using NetGames.Domain.Games;
using NetGames.Domain.Players;

namespace NetGames.Domain.Matches;

/// <summary>A single played session of a game. Leaderboards are calculated from completed matches.</summary>
public class Match : Entity
{
    private readonly List<MatchParticipant> _participants = [];

    public Guid GameId { get; private set; }
    public MatchStatus Status { get; private set; }
    public DateTime StartedAtUtc { get; private set; }
    public DateTime? EndedAtUtc { get; private set; }
    public IReadOnlyCollection<MatchParticipant> Participants => _participants.AsReadOnly();

    private Match() { } // Required by EF Core

    public static Match Start(Game game, IEnumerable<Player> players, DateTime nowUtc)
    {
        if (!game.IsEnabled)
            throw new DomainException($"{game.Name} is not currently available.");

        var distinctPlayers = players.DistinctBy(p => p.Id).ToList();

        if (distinctPlayers.Count < game.MinPlayers || distinctPlayers.Count > game.MaxPlayers)
            throw new DomainException(
                $"{game.Name} needs {game.MinPlayers}–{game.MaxPlayers} players, but {distinctPlayers.Count} joined.");

        var match = new Match
        {
            GameId = game.Id,
            Status = MatchStatus.InProgress,
            StartedAtUtc = nowUtc
        };

        match._participants.AddRange(distinctPlayers.Select(p => new MatchParticipant(match.Id, p.Id)));
        return match;
    }

    public void Complete(IReadOnlyCollection<ParticipantResult> results, DateTime nowUtc)
    {
        EnsureInProgress();

        var participantsById = _participants.ToDictionary(p => p.PlayerId);

        // Validate everything first, so a bad result can't leave the match half-updated.
        var everyPlayerExactlyOnce =
            results.Count == participantsById.Count &&
            results.Select(r => r.PlayerId).Distinct().Count() == results.Count &&
            results.All(r => participantsById.ContainsKey(r.PlayerId));

        if (!everyPlayerExactlyOnce)
            throw new DomainException("Exactly one result is required for each player in the match.");
        if (results.Any(r => r.Outcome == MatchOutcome.Undecided))
            throw new DomainException("Every player needs a final outcome (Win, Loss or Draw).");

        foreach (var result in results)
            participantsById[result.PlayerId].RecordResult(result.Outcome, result.Score);

        Status = MatchStatus.Completed;
        EndedAtUtc = nowUtc;
    }

    public void Abandon(DateTime nowUtc)
    {
        EnsureInProgress();
        Status = MatchStatus.Abandoned;
        EndedAtUtc = nowUtc;
    }

    private void EnsureInProgress()
    {
        if (Status != MatchStatus.InProgress)
            throw new DomainException($"This match is already {Status.ToString().ToLowerInvariant()}.");
    }
}