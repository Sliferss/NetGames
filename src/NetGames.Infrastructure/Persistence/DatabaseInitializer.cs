using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using NetGames.Domain.Games;

namespace NetGames.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    /// <summary>
    /// Applies any pending migrations, then optionally adds placeholder games.
    /// Means teammates never have to run "dotnet ef database update" by hand in development.
    /// </summary>
    public static async Task InitialiseDatabaseAsync(this IServiceProvider services, bool seedSampleGames)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.MigrateAsync();

        if (seedSampleGames && !await db.Games.AnyAsync())
        {
            db.Games.AddRange(
                Game.Create("tic-tac-toe", "Tic Tac Toe",
                    "Classic noughts and crosses. Get three in a row to win.", 2, 2, "games/icons/tic-tac-toe.svg"),
                Game.Create("connect-four", "Connect Four",
                    "Drop counters into the grid and connect four before your opponent.", 2, 2, "games/icons/connect-four.svg"),
                Game.Create("word-guess", "Word Guess",
                    "Guess the hidden word one letter at a time.", 1, 1, "games/icons/word-guess.svg"),
                Game.Create("memory-match", "Memory Match",
                    "Flip the cards and find all the pairs.", 1, 2)); // No icon: shows initials instead

            await db.SaveChangesAsync();
        }
    }
}