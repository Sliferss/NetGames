using Microsoft.Extensions.DependencyInjection;

namespace NetGames.Games.Abstractions;

public static class GameServiceCollectionExtensions
{
    /// <summary>Installs a game: builder.Services.AddGame&lt;MyGameModule&gt;();</summary>
    public static IServiceCollection AddGame<TModule>(this IServiceCollection services)
        where TModule : class, IGameModule, new()
    {
        IGameModule module = new TModule();
        module.ConfigureServices(services);          // the game's own services, if any
        services.AddSingleton(module);               // so the library and GameHost can find it
        return services;
    }
}