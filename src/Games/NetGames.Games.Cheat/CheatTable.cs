using NetGames.Games.Abstractions;

namespace NetGames.Games.Cheat;

public enum CheatTableStatus
{
    /// <summary>Open in the lobby. Players can join until the host starts the game.</summary>
    Waiting,
    Playing,
    Finished,

    /// <summary>The host left before starting, or the table sat idle too long.</summary>
    Closed
}

/// <summary>
/// One game of Cheat shared by 2 to 15 players. Every player's component holds the same table.
/// <para>
/// Two locks keep it safe when several players act at once:
/// <c>gate</c> lets one move run at a time (including its database call), and
/// <c>sync</c> stops a player's screen reading the round halfway through someone else's move.
/// </para>
/// </summary>
public sealed class CheatTable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly object sync = new();
    private readonly List<GamePlayer> seats = [];
    private readonly Dictionary<Guid, IGameSession> sessions = [];
    private CheatRound? round;
    private Guid matchId;
    private bool matchOpen;

    internal CheatTable(GamePlayer host, IGameSession session)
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
    public CheatTableStatus Status { get; private set; } = CheatTableStatus.Waiting;

    public event Action? Changed;

    public IReadOnlyList<GamePlayer> Players
    {
        get { lock (sync) return seats.ToList(); }
    }

    public bool CanStart
    {
        get { lock (sync) return Status == CheatTableStatus.Waiting && seats.Count >= CheatRules.MinPlayers; }
    }

    public bool IsFull
    {
        get { lock (sync) return seats.Count >= CheatRules.MaxPlayers; }
    }

    /// <summary>True if the player belongs at this table now: waiting for the start, or still in the game.</summary>
    public bool IsActiveFor(Guid playerId)
    {
        lock (sync)
        {
            if (!seats.Any(s => s.Id == playerId)) return false;

            return Status switch
            {
                CheatTableStatus.Waiting => true,
                CheatTableStatus.Playing => round?.Players.FirstOrDefault(p => p.Id == playerId) is { HasLeft: false },
                _ => false
            };
        }
    }

    /// <summary>The round as this player may see it, or null before the game starts.</summary>
    public CheatView? ViewFor(Guid playerId)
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
                joined = Status == CheatTableStatus.Waiting
                         && seats.Count < CheatRules.MaxPlayers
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

    /// <summary>Only the host can start, and only once enough players have joined.</summary>
    public async Task<bool> StartAsync(GamePlayer player, IGameSession session)
    {
        await gate.WaitAsync();
        try
        {
            List<GamePlayer> players;
            lock (sync)
            {
                if (Status != CheatTableStatus.Waiting || player.Id != Host.Id || seats.Count < CheatRules.MinPlayers)
                    return false;
                players = seats.ToList();
            }

            // Record the match with every seated player, so each gets a result at the end.
            var id = await session.StartMatchAsync([.. players.Select(p => p.Id)]);

            lock (sync)
            {
                matchId = id;
                matchOpen = true;
                round = new CheatRound(players.Select(p => (p.Id, p.DisplayName)));
                Status = CheatTableStatus.Playing;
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

    public Task<bool> PlayAsync(GamePlayer player, IGameSession session, IReadOnlyCollection<int> cardIds, Rank claimed) =>
        MoveAsync(player, session, r => r.Play(player.Id, cardIds, claimed, DateTimeOffset.UtcNow));

    public Task<bool> CallCheatAsync(GamePlayer player, IGameSession session) =>
        MoveAsync(player, session, r => r.CallCheat(player.Id));

    public Task<bool> AllowAsync(GamePlayer player, IGameSession session) =>
        MoveAsync(player, session, r => r.Allow(player.Id));

    /// <summary>Leaving before the start frees your seat. Leaving during the game is a forfeit.</summary>
    public async Task LeaveAsync(GamePlayer player, IGameSession session)
    {
        await gate.WaitAsync();
        try
        {
            lock (sync)
            {
                if (!seats.Any(s => s.Id == player.Id)) return;

                if (Status == CheatTableStatus.Playing)
                {
                    round!.Forfeit(player.Id); // they keep their seat so they still get a result
                }
                else
                {
                    seats.RemoveAll(s => s.Id == player.Id);
                    sessions.Remove(player.Id);
                    if (Status == CheatTableStatus.Waiting && (player.Id == Host.Id || seats.Count == 0))
                        Status = CheatTableStatus.Closed;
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
                Status = CheatTableStatus.Closed;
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

    private async Task<bool> MoveAsync(GamePlayer player, IGameSession session, Func<CheatRound, bool> move)
    {
        bool moved;
        await gate.WaitAsync();
        try
        {
            lock (sync)
            {
                if (Status != CheatTableStatus.Playing || round is null) return false;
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
            Status = CheatTableStatus.Finished;
            results = round.Players
                .Select(p => new GameResult(p.Id, p.Id == round.WinnerId ? GameOutcome.Win : GameOutcome.Loss))
                .ToArray();
        }

        await session.CompleteMatchAsync(matchId, [.. results]);
    }

    private void Touch() => LastActivity = DateTimeOffset.UtcNow;
}
