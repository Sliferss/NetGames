using NetGames.Application.Games;
using NetGames.Games.Abstractions;

namespace NetGames.Web.Services;

public static class GameCatalogSync
{
    /// <summary>Runs at startup: puts every installed game into the library.</summary>
    public static async Task SyncGameCatalogAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();

        var installed = scope.ServiceProvider.GetServices<IGameModule>()
            .Select(m => new GameRegistration(m.Slug, m.Name, m.Description, m.MinPlayers, m.MaxPlayers, m.IconUrl))
            .ToList();

        await scope.ServiceProvider.GetRequiredService<GameCatalogService>().SyncAsync(installed);
    }
}