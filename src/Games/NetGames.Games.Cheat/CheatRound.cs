namespace NetGames.Games.Cheat;

public enum CheatPhase
{
    /// <summary>The current player must play 1–4 cards. Until they do, anyone may call Cheat on the last play.</summary>
    Playing,

    /// <summary>A player played their last cards. Everyone else must allow it or call Cheat before they win.</summary>
    FinalCall,

    /// <summary>Someone ran out of cards and survived (or everyone else left).</summary>
    Finished
}

/// <summary>One player's hand inside a <see cref="CheatRound"/>.</summary>
public sealed class CheatPlayer
{
    internal CheatPlayer(Guid id, string name)
    {
        Id = id;
        Name = name;
    }

    public Guid Id { get; }
    public string Name { get; }
    internal List<Card> Hand { get; } = [];
    public int CardCount => Hand.Count;
    public bool HasLeft { get; internal set; }
}

/// <summary>
/// The rules of Cheat, as plain C# with no Blazor or database code.
/// Every move returns false (and changes nothing) if it isn't allowed right now.
/// </summary>
public sealed class CheatRound
{
    private const int MaxLogEntries = 200;

    /// <summary>The play that can still be challenged: who played, the real cards, and the claim.</summary>
    private sealed record PendingPlay(Guid PlayerId, List<Card> Cards, Rank Claimed, DateTimeOffset At);

    private readonly List<CheatPlayer> players;
    private readonly List<Card> pile = [];
    private readonly List<string> log = [];
    private readonly HashSet<Guid> allowed = [];
    private readonly Random random;

    private int turnIndex;
    private Rank? currentRank;
    private PendingPlay? lastPlay;
    private CheatReveal? lastReveal;
    private int revealCount;
    private int discarded;

    public CheatRound(IEnumerable<(Guid Id, string Name)> seats, Random? random = null)
    {
        this.random = random ?? Random.Shared;
        players = seats.Select(s => new CheatPlayer(s.Id, s.Name)).ToList();

        if (players.Count is < CheatRules.MinPlayers or > CheatRules.MaxPlayers)
            throw new ArgumentException($"Cheat needs {CheatRules.MinPlayers} to {CheatRules.MaxPlayers} players.", nameof(seats));
        if (players.Select(p => p.Id).Distinct().Count() != players.Count)
            throw new ArgumentException("Each player can only sit at the table once.", nameof(seats));

        // Build one deck per five players, each card with its own Id.
        Decks = CheatRules.DecksFor(players.Count);
        var deck = new List<Card>();
        var nextId = 0;
        for (var d = 0; d < Decks; d++)
            foreach (var suit in Enum.GetValues<Suit>())
                foreach (var rank in CheatRules.AllRanks)
                    deck.Add(new Card(nextId++, rank, suit));

        Shuffle(deck);

        // Pick who starts, then deal the whole deck one at a time, starting with the player after them.
        turnIndex = this.random.Next(players.Count);
        for (var i = 0; i < deck.Count; i++)
            players[(turnIndex + 1 + i) % players.Count].Hand.Add(deck[i]);

        Log($"{Decks} {(Decks == 1 ? "deck" : "decks")} dealt. {Current.Name} goes first and can claim any rank.");
        Phase = CheatPhase.Playing;
    }

    public CheatPhase Phase { get; private set; }
    public int Decks { get; }
    public int TotalCards => Decks * 52;
    public CheatPlayer Current => players[turnIndex];
    public IReadOnlyList<CheatPlayer> Players => players;
    public bool IsOver => Phase == CheatPhase.Finished;
    public Guid? WinnerId { get; private set; }

    /// <summary>Cards in hands + the pile + cards removed when players left. Always equals <see cref="TotalCards"/>.</summary>
    public int CardsAccountedFor => players.Sum(p => p.Hand.Count) + pile.Count + discarded;

    // ------------------------------------------------------------------ moves

    /// <summary>
    /// The current player puts 1–4 of their cards face down and says what they are.
    /// The claim must be one below, the same as, or one above the current rank (anything at the start of a round).
    /// </summary>
    public bool Play(Guid playerId, IReadOnlyCollection<int> cardIds, Rank claimed, DateTimeOffset now)
    {
        if (Phase != CheatPhase.Playing || playerId != Current.Id) return false;

        var ids = cardIds.Distinct().ToList();
        if (ids.Count is < CheatRules.MinCardsPerPlay or > CheatRules.MaxCardsPerPlay) return false;
        if (!CheatRules.AllowedClaims(currentRank).Contains(claimed)) return false;

        // Give everyone a moment to call Cheat on the previous play.
        if (lastPlay is { } previous && now < previous.At + CheatRules.CheatWindow) return false;

        var player = Current;
        var cards = player.Hand.Where(c => ids.Contains(c.Id)).ToList();
        if (cards.Count != ids.Count) return false; // not all in their hand

        player.Hand.RemoveAll(c => ids.Contains(c.Id));
        pile.AddRange(cards);
        currentRank = claimed;
        lastPlay = new PendingPlay(player.Id, cards, claimed, now);
        lastReveal = null;
        Log($"{player.Name} plays {CheatRules.Cards(cards.Count)} claiming {CheatRules.Claim(claimed, cards.Count)}.");

        if (player.Hand.Count == 0)
        {
            // They might have won, but only once everyone has had the chance to challenge.
            Phase = CheatPhase.FinalCall;
            allowed.Clear();
            Log($"{player.Name} has no cards left! Everyone must allow it or call Cheat.");
            return true;
        }

        AdvanceTurn();
        return true;
    }

