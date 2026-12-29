namespace NetGames.Games.Coup;

/// <summary>Where the round is up to, which decides who must do what next.</summary>
public enum CoupPhase
{
    /// <summary>The current player picks an action.</summary>
    ChooseAction,

    /// <summary>The current player claimed a character. Everyone else may challenge or allow it.</summary>
    ChallengeAction,

    /// <summary>The action can be blocked. The players allowed to block may do so or let it through.</summary>
    Block,

    /// <summary>Someone claimed a character to block. Everyone except the blocker may challenge or allow it.</summary>
    ChallengeBlock,

    /// <summary>A player lost an influence and must choose which card to turn face up.</summary>
    LoseInfluence,

    /// <summary>The current player (Ambassador) chooses which cards to keep.</summary>
    Exchange,

    /// <summary>The Inquisitor's target chooses which of their cards to show.</summary>
    ShowCard,

    /// <summary>The Inquisitor has seen the card and decides whether the target must swap it.</summary>
    ExamineDecision,

    /// <summary>One player is left. The round is over.</summary>
    Finished
}

/// <summary>
/// The rules of Coup, as plain C# with no Blazor or database code.
/// Every move is a method that returns false (and changes nothing) if it isn't allowed right now,
/// so the board can't break the rules even if a button is clicked at the wrong moment.
/// </summary>
public sealed class CoupRound
{
    /// <summary>What happens once a player has turned a card face up.</summary>
    private enum AfterLoss
    {
        EndTurn,
        ActionStands,
        ResolveAction
    }

    private const int CopiesOfEachCharacter = 3;
    private const int MaxLogEntries = 200;

    private readonly List<CoupPlayer> players;
    private readonly List<Character> court = [];
    private readonly List<string> log = [];
    private readonly HashSet<Guid> passed = [];
    private readonly Random random;
    private readonly IReadOnlyList<Character> inPlay;

    private int turnIndex;

    // The turn in progress
    private CoupAction? action;
    private Guid? targetId;
    private Guid? blockerId;
    private Character? blockClaim;
    private Guid? loserId;
    private AfterLoss afterLoss;
    private List<Character>? exchangeChoices;
    private List<Character>? exchangeDrawn;
    private int? shownIndex;

    public CoupRound(IEnumerable<(Guid Id, string Name)> seats, CourtSet courtSet = CourtSet.Classic, Random? random = null)
    {
        this.random = random ?? Random.Shared;
        inPlay = CharacterInfo.InPlay(courtSet);
        players = seats.Select(s => new CoupPlayer(s.Id, s.Name)).ToList();

        if (players.Count is < CoupRules.MinPlayers or > CoupRules.MaxPlayers)
            throw new ArgumentException($"Coup needs {CoupRules.MinPlayers} to {CoupRules.MaxPlayers} players.", nameof(seats));
        if (players.Select(p => p.Id).Distinct().Count() != players.Count)
            throw new ArgumentException("Each player can only sit at the table once.", nameof(seats));

        foreach (var character in inPlay)
            for (var i = 0; i < CopiesOfEachCharacter; i++)
                court.Add(character);
        Shuffle();

        foreach (var player in players)
        {
            player.Coins = CoupRules.StartingCoins;
            player.Hidden.Add(Draw());
            player.Hidden.Add(Draw());
        }

        turnIndex = this.random.Next(players.Count);
        if (players.Count == 2)
        {
            Current.Coins = 1;
            Log($"{Current.Name} goes first, and starts with 1 coin because there are only two players.");
        }
        else
        {
            Log($"{Current.Name} goes first.");
        }

        Phase = CoupPhase.ChooseAction;
    }

    public CoupPhase Phase { get; private set; }
    public CoupPlayer Current => players[turnIndex];
    public IReadOnlyList<CoupPlayer> Players => players;
    public bool IsOver => Phase == CoupPhase.Finished;
    public Guid? WinnerId { get; private set; }

    /// <summary>The characters in this table's deck.</summary>
    public IReadOnlyList<Character> InPlay => inPlay;

    /// <summary>The characters that can block the current action at this table.</summary>
    public IReadOnlyList<Character> AvailableBlocks =>
        action is { } a ? CoupRules.BlockedBy(a).Where(c => inPlay.Contains(c)).ToList() : [];

