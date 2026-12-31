namespace NetGames.Games.CastleDuel;

/// <summary>The fixed numbers of the game, in one place.</summary>
public static class DuelRules
{
    public const int Players = 2;
    public const int HandSize = 8;
    public const int WinningCastle = 100;
    public const int StartCastle = 25;
    public const int StartFence = 10;
    public const int StartWorkers = 2;
    public const int StartStock = 10;

    /// <summary>How many cards you may throw away in one turn. Using the last one ends your turn.</summary>
    public const int DiscardsPerTurn = 2;
}

public enum DuelPhase
{
    Playing,
    Finished
}

/// <summary>One side of the duel: castle, fence, workers, resources and hand.</summary>
public sealed class DuelPlayer
{
    internal DuelPlayer(Guid id, string name)
    {
        Id = id;
        Name = name;
        Castle = DuelRules.StartCastle;
        Fence = DuelRules.StartFence;
        Builders = Soldiers = Magi = DuelRules.StartWorkers;
        Bricks = Weapons = Crystals = DuelRules.StartStock;
    }

    public Guid Id { get; }
    public string Name { get; }

    public int Castle { get; internal set; }
    public int Fence { get; internal set; }

    public int Builders { get; internal set; }
    public int Soldiers { get; internal set; }
    public int Magi { get; internal set; }

    public int Bricks { get; internal set; }
    public int Weapons { get; internal set; }
    public int Crystals { get; internal set; }

    internal List<CardDef> Hand { get; } = [];
    public bool HasLeft { get; internal set; }

    public int Stock(Resource resource) => resource switch
    {
        Resource.Bricks => Bricks,
        Resource.Weapons => Weapons,
        _ => Crystals
    };

    internal void Pay(Resource resource, int amount)
    {
        switch (resource)
        {
            case Resource.Bricks: Bricks -= amount; break;
            case Resource.Weapons: Weapons -= amount; break;
            default: Crystals -= amount; break;
        }
    }

    internal void Gain(Resource resource, int amount) => Pay(resource, -amount);

    /// <summary>The start of your turn: each type of worker makes one of its resource.</summary>
    internal void Produce()
    {
        Bricks += Builders;
        Weapons += Soldiers;
        Crystals += Magi;
    }

    public bool CanAfford(CardDef card) => Stock(card.Kind) >= card.Cost;
}

/// <summary>The last card played or discarded. Number goes up every time, so the screen can spot a new one.</summary>
public sealed record DuelMove(int Number, Guid PlayerId, int CardId, bool Discarded);

/// <summary>
/// The rules of the duel as plain C#. Each turn you gain resources, then play one card you can afford
/// or discard one. Build your castle to 100, or knock the enemy's down to 0.
/// </summary>
public sealed class DuelRound
{
    private const int MaxLogEntries = 200;

    private readonly List<DuelPlayer> players;
    private readonly List<string> log = [];
    private readonly Random random;
    private int turnIndex;
    private int moveCount;
    private int discardsThisTurn;

    public DuelRound(IEnumerable<(Guid Id, string Name)> seats, Random? random = null)
    {
        this.random = random ?? Random.Shared;
        players = seats.Select(s => new DuelPlayer(s.Id, s.Name)).ToList();
        if (players.Count != DuelRules.Players)
            throw new ArgumentException("Castle Duel is for exactly two players.", nameof(seats));
        if (players[0].Id == players[1].Id)
            throw new ArgumentException("The two players must be different.", nameof(seats));

        foreach (var player in players)
            for (var i = 0; i < DuelRules.HandSize; i++)
                player.Hand.Add(CardLibrary.Draw(this.random));

        turnIndex = this.random.Next(players.Count);
        Log($"{Current.Name} goes first.");
        Current.Produce();
        Phase = DuelPhase.Playing;
    }

    public DuelPhase Phase { get; private set; }
    public DuelPlayer Current => players[turnIndex];
    public IReadOnlyList<DuelPlayer> Players => players;
    public bool IsOver => Phase == DuelPhase.Finished;
    public Guid? WinnerId { get; private set; }
    public bool IsDraw { get; private set; }
    public DuelMove? LastMove { get; private set; }

    /// <summary>How many more cards the current player may discard this turn.</summary>
    public int DiscardsLeft => Phase == DuelPhase.Playing ? DuelRules.DiscardsPerTurn - discardsThisTurn : 0;

    /// <summary>After a discard you may stop there instead of playing or discarding again.</summary>
    public bool CanEndTurn => Phase == DuelPhase.Playing && discardsThisTurn > 0;

    // ------------------------------------------------------------------ moves

