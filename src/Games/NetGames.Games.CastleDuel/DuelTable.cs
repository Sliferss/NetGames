using NetGames.Games.Abstractions;

namespace NetGames.Games.CastleDuel;

public enum DuelTableStatus
{
    /// <summary>Open in the lobby. Players can join until the host starts the game.</summary>
    Waiting,
    Playing,
    Finished,

    /// <summary>The host left before starting, or the table sat idle too long.</summary>
    Closed
}

/// <summary>
/// One Castle Duel between two players. Both players' components hold the same table.
/// <para>
/// Two locks keep it safe when several players act at once:
/// <c>gate</c> lets one move run at a time (including its database call), and
/// <c>sync</c> stops a player's screen reading the round halfway through someone else's move.
/// </para>
/// </summary>
public sealed class DuelTable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly object sync = new();
    private readonly List<GamePlayer> seats = [];
    private readonly Dictionary<Guid, IGameSession> sessions = [];
    private DuelRound? round;
    private Guid matchId;
    private bool matchOpen;

    internal DuelTable(GamePlayer host, IGameSession session)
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
    public DuelTableStatus Status { get; private set; } = DuelTableStatus.Waiting;

    public event Action? Changed;

    public IReadOnlyList<GamePlayer> Players
    {
        get { lock (sync) return seats.ToList(); }
    }

    public bool CanStart
    {
        get { lock (sync) return Status == DuelTableStatus.Waiting && seats.Count >= DuelRules.Players; }
    }

    public bool IsFull
    {
        get { lock (sync) return seats.Count >= DuelRules.Players; }
    }

    /// <summary>True if the player belongs at this table now: waiting for the start, or still in the game.</summary>
    public bool IsActiveFor(Guid playerId)
    {
        lock (sync)
        {
            if (!seats.Any(s => s.Id == playerId)) return false;

            return Status switch
            {
                DuelTableStatus.Waiting => true,
                DuelTableStatus.Playing => round?.Players.FirstOrDefault(p => p.Id == playerId) is { HasLeft: false },
                _ => false
            };
        }
    }

    /// <summary>The round as this player may see it, or null before the game starts.</summary>
    public DuelView? ViewFor(Guid playerId)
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
                joined = Status == DuelTableStatus.Waiting
                         && seats.Count < DuelRules.Players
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
                if (Status != DuelTableStatus.Waiting || player.Id != Host.Id || seats.Count < DuelRules.Players)
                    return false;
                players = seats.ToList();
            }

            // Record the match with every seated player, so each gets a result at the end.
            var id = await session.StartMatchAsync([.. players.Select(p => p.Id)]);

            lock (sync)
            {
                matchId = id;
                matchOpen = true;
                round = new DuelRound(players.Select(p => (p.Id, p.DisplayName)));
                Status = DuelTableStatus.Playing;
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

    public Task<bool> PlayAsync(GamePlayer player, IGameSession session, int handIndex) =>
        MoveAsync(player, session, r => r.Play(player.Id, handIndex));

    public Task<bool> DiscardAsync(GamePlayer player, IGameSession session, int handIndex) =>
        MoveAsync(player, session, r => r.Discard(player.Id, handIndex));

    public Task<bool> EndTurnAsync(GamePlayer player, IGameSession session) =>
        MoveAsync(player, session, r => r.EndTurnEarly(player.Id));

    /// <summary>Leaving before the start frees your seat. Leaving during the game is a forfeit.</summary>
    public async Task LeaveAsync(GamePlayer player, IGameSession session)
    {
        await gate.WaitAsync();
        try
        {
            lock (sync)
            {
                if (!seats.Any(s => s.Id == player.Id)) return;

                if (Status == DuelTableStatus.Playing)
                {
                    round!.Forfeit(player.Id); // they keep their seat so they still get a result
                }
                else
                {
                    seats.RemoveAll(s => s.Id == player.Id);
                    sessions.Remove(player.Id);
                    if (Status == DuelTableStatus.Waiting && (player.Id == Host.Id || seats.Count == 0))
                        Status = DuelTableStatus.Closed;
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
                Status = DuelTableStatus.Closed;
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

    private async Task<bool> MoveAsync(GamePlayer player, IGameSession session, Func<DuelRound, bool> move)
    {
        bool moved;
        await gate.WaitAsync();
        try
        {
            lock (sync)
            {
                if (Status != DuelTableStatus.Playing || round is null) return false;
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
            Status = DuelTableStatus.Finished;
            results = round.Players
                .Select(p => new GameResult(p.Id,
                    round.IsDraw ? GameOutcome.Draw : p.Id == round.WinnerId ? GameOutcome.Win : GameOutcome.Loss))
                .ToArray();
        }

        await session.CompleteMatchAsync(matchId, [.. results]);
    }

    private void Touch() => LastActivity = DateTimeOffset.UtcNow;
}