    /// <summary>Anyone except the player who made the last play says that play was a lie.</summary>
    public bool CallCheat(Guid callerId)
    {
        if (Phase is not (CheatPhase.Playing or CheatPhase.FinalCall) || lastPlay is not { } play) return false;

        var caller = Find(callerId);
        if (caller is null || caller.HasLeft || caller.Id == play.PlayerId) return false;
        if (Phase == CheatPhase.FinalCall && allowed.Contains(callerId)) return false; // already allowed it

        var player = Find(play.PlayerId)!;
        var lie = play.Cards.Any(c => c.Rank != play.Claimed);
        var loser = lie ? player : caller;
        var pileSize = pile.Count;

        // Whoever was wrong picks up the entire pile.
        loser.Hand.AddRange(pile);
        pile.Clear();

        revealCount++;
        lastReveal = new CheatReveal(revealCount, caller.Id, player.Id, play.Claimed, play.Cards.ToList(), lie, loser.Id, pileSize);
        lastPlay = null;
        currentRank = null; // the next play starts a new round

        Log($"{caller.Name} calls Cheat on {player.Name}!");
        Log(lie
            ? $"{player.Name} was cheating and picks up {pileSize} cards."
            : $"{player.Name} was telling the truth. {caller.Name} picks up {pileSize} cards.");

        if (Phase == CheatPhase.FinalCall)
        {
            if (!lie)
            {
                Win(player); // survived the challenge to their final play
                return true;
            }

            Phase = CheatPhase.Playing;
            allowed.Clear();
            AdvanceTurn(); // turnIndex still points at them, so move on to the next player
        }

        // In a normal round the next player hasn't played yet, so they start the new round.
        Log($"New round: {Current.Name} can claim any rank.");
        return true;
    }

    /// <summary>After someone's final play: a player says they won't challenge it.</summary>
    public bool Allow(Guid playerId)
    {
        if (Phase != CheatPhase.FinalCall) return false;
        if (!FinalResponders().Contains(playerId) || !allowed.Add(playerId)) return false;

        WinIfEveryoneAllowed();
        return true;
    }

    /// <summary>A player leaves mid-game: their cards leave the game with them, and play carries on.</summary>
    public bool Forfeit(Guid playerId)
    {
        var player = Find(playerId);
        if (player is null || player.HasLeft) return false;

        player.HasLeft = true;
        if (IsOver) return true;

        discarded += player.Hand.Count;
        player.Hand.Clear();
        Log($"{player.Name} leaves the game.");

        var active = players.Where(p => !p.HasLeft).ToList();
        if (active.Count == 1)
        {
            Win(active[0]);
            return true;
        }

        if (lastPlay?.PlayerId == player.Id)
        {
            lastPlay = null; // nobody can challenge someone who has gone
            if (Phase == CheatPhase.FinalCall)
            {
                Phase = CheatPhase.Playing;
                allowed.Clear();
            }
        }

        if (Current.Id == player.Id) AdvanceTurn();
        else WinIfEveryoneAllowed(); // they may have been the last player we were waiting for

        return true;
    }

    // ------------------------------------------------------------------ view

    public CheatView ViewFor(Guid viewerId)
    {
        var viewer = Find(viewerId);
        var canCall = lastPlay is not null
                      && viewer is { HasLeft: false }
                      && viewer.Id != lastPlay.PlayerId
                      && Phase is CheatPhase.Playing or CheatPhase.FinalCall
                      && !(Phase == CheatPhase.FinalCall && allowed.Contains(viewerId));

        return new CheatView(
            Phase,
            Current.Id,
            currentRank,
            players.Select(x => new CheatPlayerView(x.Id, x.Name, x.Hand.Count, x.HasLeft)).ToList(),
            viewer?.Hand.OrderBy(c => c.Rank).ThenBy(c => c.Suit).ToList() ?? [],
            pile.Count,
            lastPlay is { } last ? new CheatPlay(last.PlayerId, last.Cards.Count, last.Claimed, last.At) : null,
            lastReveal,
            WaitingOn(),
            canCall,
            Phase == CheatPhase.Playing && lastPlay is { } pending ? pending.At + CheatRules.CheatWindow : null,
            WinnerId,
            Decks,
            log.ToList());
    }

    // ------------------------------------------------------------------ helpers

    private IReadOnlyList<Guid> WaitingOn() => Phase switch
    {
        CheatPhase.Playing => [Current.Id],
        CheatPhase.FinalCall => FinalResponders().Where(id => !allowed.Contains(id)).ToList(),
        _ => []
    };

    /// <summary>Everyone still playing, except the player whose final cards are on the pile.</summary>
    private IEnumerable<Guid> FinalResponders() =>
        players.Where(p => !p.HasLeft && p.Id != lastPlay?.PlayerId).Select(p => p.Id);

    private void WinIfEveryoneAllowed()
    {
        if (Phase != CheatPhase.FinalCall || lastPlay is not { } play) return;
        if (FinalResponders().All(allowed.Contains)) Win(Find(play.PlayerId)!);
    }

    private void Win(CheatPlayer winner)
    {
        Phase = CheatPhase.Finished;
        WinnerId = winner.Id;
        allowed.Clear();
        Log($"{winner.Name} wins!");
    }

    private void AdvanceTurn()
    {
        do
        {
            turnIndex = (turnIndex + 1) % players.Count;
        }
        while (players[turnIndex].HasLeft);
    }

    private CheatPlayer? Find(Guid? id) => id is null ? null : players.FirstOrDefault(p => p.Id == id);

    private void Shuffle(List<Card> cards)
    {
        for (var i = cards.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (cards[i], cards[j]) = (cards[j], cards[i]);
        }
    }

    private void Log(string message)
    {
        log.Add(message);
        if (log.Count > MaxLogEntries) log.RemoveAt(0);
    }
}