    /// <summary>The players the round is waiting for.</summary>
    public IReadOnlyList<Guid> WaitingOn => Phase switch
    {
        CoupPhase.ChooseAction or CoupPhase.Exchange or CoupPhase.ExamineDecision => [Current.Id],
        CoupPhase.ShowCard => targetId is { } t ? [t] : [],
        CoupPhase.LoseInfluence => loserId is { } id ? [id] : [],
        CoupPhase.Finished => [],
        _ => Responders().Where(id => !passed.Contains(id)).ToList()
    };

    // ------------------------------------------------------------------ moves

    /// <summary>The current player chooses an action (and a target, for Coup, Assassinate, Steal and Examine).</summary>
    public bool TakeAction(Guid playerId, CoupAction chosen, Guid? target = null)
    {
        if (Phase != CoupPhase.ChooseAction || playerId != Current.Id) return false;
        if (!CoupRules.ActionsFor(inPlay).Contains(chosen)) return false; // its character isn't in this deck

        var actor = Current;
        if (actor.Coins >= CoupRules.MustCoupAt && chosen != CoupAction.Coup) return false;
        if (actor.Coins < CoupRules.Cost(chosen)) return false;

        CoupPlayer? victim = null;
        if (CoupRules.NeedsTarget(chosen))
        {
            victim = Find(target);
            if (victim is null || victim.IsOut || victim.Id == actor.Id) return false;
            if (chosen == CoupAction.Steal && victim.Coins == 0) return false;
        }

        ResetTurn();
        action = chosen;
        targetId = victim?.Id;
        actor.Coins -= CoupRules.Cost(chosen);
        Log(DescribeAction(actor, chosen, victim));

        switch (chosen)
        {
            case CoupAction.Income:
                actor.Coins += 1;
                EndTurn();
                break;
            case CoupAction.Coup:
                StartLoss(victim!, AfterLoss.EndTurn);
                break;
            case CoupAction.ForeignAid:
                Phase = CoupPhase.Block; // nothing to challenge, but the Duke can block it
                break;
            default:
                Phase = CoupPhase.ChallengeAction; // a character action: anyone may challenge
                break;
        }

        return true;
    }

    /// <summary>A player lets the claim or action through (no challenge, no block).</summary>
    public bool Pass(Guid playerId)
    {
        if (Phase is not (CoupPhase.ChallengeAction or CoupPhase.Block or CoupPhase.ChallengeBlock)) return false;
        if (!Responders().Contains(playerId) || !passed.Add(playerId)) return false;

        AdvanceIfEveryonePassed();
        return true;
    }

    /// <summary>A player says the actor (or the blocker) doesn't really have the character they claimed.</summary>
    public bool Challenge(Guid challengerId)
    {
        if (Phase is not (CoupPhase.ChallengeAction or CoupPhase.ChallengeBlock)) return false;
        if (!Responders().Contains(challengerId) || passed.Contains(challengerId)) return false;

        var challenger = Find(challengerId)!;
        var onBlock = Phase == CoupPhase.ChallengeBlock;
        var claimant = onBlock ? Find(blockerId)! : Current;
        var claim = onBlock ? blockClaim!.Value : CoupRules.RequiredCharacter(action!.Value)!.Value;

        Log($"{challenger.Name} challenges {claimant.Name}'s claim to the {claim}.");
        passed.Clear();

        if (claimant.Hidden.Contains(claim))
        {
            // The claim was true: the card goes back into the Court and is replaced, so it stays secret.
            claimant.Hidden.Remove(claim);
            court.Add(claim);
            Shuffle();
            claimant.Hidden.Add(Draw());
            Log($"{claimant.Name} shows the {claim}, shuffles it back into the Court and draws a new card. "
                + $"{challenger.Name} loses the challenge.");

            StartLoss(challenger, onBlock ? AfterLoss.EndTurn : AfterLoss.ActionStands);
        }
        else
        {
            Log($"{claimant.Name} doesn't have the {claim} and loses the challenge.");

            if (onBlock)
            {
                StartLoss(claimant, AfterLoss.ResolveAction); // the block fails, so the action happens
            }
            else
            {
                var refund = CoupRules.Cost(action!.Value);
                if (refund > 0)
                {
                    claimant.Coins += refund;
                    Log($"The action fails and {claimant.Name} gets their {refund} coins back.");
                }
                StartLoss(claimant, AfterLoss.EndTurn);
            }
        }

        return true;
    }

