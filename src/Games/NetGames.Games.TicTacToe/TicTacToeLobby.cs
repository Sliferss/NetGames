using System.Collections.Concurrent;

using NetGames.Games.Abstractions;

namespace NetGames.Games.TicTacToe;

/// <summary>
/// One instance for the whole app (a singleton), holding every open and running table in memory.
/// Everyone who opens Tic Tac Toe talks to this same object.
/// </summary>
public sealed class TicTacToeLobby
{
    private static readonly TimeSpan IdleLimit = TimeSpan.FromMinutes(30);
    private readonly ConcurrentDictionary<Guid, TicTacToeTable> tables = new();

    /// <summary>Raised when tables are created, filled or closed, so lobby screens can refresh.</summary>
    public event Action? Changed;

    public IReadOnlyList<TicTacToeTable> OpenTables =>
        tables.Values.Where(t => t.Status == TableStatus.Waiting).OrderBy(t => t.CreatedAtUtc).ToList();

    /// <summary>The table a player is waiting at or playing on, so they can come back after a refresh.</summary>
    public TicTacToeTable? FindActiveTable(Guid playerId) =>
        tables.Values.FirstOrDefault(t => t.IsSeated(playerId) &&
                                          t.Status is TableStatus.Waiting or TableStatus.Playing);

    public TicTacToeTable CreateTable(GamePlayer host, IGameSession session)
    {
        if (FindActiveTable(host.Id) is { } existing)
            return existing; // One table at a time per player

        var table = new TicTacToeTable(host, session);
        table.Changed += OnTableChanged;
        tables[table.Id] = table;
        Changed?.Invoke();
        return table;
    }

    public async Task<TicTacToeTable?> JoinAsync(Guid tableId, GamePlayer guest, IGameSession session)
    {
        if (FindActiveTable(guest.Id) is not null)
            return null;

        return tables.TryGetValue(tableId, out var table) && await table.JoinAsync(guest, session)
            ? table
            : null;
    }

    public async Task SweepIdleTablesAsync()
    {
        var cutoff = DateTime.UtcNow - IdleLimit;
        foreach (var table in tables.Values.Where(t => t.LastActivityUtc < cutoff).ToList())
            await table.AbandonAsync();
    }

    private void OnTableChanged()
    {
        // Finished and cancelled tables leave the lobby; the players' screens still show the result
        foreach (var done in tables.Values.Where(t => t.Status is TableStatus.Finished or TableStatus.Cancelled).ToList())
        {
            done.Changed -= OnTableChanged;
            tables.TryRemove(done.Id, out _);
        }

        Changed?.Invoke();
    }
}