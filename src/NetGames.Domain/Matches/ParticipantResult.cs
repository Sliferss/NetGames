namespace NetGames.Domain.Matches;

/// <summary>What a game reports for one player when a match ends.</summary>
public sealed record ParticipantResult(Guid PlayerId, MatchOutcome Outcome, int Score = 0);