namespace NetGames.Games.Coup;

/// <summary>The actions a player can choose on their turn.</summary>
public enum CoupAction
{
    Income,
    ForeignAid,
    Coup,
    Tax,
    Assassinate,
    Steal,
    Exchange,
    Examine
}

/// <summary>The fixed rules of each action. Plain data, so the board and the engine agree.</summary>
public static class CoupRules
{
    public const int MinPlayers = 2;
    public const int MaxPlayers = 6;
    public const int StartingCoins = 2;
    public const int CoupCost = 7;
    public const int AssassinateCost = 3;
    public const int MustCoupAt = 10;

    public static IReadOnlyList<CoupAction> AllActions { get; } =
    [
        CoupAction.Income, CoupAction.ForeignAid, CoupAction.Coup,
        CoupAction.Tax, CoupAction.Assassinate, CoupAction.Steal, CoupAction.Exchange, CoupAction.Examine
    ];

    /// <summary>The character you must claim to take the action, or null for a general action.</summary>
    public static Character? RequiredCharacter(CoupAction action) => action switch
    {
        CoupAction.Tax => Character.Duke,
        CoupAction.Assassinate => Character.Assassin,
        CoupAction.Steal => Character.Captain,
        CoupAction.Exchange => Character.Ambassador,
        CoupAction.Examine => Character.Inquisitor,
        _ => null
    };

    /// <summary>The actions a table can use: a character action needs its character in the deck.</summary>
    public static IReadOnlyList<CoupAction> ActionsFor(IReadOnlyCollection<Character> inPlay) =>
        AllActions.Where(a => RequiredCharacter(a) is not { } c || inPlay.Contains(c)).ToList();

    public static int Cost(CoupAction action) => action switch
    {
        CoupAction.Coup => CoupCost,
        CoupAction.Assassinate => AssassinateCost,
        _ => 0
    };

    public static bool NeedsTarget(CoupAction action) =>
        action is CoupAction.Coup or CoupAction.Assassinate or CoupAction.Steal or CoupAction.Examine;

    /// <summary>Every character that could block the action. Empty if it can't be blocked.</summary>
    public static IReadOnlyList<Character> BlockedBy(CoupAction action) => action switch
    {
        CoupAction.ForeignAid => [Character.Duke],
        CoupAction.Assassinate => [Character.Contessa],
        CoupAction.Steal => [Character.Captain, Character.Ambassador, Character.Inquisitor],
        CoupAction.Examine => [Character.Contessa],
        _ => []
    };

    /// <summary>Only the target may block these. Anyone may block Foreign Aid.</summary>
    public static bool OnlyTargetBlocks(CoupAction action) =>
        action is CoupAction.Assassinate or CoupAction.Steal or CoupAction.Examine;

    public static string Name(CoupAction action) => action switch
    {
        CoupAction.ForeignAid => "Foreign Aid",
        _ => action.ToString()
    };

    public static string ShortText(CoupAction action) => action switch
    {
        CoupAction.Income => "Take 1 coin",
        CoupAction.ForeignAid => "Take 2 coins",
        CoupAction.Coup => "Pay 7: a player loses an influence",
        CoupAction.Tax => "Take 3 coins",
        CoupAction.Assassinate => "Pay 3: a player loses an influence",
        CoupAction.Steal => "Take 2 coins from a player",
        CoupAction.Exchange => "Swap cards with the Court",
        CoupAction.Examine => "See a player's card, maybe swap it",
        _ => ""
    };
}