    /// <summary>Plays the card at <paramref name="handIndex"/>, if it's your turn and you can afford it.</summary>
    public bool Play(Guid playerId, int handIndex)
    {
        if (Phase != DuelPhase.Playing || playerId != Current.Id) return false;

        var me = Current;
        if (handIndex < 0 || handIndex >= me.Hand.Count) return false;

        var card = me.Hand[handIndex];
        if (!me.CanAfford(card)) return false;

        me.Pay(card.Kind, card.Cost);
        card.Effect(me, Opponent(me));
        ReplaceCard(me, handIndex);
        LastMove = new DuelMove(++moveCount, me.Id, card.Id, Discarded: false);
        Log($"{me.Name} plays {card.Name}: {card.Text}.");

        if (CheckForWinner()) return true;

        if (card.PlayAgain)
        {
            Log($"{me.Name} plays again.");
            return true; // same player, no new production
        }

        EndTurn();
        return true;
    }

    /// <summary>
    /// Throws away the card at <paramref name="handIndex"/>. You can still play a card afterwards;
    /// your last allowed discard ends your turn.
    /// </summary>
    public bool Discard(Guid playerId, int handIndex)
    {
        if (Phase != DuelPhase.Playing || playerId != Current.Id || DiscardsLeft <= 0) return false;

        var me = Current;
        if (handIndex < 0 || handIndex >= me.Hand.Count) return false;

        var card = me.Hand[handIndex];
        ReplaceCard(me, handIndex);
        LastMove = new DuelMove(++moveCount, me.Id, card.Id, Discarded: true);
        Log($"{me.Name} discards {card.Name}.");
        discardsThisTurn++;
        if (DiscardsLeft == 0) EndTurn();
        return true;
    }

    /// <summary>Ends your turn after a discard, without playing a card.</summary>
    public bool EndTurnEarly(Guid playerId)
    {
        if (!CanEndTurn || playerId != Current.Id) return false;

        Log($"{Current.Name} ends their turn.");
        EndTurn();
        return true;
    }

    /// <summary>A player leaves: the other one wins.</summary>
    public bool Forfeit(Guid playerId)
    {
        var leaver = players.FirstOrDefault(p => p.Id == playerId);
        if (leaver is null || leaver.HasLeft) return false;

        leaver.HasLeft = true;
        if (IsOver) return true;

        Log($"{leaver.Name} leaves the duel.");
        Finish(Opponent(leaver));
        return true;
    }

    // ------------------------------------------------------------------ view

    public DuelView ViewFor(Guid viewerId)
    {
        var me = players.FirstOrDefault(p => p.Id == viewerId);
        return new DuelView(
            Phase,
            Current.Id,
            players.Select(p => new DuelPlayerView(
                p.Id, p.Name, p.Castle, p.Fence,
                p.Builders, p.Soldiers, p.Magi,
                p.Bricks, p.Weapons, p.Crystals,
                p.Hand.Count, p.HasLeft)).ToList(),
            me?.Hand.Select(c => new HandCard(c, me.CanAfford(c))).ToList() ?? [],
            LastMove,
            WinnerId,
            IsDraw,
            DiscardsLeft,
            CanEndTurn,
            log.ToList());
    }

    // ------------------------------------------------------------------ helpers

    private DuelPlayer Opponent(DuelPlayer player) => players[0] == player ? players[1] : players[0];

    /// <summary>The used card's slot gets a fresh card, so the hand always holds eight.</summary>
    private void ReplaceCard(DuelPlayer player, int handIndex) => player.Hand[handIndex] = CardLibrary.Draw(random);

    private void EndTurn()
    {
        discardsThisTurn = 0;
        turnIndex = (turnIndex + 1) % players.Count;
        Current.Produce();
    }

    /// <summary>A castle at 100 wins; a castle at 0 loses. If both happen at once (an Earthquake, say), it's a draw.</summary>
    private bool CheckForWinner()
    {
        bool Wins(DuelPlayer p) => p.Castle >= DuelRules.WinningCastle || Opponent(p).Castle <= 0;

        var a = Wins(players[0]);
        var b = Wins(players[1]);
        if (!a && !b) return false;

        if (a && b)
        {
            Phase = DuelPhase.Finished;
            IsDraw = true;
            Log("Both castles fall at once. It's a draw!");
        }
        else
        {
            Finish(a ? players[0] : players[1]);
        }

        return true;
    }

    private void Finish(DuelPlayer winner)
    {
        Phase = DuelPhase.Finished;
        WinnerId = winner.Id;
        Log($"{winner.Name} wins!");
    }

    private void Log(string message)
    {
        log.Add(message);
        if (log.Count > MaxLogEntries) log.RemoveAt(0);
    }
}
