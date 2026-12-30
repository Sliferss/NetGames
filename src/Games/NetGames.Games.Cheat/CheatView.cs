namespace NetGames.Games.Cheat;

/// <summary>The last play, as everyone sees it: who, how many, and what they claimed. Never the real cards.</summary>
public sealed record CheatPlay(Guid PlayerId, int Count, Rank Claimed, DateTimeOffset At);

/// <summary>
/// What happened at the last Cheat call. The played cards are turned face up for everyone,
/// so they're safe to show. Number goes up with every call, so the screen knows when a new one happens.
/// </summary>
public sealed record CheatReveal(
    int Number,
    Guid CallerId,
    Guid PlayerId,
    Rank Claimed,
    IReadOnlyList<Card> Cards,
    bool WasLie,
    Guid PickedUpBy,
    int PileSize);

public sealed record CheatPlayerView(Guid Id, string Name, int CardCount, bool HasLeft);

/// <summary>
/// A snapshot of the round as one player may see it. <see cref="MyHand"/> is the only place real cards
/// appear (apart from a revealed challenge), and it only ever holds the viewer's own.
/// </summary>
public sealed record CheatView(
    CheatPhase Phase,
    Guid CurrentPlayerId,
    Rank? CurrentRank,
    IReadOnlyList<CheatPlayerView> Players,
    IReadOnlyList<Card> MyHand,
    int PileCount,
    CheatPlay? LastPlay,
    CheatReveal? LastReveal,
    IReadOnlyList<Guid> WaitingOn,
    bool CanCallCheat,
    DateTimeOffset? CheatWindowEndsAt,
    Guid? WinnerId,
    int Decks,
    IReadOnlyList<string> Log)
{
    public CheatPlayerView? Player(Guid? id) => id is null ? null : Players.FirstOrDefault(p => p.Id == id);
    public CheatPlayerView Current => Players.First(p => p.Id == CurrentPlayerId);
}
