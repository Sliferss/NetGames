using Microsoft.Extensions.DependencyInjection;

namespace NetGames.Games.Abstractions;

public static class GameServiceCollectionExtensions
{
    /// <summary>Installs a game: builder.Services.AddGame&lt;MyGameModule&gt;();</summary>
    public static IServiceCollection AddGame<TModule>(this IServiceCollection services)
        where TModule : class, IGameModule
    {
        services.AddSingleton<IGameModule, TModule>();
        return services;
    }
}