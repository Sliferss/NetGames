using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using NetGames.Application.Games;
using NetGames.Application.Leaderboards;
using NetGames.Application.Matches;
using NetGames.Application.Players;

namespace NetGames.Application;

public static class DependencyInjection
{
    /// <summary>Registers all Application services. Called once from Program.cs.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<GameCatalogService>();
        services.AddScoped<PlayerService>();
        services.AddScoped<MatchService>();
        services.AddScoped<LeaderboardService>();

        return services;
    }
}