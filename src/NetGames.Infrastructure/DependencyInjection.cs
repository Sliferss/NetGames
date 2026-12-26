using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using NetGames.Application.Abstractions;
using NetGames.Infrastructure.Persistence;
using NetGames.Infrastructure.Persistence.Queries;
using NetGames.Infrastructure.Persistence.Repositories;

namespace NetGames.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers the database and the implementations of Application's interfaces.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddScoped<IPlayerRepository, PlayerRepository>();
        services.AddScoped<IGameRepository, GameRepository>();
        services.AddScoped<IMatchRepository, MatchRepository>();
        services.AddScoped<ILeaderboardQueries, LeaderboardQueries>();

        return services;
    }
}