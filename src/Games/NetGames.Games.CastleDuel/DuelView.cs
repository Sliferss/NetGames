namespace NetGames.Games.CastleDuel;

/// <summary>What everyone can see about a player: everything except the cards in their hand.</summary>
public sealed record DuelPlayerView(
    Guid Id,
    string Name,
    int Castle,
    int Fence,
    int Builders,
    int Soldiers,
    int Magi,
    int Bricks,
    int Weapons,
    int Crystals,
    int HandCount,
    bool HasLeft);

/// <summary>A card in your hand, and whether you have enough of its resource to play it.</summary>
public sealed record HandCard(CardDef Card, bool Affordable);

/// <summary>A snapshot of the duel as one player may see it. Only <see cref="MyHand"/> shows real cards.</summary>
public sealed record DuelView(
    DuelPhase Phase,
    Guid CurrentPlayerId,
    IReadOnlyList<DuelPlayerView> Players,
    IReadOnlyList<HandCard> MyHand,
    DuelMove? LastMove,
    Guid? WinnerId,
    bool IsDraw,
    int DiscardsLeft,
    bool CanEndTurn,
    IReadOnlyList<string> Log)
{
    public DuelPlayerView? Player(Guid id) => Players.FirstOrDefault(p => p.Id == id);
    public DuelPlayerView? Opponent(Guid id) => Players.FirstOrDefault(p => p.Id != id);
}
