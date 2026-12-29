namespace NetGames.Games.Coup;

/// <summary>
/// A snapshot of the round as one player is allowed to see it. Only <see cref="MyCards"/>,
/// <see cref="ExchangeChoices"/> and <see cref="ExaminedCard"/> show face-down cards: the viewer's own,
/// or (for the Inquisitor, while deciding) the one card they were shown.
/// The board renders from this, so it never reads the live round while another player changes it.
/// </summary>
public sealed record CoupView(
    CoupPhase Phase,
    Guid CurrentPlayerId,
    CoupAction? Action,
    Guid? TargetId,
    Guid? BlockerId,
    Character? BlockClaim,
    Guid? LoserId,
    IReadOnlyList<Guid> WaitingOn,
    IReadOnlyList<CoupPlayerView> Players,
    IReadOnlyList<Character> MyCards,
    IReadOnlyList<Character>? ExchangeChoices,
    int CourtCount,
    Guid? WinnerId,
    IReadOnlyList<string> Log,
    IReadOnlyList<Character> InPlay,
    IReadOnlyList<Character> AvailableBlocks,
    Character? ExaminedCard,
    int? MyShownCardIndex)
{
    public CoupPlayerView? Player(Guid? id) => id is null ? null : Players.FirstOrDefault(p => p.Id == id);
    public CoupPlayerView Current => Players.First(p => p.Id == CurrentPlayerId);
    public bool IsWaitingOn(Guid id) => WaitingOn.Contains(id);
}

/// <summary>What everyone can see about a player: coins, how many cards are face down, and the face-up ones.</summary>
public sealed record CoupPlayerView(
    Guid Id,
    string Name,
    int Coins,
    int HiddenCount,
    IReadOnlyList<Character> Revealed,
    bool IsOut,
    bool HasLeft);