    /// <summary>A player claims a character to block the action.</summary>
    public bool Block(Guid playerId, Character claim)
    {
        if (Phase != CoupPhase.Block) return false;
        if (!Responders().Contains(playerId) || passed.Contains(playerId)) return false;
        if (!AvailableBlocks.Contains(claim)) return false;

        var blocker = Find(playerId)!;
        blockerId = blocker.Id;
        blockClaim = claim;
        passed.Clear();
        Log($"{blocker.Name} claims the {claim} to block {CoupRules.Name(action!.Value)}.");
        Phase = CoupPhase.ChallengeBlock;
        return true;
    }

    /// <summary>The player who lost an influence chooses which face-down card to reveal.</summary>
    public bool LoseInfluence(Guid playerId, int cardIndex)
    {
        if (Phase != CoupPhase.LoseInfluence || playerId != loserId) return false;

        var player = Find(playerId)!;
        if (cardIndex < 0 || cardIndex >= player.Hidden.Count) return false;

        loserId = null;
        Reveal(player, cardIndex);
        Continue(afterLoss);
        return true;
    }

    /// <summary>
    /// The Ambassador keeps the cards at <paramref name="keep"/> (indexes into the exchange choices)
    /// and returns the rest to the Court. They must keep as many cards as they had face down.
    /// </summary>
    public bool ChooseExchange(Guid playerId, IReadOnlyCollection<int> keep)
    {
        if (Phase != CoupPhase.Exchange || playerId != Current.Id || exchangeChoices is not { } choices) return false;

        var actor = Current;
        var indexes = keep.Distinct().ToList();
        if (indexes.Count != actor.Hidden.Count) return false;
        if (indexes.Any(i => i < 0 || i >= choices.Count)) return false;

        var kept = indexes.Select(i => choices[i]).ToList();
        var returned = choices.Where((_, i) => !indexes.Contains(i)).ToList();

        actor.Hidden.Clear();
        actor.Hidden.AddRange(kept);
        court.AddRange(returned);
        Shuffle();
        Log($"{actor.Name} exchanges cards with the Court.");
        EndTurn();
        return true;
    }

    /// <summary>The Inquisitor's target picks which of their face-down cards to show (to the Inquisitor only).</summary>
    public bool ShowCard(Guid playerId, int cardIndex)
    {
        if (Phase != CoupPhase.ShowCard || playerId != targetId) return false;

        var target = Find(playerId)!;
        if (cardIndex < 0 || cardIndex >= target.Hidden.Count) return false;

        shownIndex = cardIndex;
        Log($"{target.Name} shows one card to {Current.Name}.");
        Phase = CoupPhase.ExamineDecision;
        return true;
    }

    /// <summary>
    /// The Inquisitor decides about the card they were shown: let the target keep it, or make them
    /// shuffle it into the Court and draw a new one. The log never says which card it was.
    /// </summary>
    public bool DecideExamine(Guid playerId, bool forceSwap)
    {
        if (Phase != CoupPhase.ExamineDecision || playerId != Current.Id) return false;

        var target = Find(targetId);
        if (target is null || shownIndex is not { } index || index >= target.Hidden.Count) return false;

        if (forceSwap)
        {
            var card = target.Hidden[index];
            target.Hidden.RemoveAt(index);
            court.Add(card);
            Shuffle();
            target.Hidden.Insert(index, Draw());
            Log($"{Current.Name} makes {target.Name} swap that card for a new one from the Court.");
        }
        else
        {
            Log($"{Current.Name} lets {target.Name} keep the card.");
        }

        EndTurn();
        return true;
    }

    /// <summary>A player leaves mid-game: they lose all their influence, and the turn carries on without them.</summary>
    public bool Forfeit(Guid playerId)
    {
        var player = Find(playerId);
        if (player is null || player.HasLeft) return false;

        player.HasLeft = true;
        if (IsOver || player.IsOut) return true;

        Log($"{player.Name} leaves the game and gives up their influence.");
        player.Revealed.AddRange(player.Hidden);
        player.Hidden.Clear();
        player.Coins = 0;

        CheckForWinner();
        if (IsOver) return true;

        if (player.Id == Current.Id)
        {
            ReturnExchangeCards(); // in case they left halfway through an exchange
            EndTurn();             // their turn ends at once
            return true;
        }

        switch (Phase)
        {
            case CoupPhase.LoseInfluence when loserId == player.Id:
                loserId = null;
                Continue(afterLoss);
                break;
            case CoupPhase.ChallengeBlock when blockerId == player.Id:
                ResolveAction(); // nobody is left to defend the block
                break;
            case CoupPhase.ShowCard or CoupPhase.ExamineDecision when targetId == player.Id:
                EndTurn(); // nothing left to examine
                break;
            case CoupPhase.ChallengeAction or CoupPhase.Block or CoupPhase.ChallengeBlock:
                AdvanceIfEveryonePassed(); // they may have been the last player we were waiting for
                break;
        }

        return true;
    }

