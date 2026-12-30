namespace NetGames.Games.Cheat;

public enum Suit
{
    Clubs,
    Diamonds,
    Hearts,
    Spades
}

public enum Rank
{
    Ace = 1,
    Two,
    Three,
    Four,
    Five,
    Six,
    Seven,
    Eight,
    Nine,
    Ten,
    Jack,
    Queen,
    King
}

/// <summary>
/// One playing card. Id is unique across every deck in the game (two decks have two Ace of Spades),
/// so a player can select exact cards and the screen can animate each one.
/// </summary>
public readonly record struct Card(int Id, Rank Rank, Suit Suit)
{
    public bool IsRed => Suit is Suit.Hearts or Suit.Diamonds;
}

/// <summary>The fixed rules of Cheat, in one place so the engine and the screens agree.</summary>
public static class CheatRules
{
    public const int MinPlayers = 2;
    public const int MaxPlayers = 15;

    /// <summary>One deck per five players, rounded up: 2–5 players use 1 deck, 6–10 use 2, 11–15 use 3.</summary>
    public const int PlayersPerDeck = 5;

    public const int MinCardsPerPlay = 1;
    public const int MaxCardsPerPlay = 4;

    /// <summary>After a play, the next player must wait this long, so everyone has a fair chance to call Cheat.</summary>
    public static readonly TimeSpan CheatWindow = TimeSpan.FromSeconds(3);

    public static int DecksFor(int players) => Math.Max(1, (players + PlayersPerDeck - 1) / PlayersPerDeck);

    public static IReadOnlyList<Rank> AllRanks { get; } = Enum.GetValues<Rank>();

    /// <summary>The rank above, wrapping King → Ace.</summary>
    public static Rank Above(Rank rank) => rank == Rank.King ? Rank.Ace : rank + 1;

    /// <summary>The rank below, wrapping Ace → King.</summary>
    public static Rank Below(Rank rank) => rank == Rank.Ace ? Rank.King : rank - 1;

    /// <summary>What a player may claim: anything to start a round, otherwise one below, the same, or one above.</summary>
    public static IReadOnlyList<Rank> AllowedClaims(Rank? current) =>
        current is { } c ? [Below(c), c, Above(c)] : AllRanks;

    public static string Short(Rank rank) => rank switch
    {
        Rank.Ace => "A",
        Rank.Jack => "J",
        Rank.Queen => "Q",
        Rank.King => "K",
        _ => ((int)rank).ToString()
    };

    /// <summary>"Seven", or "Sevens" when there are several.</summary>
    public static string Name(Rank rank, int count = 1)
    {
        var name = rank.ToString();
        if (count == 1) return name;
        return rank == Rank.Six ? "Sixes" : name + "s";
    }

    /// <summary>"1 card" or "3 cards".</summary>
    public static string Cards(int count) => count == 1 ? "1 card" : $"{count} cards";

    /// <summary>How a claim reads in a sentence: "a Seven", "an Ace", or "Sevens" for several cards.</summary>
    public static string Claim(Rank rank, int count) =>
        count == 1 ? (rank is Rank.Ace or Rank.Eight ? "an " : "a ") + Name(rank) : Name(rank, count);

    public static string Symbol(Suit suit) => suit switch
    {
        Suit.Clubs => "♣",
        Suit.Diamonds => "♦",
        Suit.Hearts => "♥",
        _ => "♠"
    };
}