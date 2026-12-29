namespace NetGames.Games.Coup;

/// <summary>
/// The characters in the Court deck. A table uses three cards of each character in play:
/// the Inquisitor (from Coup: Reformation) can replace the Ambassador, or join alongside it.
/// </summary>
public enum Character
{
    Duke,
    Assassin,
    Captain,
    Ambassador,
    Contessa,
    Inquisitor
}

/// <summary>Which court characters a table plays with. The host picks this before starting.</summary>
public enum CourtSet
{
    /// <summary>The original five: Duke, Assassin, Captain, Ambassador, Contessa (15 cards).</summary>
    Classic,

    /// <summary>The Inquisitor replaces the Ambassador (15 cards).</summary>
    Inquisitor,

    /// <summary>All six characters (18 cards).</summary>
    Both
}

/// <summary>Display text for each character, used by the cards and the How to play page.</summary>
public static class CharacterInfo
{
    public static IReadOnlyList<Character> All { get; } =
    [
        Character.Duke, Character.Assassin, Character.Captain,
        Character.Ambassador, Character.Inquisitor, Character.Contessa
    ];

    public static IReadOnlyList<Character> InPlay(CourtSet set) => set switch
    {
        CourtSet.Inquisitor => [Character.Duke, Character.Assassin, Character.Captain, Character.Inquisitor, Character.Contessa],
        CourtSet.Both => All,
        _ => [Character.Duke, Character.Assassin, Character.Captain, Character.Ambassador, Character.Contessa]
    };

    public static string SetName(CourtSet set) => set switch
    {
        CourtSet.Inquisitor => "Inquisitor instead of Ambassador",
        CourtSet.Both => "Ambassador and Inquisitor",
        _ => "Classic"
    };

    public static string Name(Character character) => character.ToString();

    /// <summary>What the character lets you do on your turn.</summary>
    public static string ActionText(Character character) => character switch
    {
        Character.Duke => "Tax: take 3 coins",
        Character.Assassin => "Assassinate: pay 3 coins, a player loses an influence",
        Character.Captain => "Steal: take 2 coins from a player",
        Character.Ambassador => "Exchange: draw 2 cards, keep any, return 2",
        Character.Inquisitor => "Examine: see one of a player's cards, and may make them swap it",
        Character.Contessa => "No action",
        _ => ""
    };

    /// <summary>What the character can block on someone else's turn.</summary>
    public static string BlockText(Character character) => character switch
    {
        Character.Duke => "Blocks Foreign Aid",
        Character.Assassin => "Blocks nothing",
        Character.Captain => "Blocks stealing",
        Character.Ambassador => "Blocks stealing",
        Character.Inquisitor => "Blocks stealing",
        Character.Contessa => "Blocks assassination and examining",
        _ => ""
    };

    /// <summary>CSS class used to colour the card and any mention of the character.</summary>
    public static string CssClass(Character character) => character.ToString().ToLowerInvariant();
}
