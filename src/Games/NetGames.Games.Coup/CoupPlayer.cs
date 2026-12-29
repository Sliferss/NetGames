namespace NetGames.Games.Coup;

/// <summary>One player's coins and cards inside a <see cref="CoupRound"/>.</summary>
public sealed class CoupPlayer
{
    internal CoupPlayer(Guid id, string name)
    {
        Id = id;
        Name = name;
    }

    public Guid Id { get; }
    public string Name { get; }
    public int Coins { get; internal set; }

    /// <summary>Face-down cards: the player's remaining influence. Only they may see these.</summary>
    internal List<Character> Hidden { get; } = [];

    /// <summary>Face-up cards: influence the player has lost. Everyone can see these.</summary>
    internal List<Character> Revealed { get; } = [];

    public bool IsOut => Hidden.Count == 0;
    public bool HasLeft { get; internal set; }
}
