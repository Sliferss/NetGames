using NetGames.Games.Abstractions;

namespace NetGames.Games.TicTacToe;

public enum TableStatus { Waiting, Playing, Finished, Cancelled }

/// <summary>
/// One game, shared by both players' browser connections.
/// The gate lets only one change happen at a time, even if both players click at once.
/// </summary>
public sealed class TicTacToeTable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly IGameSession hostSession;
    private Guid matchId;

    internal TicTacToeTable(GamePlayer host, IGameSession session)
    {
        Host = host;
        hostSession = session;
    }

    public Guid Id { get; } = Guid.NewGuid();
    public GamePlayer Host { get; }                   // plays X
    public GamePlayer? Guest { get; private set; }    // plays O
    public TicTacToeBoard Board { get; } = new();
    public TableStatus Status { get; private set; } = TableStatus.Waiting;
    public string? ResultText { get; private set; }
    public DateTime CreatedAtUtc { get; } = DateTime.UtcNow;
    public DateTime LastActivityUtc { get; private set; } = DateTime.UtcNow;

    /// <summary>Raised after every change, so both players' screens can redraw.</summary>
    public event Action? Changed;

    public bool IsSeated(Guid playerId) => Host.Id == playerId || Guest?.Id == playerId;

    public Mark MarkFor(Guid playerId) =>
        playerId == Host.Id ? Mark.X : Guest?.Id == playerId ? Mark.O : Mark.None;

    public GamePlayer? OpponentOf(Guid playerId) => playerId == Host.Id ? Guest : Host;

    internal async Task<bool> JoinAsync(GamePlayer guest, IGameSession session)
    {
        await gate.WaitAsync();
        try
        {
            if (Status != TableStatus.Waiting || guest.Id == Host.Id)
                return false;

            // A two-player match is recorded as soon as both players are seated
            matchId = await session.StartMatchAsync(new[] { Host.Id, guest.Id });
            Guest = guest;
            Status = TableStatus.Playing;
            LastActivityUtc = DateTime.UtcNow;
        }
        finally
        {
            gate.Release();
        }

        Changed?.Invoke();
        return true;
    }

    public async Task PlayAsync(GamePlayer player, int index, IGameSession session)
    {
        await gate.WaitAsync();
        try
        {
            var mark = MarkFor(player.Id);
            if (Status != TableStatus.Playing || !Board.CanPlay(index, mark))
                return; // Not your turn, square taken, or game over: ignore the click

            Board.Play(index, mark);
            LastActivityUtc = DateTime.UtcNow;

            if (Board.IsOver)
            {
                await session.CompleteMatchAsync(matchId, ResultsFromBoard());
                Status = TableStatus.Finished;
                ResultText = Board.Winner switch
                {
                    Mark.X => $"{Host.DisplayName} wins!",
                    Mark.O => $"{Guest!.DisplayName} wins!",
                    _ => "It’s a draw."
                };
            }
        }
        finally
        {
            gate.Release();
        }

        Changed?.Invoke();
    }

    /// <summary>The host cancels a waiting table, or a player leaves mid-game (counts as a loss).</summary>
    public async Task LeaveAsync(GamePlayer player, IGameSession session)
    {
        await gate.WaitAsync();
        try
        {
            if (Status == TableStatus.Waiting && player.Id == Host.Id)
            {
                Status = TableStatus.Cancelled;
            }
            else if (Status == TableStatus.Playing && IsSeated(player.Id))
            {
                var winner = OpponentOf(player.Id)!;
                await session.CompleteMatchAsync(matchId, new[]
                {
                    new GameResult(winner.Id, GameOutcome.Win),
                    new GameResult(player.Id, GameOutcome.Loss)
                });
                Status = TableStatus.Finished;
                ResultText = $"{player.DisplayName} left. {winner.DisplayName} wins!";
            }

            LastActivityUtc = DateTime.UtcNow;
        }
        finally
        {
            gate.Release();
        }

        Changed?.Invoke();
    }

    /// <summary>Used by the lobby to clear out tables nobody has touched for a long time.</summary>
    internal async Task AbandonAsync()
    {
        await gate.WaitAsync();
        try
        {
            if (Status == TableStatus.Playing)
                await hostSession.AbandonMatchAsync(matchId); // Abandoned matches never count

            if (Status is TableStatus.Waiting or TableStatus.Playing)
            {
                Status = TableStatus.Cancelled;
                ResultText = "This game timed out.";
            }
        }
        finally
        {
            gate.Release();
        }

        Changed?.Invoke();
    }

    private GameResult[] ResultsFromBoard() => Board.Winner switch
    {
        Mark.X => [new(Host.Id, GameOutcome.Win), new(Guest!.Id, GameOutcome.Loss)],
        Mark.O => [new(Host.Id, GameOutcome.Loss), new(Guest!.Id, GameOutcome.Win)],
        _ => [new(Host.Id, GameOutcome.Draw), new(Guest!.Id, GameOutcome.Draw)]
    };
}