    // ------------------------------------------------------------------ view

    public CoupView ViewFor(Guid viewerId)
    {
        var viewer = Find(viewerId);
        var showExchange = Phase == CoupPhase.Exchange && viewerId == Current.Id && exchangeChoices is not null;

        // During an examine, only the Inquisitor sees the shown card; the target sees which one they showed.
        Character? examined = null;
        int? myShownIndex = null;
        if (Phase == CoupPhase.ExamineDecision && shownIndex is { } index && Find(targetId) is { } target && index < target.Hidden.Count)
        {
            if (viewerId == Current.Id) examined = target.Hidden[index];
            if (viewerId == target.Id) myShownIndex = index;
        }

        return new CoupView(
            Phase,
            Current.Id,
            action,
            targetId,
            blockerId,
            blockClaim,
            loserId,
            WaitingOn,
            players.Select(p => new CoupPlayerView(
                p.Id, p.Name, p.Coins, p.Hidden.Count, p.Revealed.ToList(), p.IsOut, p.HasLeft)).ToList(),
            viewer?.Hidden.ToList() ?? [],
            showExchange ? exchangeChoices!.ToList() : null,
            court.Count,
            WinnerId,
            log.ToList(),
            inPlay,
            AvailableBlocks,
            examined,
            myShownIndex);
    }

    // ------------------------------------------------------------------ flow

    /// <summary>The players who may respond in the current challenge or block window.</summary>
    private IEnumerable<Guid> Responders()
    {
        var alive = players.Where(p => !p.IsOut);
        return Phase switch
        {
            CoupPhase.ChallengeAction => alive.Where(p => p.Id != Current.Id).Select(p => p.Id),
            CoupPhase.Block when action == CoupAction.ForeignAid => alive.Where(p => p.Id != Current.Id).Select(p => p.Id),
            CoupPhase.Block => alive.Where(p => p.Id == targetId).Select(p => p.Id),
            CoupPhase.ChallengeBlock => alive.Where(p => p.Id != blockerId).Select(p => p.Id),
            _ => []
        };
    }

    private void AdvanceIfEveryonePassed()
    {
        if (Responders().Any(id => !passed.Contains(id))) return;

        switch (Phase)
        {
            case CoupPhase.ChallengeAction:
                ActionStands();
                break;
            case CoupPhase.Block:
                ResolveAction();
                break;
            case CoupPhase.ChallengeBlock:
                Log($"No one challenges. {Find(blockerId)?.Name} blocks the {CoupRules.Name(action!.Value)}.");
                EndTurn();
                break;
        }
    }

    /// <summary>The action survived its challenge window. Give the target a chance to block, or resolve it.</summary>
    private void ActionStands()
    {
        if (IsOver) return;
        passed.Clear();

        var target = Find(targetId);
        if (AvailableBlocks.Count > 0 && CoupRules.OnlyTargetBlocks(action!.Value) && target is { IsOut: false })
        {
            Phase = CoupPhase.Block;
            return;
        }

        ResolveAction();
    }

    /// <summary>Nothing stopped the action, so it happens.</summary>
    private void ResolveAction()
    {
        if (IsOver) return;
        passed.Clear();

        var actor = Current;
        var target = Find(targetId);

        switch (action)
        {
            case CoupAction.ForeignAid:
                actor.Coins += 2;
                Log($"{actor.Name} takes 2 coins of Foreign Aid.");
                break;
            case CoupAction.Tax:
                actor.Coins += 3;
                Log($"{actor.Name} collects 3 coins of Tax.");
                break;
            case CoupAction.Steal when target is not null:
                var amount = Math.Min(2, target.Coins);
                target.Coins -= amount;
                actor.Coins += amount;
                Log($"{actor.Name} steals {amount} {(amount == 1 ? "coin" : "coins")} from {target.Name}.");
                break;
            case CoupAction.Assassinate when target is { IsOut: false }:
                Log($"The assassination of {target.Name} succeeds.");
                StartLoss(target, AfterLoss.EndTurn);
                return;
            case CoupAction.Exchange:
                exchangeDrawn = [Draw(), Draw()];
                exchangeChoices = [.. actor.Hidden, .. exchangeDrawn];
                Phase = CoupPhase.Exchange;
                return;
            case CoupAction.Examine when target is { IsOut: false }:
                if (target.Hidden.Count == 1)
                {
                    shownIndex = 0; // only one card, so no choice to make
                    Phase = CoupPhase.ExamineDecision;
                }
                else
                {
                    Phase = CoupPhase.ShowCard;
                }
                return;
        }

        EndTurn();
    }

