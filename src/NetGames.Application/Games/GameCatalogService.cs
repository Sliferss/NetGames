using NetGames.Application.Abstractions;

namespace NetGames.Application.Games;

public class GameCatalogService(IGameRepository games)
{
    public async Task<IReadOnlyList<GameSummary>> GetAvailableGamesAsync(CancellationToken ct = default)
    {
        var enabled = await games.GetEnabledAsync(ct);
        return enabled.Select(GameSummary.From).ToList();
    }

    public async Task<GameSummary?> GetBySlugAsync(string slug, CancellationToken ct = default)
    {
        var game = await games.GetBySlugAsync(slug.Trim().ToLowerInvariant(), ct);
        return game is null ? null : GameSummary.From(game);
    }
}