using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace NetGames.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    /// <summary>
    /// Applies any pending migrations, so teammates never need to run "dotnet ef database update" by hand.
    /// Games are added separately by the catalogue sync, from the installed game modules.
    /// </summary>
    public static async Task InitialiseDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.MigrateAsync();
    }
}