    private void StartLoss(CoupPlayer player, AfterLoss then)
    {
        if (player.IsOut)
        {
            Continue(then);
            return;
        }

        if (player.Hidden.Count == 1)
        {
            Reveal(player, 0); // no choice to make
            Continue(then);
            return;
        }

        loserId = player.Id;
        afterLoss = then;
        Phase = CoupPhase.LoseInfluence;
    }

    private void Reveal(CoupPlayer player, int cardIndex)
    {
        var card = player.Hidden[cardIndex];
        player.Hidden.RemoveAt(cardIndex);
        player.Revealed.Add(card);
        Log($"{player.Name} loses an influence and reveals the {card}.");

        if (player.IsOut)
        {
            player.Coins = 0; // their coins go back to the Treasury
            Log($"{player.Name} is out of the game.");
            CheckForWinner();
        }
    }

    private void Continue(AfterLoss then)
    {
        if (IsOver) return;

        switch (then)
        {
            case AfterLoss.EndTurn:
                EndTurn();
                break;
            case AfterLoss.ActionStands:
                ActionStands();
                break;
            case AfterLoss.ResolveAction:
                ResolveAction();
                break;
        }
    }

    private void EndTurn()
    {
        if (IsOver) return;
        ResetTurn();

        do
        {
            turnIndex = (turnIndex + 1) % players.Count;
        }
        while (players[turnIndex].IsOut);

        Phase = CoupPhase.ChooseAction;
        if (Current.Coins >= CoupRules.MustCoupAt)
            Log($"{Current.Name} has {Current.Coins} coins and must launch a Coup.");
    }

    private void CheckForWinner()
    {
        var alive = players.Where(p => !p.IsOut).ToList();
        if (alive.Count > 1) return;

        if (Phase == CoupPhase.Exchange) ReturnExchangeCards();
        ResetTurn();
        Phase = CoupPhase.Finished;
        WinnerId = alive.FirstOrDefault()?.Id;
        if (alive.Count == 1) Log($"{alive[0].Name} wins!");
    }

    /// <summary>Puts the two cards an Ambassador drew back into the Court, if an exchange is cut short.</summary>
    private void ReturnExchangeCards()
    {
        if (exchangeDrawn is not null)
        {
            court.AddRange(exchangeDrawn);
            Shuffle();
        }

        exchangeDrawn = null;
        exchangeChoices = null;
    }

    private void ResetTurn()
    {
        action = null;
        targetId = null;
        blockerId = null;
        blockClaim = null;
        loserId = null;
        exchangeChoices = null;
        exchangeDrawn = null;
        shownIndex = null;
        passed.Clear();
    }

    // ------------------------------------------------------------------ helpers

    private CoupPlayer? Find(Guid? id) => id is null ? null : players.FirstOrDefault(p => p.Id == id);

    private Character Draw()
    {
        var card = court[^1];
        court.RemoveAt(court.Count - 1);
        return card;
    }

    private void Shuffle()
    {
        for (var i = court.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (court[i], court[j]) = (court[j], court[i]);
        }
    }

    private void Log(string message)
    {
        log.Add(message);
        if (log.Count > MaxLogEntries) log.RemoveAt(0);
    }

    private static string DescribeAction(CoupPlayer actor, CoupAction chosen, CoupPlayer? target) => chosen switch
    {
        CoupAction.Income => $"{actor.Name} takes Income (1 coin).",
        CoupAction.ForeignAid => $"{actor.Name} asks for Foreign Aid (2 coins).",
        CoupAction.Coup => $"{actor.Name} pays 7 coins to launch a Coup against {target!.Name}.",
        CoupAction.Tax => $"{actor.Name} claims the Duke to collect Tax (3 coins).",
        CoupAction.Assassinate => $"{actor.Name} claims the Assassin and pays 3 coins to assassinate {target!.Name}.",
        CoupAction.Steal => $"{actor.Name} claims the Captain to steal from {target!.Name}.",
        CoupAction.Exchange => $"{actor.Name} claims the Ambassador to exchange cards with the Court.",
        CoupAction.Examine => $"{actor.Name} claims the Inquisitor to examine one of {target!.Name}'s cards.",
        _ => $"{actor.Name} acts."
    };
}
