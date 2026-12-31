using System.Collections.Concurrent;
using NetGames.Games.Abstractions;

namespace NetGames.Games.CastleDuel;

/// <summary>
/// Every Castle Duel table on the server. Registered as a singleton, so all players see the same tables.
/// Tables live in memory only: restarting the app clears them, and their unfinished matches never count.
/// </summary>
public sealed class DuelLobby
{
    private static readonly TimeSpan IdleLimit = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan KeepFinishedFor = TimeSpan.FromMinutes(5);

    private readonly ConcurrentDictionary<Guid, DuelTable> tables = new();

    /// <summary>Raised when a table opens, closes or changes, so lobby screens can redraw.</summary>
    public event Action? Changed;

    /// <summary>Tables waiting for players, oldest first.</summary>
    public IReadOnlyList<DuelTable> OpenTables =>
        tables.Values
            .Where(t => t.Status == DuelTableStatus.Waiting)
            .OrderBy(t => t.CreatedAt)
            .ToList();

    /// <summary>The table this player is waiting at or playing at, so a refresh puts them back.</summary>
    public DuelTable? FindActiveTable(Guid playerId) =>
        tables.Values.FirstOrDefault(t => t.IsActiveFor(playerId));

    public DuelTable CreateTable(GamePlayer host, IGameSession session)
    {
        if (FindActiveTable(host.Id) is { } existing) return existing;

        var table = new DuelTable(host, session);
        table.Changed += OnTableChanged;
        tables[table.Id] = table;
        Changed?.Invoke();
        return table;
    }

    public async Task<DuelTable?> JoinAsync(Guid tableId, GamePlayer player, IGameSession session)
    {
        if (FindActiveTable(player.Id) is { } existing) return existing;
        if (!tables.TryGetValue(tableId, out var table)) return null;

        return await table.JoinAsync(player, session) ? table : null;
    }

    /// <summary>Removes closed tables, finished ones after a few minutes, and abandons idle ones.</summary>
    public async Task SweepAsync()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var table in tables.Values)
        {
            var idle = now - table.LastActivity;

            if (table.Status == DuelTableStatus.Closed
                || (table.Status == DuelTableStatus.Finished && idle > KeepFinishedFor))
            {
                Remove(table);
            }
            else if (idle > IdleLimit)
            {
                await table.AbandonAsync();
                Remove(table);
            }
        }
    }

    private void Remove(DuelTable table)
    {
        if (!tables.TryRemove(table.Id, out _)) return;
        table.Changed -= OnTableChanged;
        Changed?.Invoke();
    }

    private void OnTableChanged() => Changed?.Invoke();
}
