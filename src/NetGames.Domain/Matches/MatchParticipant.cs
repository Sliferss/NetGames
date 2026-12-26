namespace NetGames.Domain.Matches;

/// <summary>One player's seat in a match, and how they did.</summary>
public class MatchParticipant
{
    public Guid MatchId { get; private set; }
    public Guid PlayerId { get; private set; }
    public MatchOutcome Outcome { get; private set; } = MatchOutcome.Undecided;
    public int Score { get; private set; }

    private MatchParticipant() { } // Required by EF Core

    internal MatchParticipant(Guid matchId, Guid playerId)
    {
        MatchId = matchId;
        PlayerId = playerId;
    }

    internal void RecordResult(MatchOutcome outcome, int score)
    {
        Outcome = outcome;
        Score = score;
    }
}