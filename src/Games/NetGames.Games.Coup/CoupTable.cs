using NetGames.Games.Abstractions;

namespace NetGames.Games.Coup;

public enum CoupTableStatus
{
    /// <summary>Open in the lobby. Players can join until the host starts the game.</summary>
    Waiting,
    Playing,
    Finished,

    /// <summary>The host left before starting, or the table sat idle too long.</summary>
    Closed
}

/// <summary>
/// One game of Coup shared by 2 to 6 players. Every player's component holds the same table.
/// <para>
/// Two locks keep it safe when several players act at once:
/// <c>gate</c> lets one move run at a time (including its database call), and
/// <c>sync</c> stops a player's screen reading the round halfway through someone else's move.
/// </para>
/// </summary>
public sealed class CoupTable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly object sync = new();
    private readonly List<GamePlayer> seats = [];
    private readonly Dictionary<Guid, IGameSession> sessions = [];
    private CoupRound? round;
    private Guid matchId;
    private bool matchOpen;

    internal CoupTable(GamePlayer host, IGameSession session)
    {
        Host = host;
        seats.Add(host);
        sessions[host.Id] = session;
        CreatedAt = LastActivity = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; } = Guid.NewGuid();
    public GamePlayer Host { get; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset LastActivity { get; private set; }
    public CoupTableStatus Status { get; private set; } = CoupTableStatus.Waiting;

    /// <summary>Which court characters the deck uses. The host can change it until the game starts.</summary>
    public CourtSet CourtSet { get; private set; } = CourtSet.Both;

    /// <summary>Raised after anything changes, so every player's screen can redraw.</summary>
    public event Action? Changed;

    public IReadOnlyList<GamePlayer> Players
    {
        get { lock (sync) return seats.ToList(); }
    }

    public bool CanStart
    {
        get { lock (sync) return Status == CoupTableStatus.Waiting && seats.Count >= CoupRules.MinPlayers; }
    }

    public bool IsFull
    {
        get { lock (sync) return seats.Count >= CoupRules.MaxPlayers; }
    }

    /// <summary>True if the player belongs at this table now: waiting for the start, or still in the game.</summary>
    public bool IsActiveFor(Guid playerId)
    {
        lock (sync)
        {
            if (!seats.Any(s => s.Id == playerId)) return false;

            return Status switch
            {
                CoupTableStatus.Waiting => true,
                CoupTableStatus.Playing => round?.Players.FirstOrDefault(p => p.Id == playerId) is { HasLeft: false },
                _ => false
            };
        }
    }

    /// <summary>The round as this player may see it, or null before the game starts.</summary>
    public CoupView? ViewFor(Guid playerId)
    {
        lock (sync) return round?.ViewFor(playerId);
    }

    // ------------------------------------------------------------------ before the game

    public async Task<bool> JoinAsync(GamePlayer player, IGameSession session)
    {
        bool joined;
        await gate.WaitAsync();
        try
        {
            lock (sync)
            {
                joined = Status == CoupTableStatus.Waiting
                         && seats.Count < CoupRules.MaxPlayers
                         && !seats.Any(s => s.Id == player.Id);
                if (joined)
                {
                    seats.Add(player);
                    sessions[player.Id] = session;
                    Touch();
                }
            }
        }
        finally
        {
            gate.Release();
        }

        if (joined) Changed?.Invoke();
        return joined;
    }

    /// <summary>The host picks the court characters before starting.</summary>
    public async Task<bool> SetCourtSetAsync(GamePlayer player, CourtSet set)
    {
        bool changed;
        await gate.WaitAsync();
        try
        {
            lock (sync)
            {
                changed = Status == CoupTableStatus.Waiting && player.Id == Host.Id && CourtSet != set;
                if (changed)
                {
                    CourtSet = set;
                    Touch();
                }
            }
        }
        finally
        {
            gate.Release();
        }

        if (changed) Changed?.Invoke();
        return changed;
    }

    /// <summary>Only the host can start, and only once enough players have joined.</summary>
    public async Task<bool> StartAsync(GamePlayer player, IGameSession session)
    {
        await gate.WaitAsync();
        try
        {
            List<GamePlayer> players;
            lock (sync)
            {
                if (Status != CoupTableStatus.Waiting || player.Id != Host.Id || seats.Count < CoupRules.MinPlayers)
                    return false;
                players = seats.ToList();
            }

            // Record the match with every seated player, so each gets a result at the end.
            var id = await session.StartMatchAsync([.. players.Select(p => p.Id)]);

            lock (sync)
            {
                matchId = id;
                matchOpen = true;
                round = new CoupRound(players.Select(p => (p.Id, p.DisplayName)), CourtSet);
                Status = CoupTableStatus.Playing;
                Touch();
            }
        }
        finally
        {
            gate.Release();
        }

        Changed?.Invoke();
        return true;
    }

    // ------------------------------------------------------------------ moves

    public Task<bool> TakeActionAsync(GamePlayer player, IGameSession session, CoupAction action, Guid? target) =>
        MoveAsync(player, session, r => r.TakeAction(player.Id, action, target));

    public Task<bool> PassAsync(GamePlayer player, IGameSession session) =>
        MoveAsync(player, session, r => r.Pass(player.Id));

    public Task<bool> ChallengeAsync(GamePlayer player, IGameSession session) =>
        MoveAsync(player, session, r => r.Challenge(player.Id));

    public Task<bool> BlockAsync(GamePlayer player, IGameSession session, Character claim) =>
        MoveAsync(player, session, r => r.Block(player.Id, claim));

    public Task<bool> LoseInfluenceAsync(GamePlayer player, IGameSession session, int cardIndex) =>
        MoveAsync(player, session, r => r.LoseInfluence(player.Id, cardIndex));

    public Task<bool> ExchangeAsync(GamePlayer player, IGameSession session, IReadOnlyCollection<int> keep) =>
        MoveAsync(player, session, r => r.ChooseExchange(player.Id, keep));

    public Task<bool> ShowCardAsync(GamePlayer player, IGameSession session, int cardIndex) =>
        MoveAsync(player, session, r => r.ShowCard(player.Id, cardIndex));

    public Task<bool> DecideExamineAsync(GamePlayer player, IGameSession session, bool forceSwap) =>
        MoveAsync(player, session, r => r.DecideExamine(player.Id, forceSwap));

    /// <summary>Leaving before the start frees your seat. Leaving during the game is a forfeit.</summary>
    public async Task LeaveAsync(GamePlayer player, IGameSession session)
    {
        await gate.WaitAsync();
        try
        {
            lock (sync)
            {
                if (!seats.Any(s => s.Id == player.Id)) return;

                if (Status == CoupTableStatus.Playing)
                {
                    round!.Forfeit(player.Id); // they keep their seat so they still get a result
                }
                else
                {
                    seats.RemoveAll(s => s.Id == player.Id);
                    sessions.Remove(player.Id);
                    if (Status == CoupTableStatus.Waiting && (player.Id == Host.Id || seats.Count == 0))
                        Status = CoupTableStatus.Closed;
                }

                Touch();
            }

            await CompleteIfOverAsync(session);
        }
        finally
        {
            gate.Release();
        }

        Changed?.Invoke();
    }

    /// <summary>Closes an idle table. An unfinished match is abandoned, so it never counts.</summary>
    internal async Task AbandonAsync()
    {
        await gate.WaitAsync();
        try
        {
            bool open;
            List<IGameSession> candidates;
            lock (sync)
            {
                open = matchOpen;
                matchOpen = false;
                Status = CoupTableStatus.Closed;
                candidates = sessions.Values.ToList();
            }

            if (open)
            {
                // Any player's session can do it, but some may belong to closed browser tabs.
                foreach (var session in candidates)
                {
                    try
                    {
                        await session.AbandonMatchAsync(matchId);
                        break;
                    }
                    catch (Exception)
                    {
                        // That player's connection has probably gone: try the next one.
                        // If none work, the match simply stays open and never counts.
                    }
                }
            }
        }
        finally
        {
            gate.Release();
        }

        Changed?.Invoke();
    }

    // ------------------------------------------------------------------ helpers

    private async Task<bool> MoveAsync(GamePlayer player, IGameSession session, Func<CoupRound, bool> move)
    {
        bool moved;
        await gate.WaitAsync();
        try
        {
            lock (sync)
            {
                if (Status != CoupTableStatus.Playing || round is null) return false;
                sessions[player.Id] = session;
                moved = move(round);
                if (moved) Touch();
            }

            if (moved) await CompleteIfOverAsync(session);
        }
        finally
        {
            gate.Release();
        }

        if (moved) Changed?.Invoke();
        return moved;
    }

    /// <summary>When the round has a winner, the player whose move ended it records the result for everyone.</summary>
    private async Task CompleteIfOverAsync(IGameSession session)
    {
        GameResult[] results;
        lock (sync)
        {
            if (round is not { IsOver: true } || !matchOpen) return;

            matchOpen = false;
            Status = CoupTableStatus.Finished;
            results = round.Players
                .Select(p => new GameResult(p.Id, p.Id == round.WinnerId ? GameOutcome.Win : GameOutcome.Loss))
                .ToArray();
        }

        await session.CompleteMatchAsync(matchId, [.. results]);
    }

    private void Touch() => LastActivity = DateTimeOffset.UtcNow;
}
