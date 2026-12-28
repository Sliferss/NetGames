using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using NetGames.Domain.Games;
using NetGames.Domain.Matches;
using NetGames.Domain.Players;
using NetGames.Infrastructure.Identity;

namespace NetGames.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    /// <summary>
    /// Applies pending migrations, then (in development) adds sample games and demo matches.
    /// Delete netgames.db to start again from scratch.
    /// </summary>
    public static async Task InitialiseDatabaseAsync(this IServiceProvider services, bool seedSampleData)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.MigrateAsync();

        if (!seedSampleData)
            return;

        await SeedGamesAsync(db);
        await SeedDemoMatchesAsync(db);
    }

    private static async Task SeedGamesAsync(AppDbContext db)
    {
        if (await db.Games.AnyAsync())
            return;

        db.Games.AddRange(
            Game.Create("tic-tac-toe", "Tic Tac Toe",
                "Classic noughts and crosses. Get three in a row to win.", 2, 2, "games/icons/tic-tac-toe.svg"),
            Game.Create("connect-four", "Connect Four",
                "Drop counters into the grid and connect four before your opponent.", 2, 2, "games/icons/connect-four.svg"),
            Game.Create("word-guess", "Word Guess",
                "Guess the hidden word one letter at a time.", 1, 1, "games/icons/word-guess.svg"),
            Game.Create("memory-match", "Memory Match",
                "Flip the cards and find all the pairs.", 1, 2));

        await db.SaveChangesAsync();
    }

    private static async Task SeedDemoMatchesAsync(AppDbContext db)
    {
        if (await db.Matches.AnyAsync())
            return;

        var now = DateTime.UtcNow;
        var random = new Random(2026); // Fixed seed: everyone on the team gets the same demo data

        // Demo accounts have no password, so they can't be signed into
        var players = new List<Player>();
        foreach (var name in new[] { "Ada", "Linus", "Grace", "Alan", "Margaret", "Dennis" })
        {
            var email = $"{name.ToLowerInvariant()}@demo.netgames.local";
            var user = new ApplicationUser
            {
                UserName = email,
                NormalizedUserName = email.ToUpperInvariant(),
                Email = email,
                NormalizedEmail = email.ToUpperInvariant(),
                EmailConfirmed = true
            };
            db.Users.Add(user);
            players.Add(Player.Create(user.Id, $"{name} (demo)", now.AddDays(-30)));
        }
        db.Players.AddRange(players);

        var games = await db.Games.Where(g => g.IsEnabled).ToListAsync();

        for (var i = 0; i < 60; i++)
        {
            var game = games[random.Next(games.Count)];
            var seatCount = random.Next(game.MinPlayers, game.MaxPlayers + 1);
            var seated = players.OrderBy(_ => random.Next()).Take(seatCount).ToList();
            var startedAt = now.AddDays(-random.Next(1, 30)).AddMinutes(-random.Next(0, 1440));

            // Uses the real Domain rules, exactly like a real game would
            var match = Match.Start(game, seated, startedAt);
            match.Complete(DemoResults(seated, random), startedAt.AddMinutes(random.Next(2, 15)));
            db.Matches.Add(match);
        }

        await db.SaveChangesAsync();
    }

    private static List<ParticipantResult> DemoResults(List<Player> seated, Random random)
    {
        if (seated.Count == 1) // Solo game: win or lose
            return [new(seated[0].Id, random.Next(100) < 55 ? MatchOutcome.Win : MatchOutcome.Loss)];

        if (random.Next(100) < 15) // Occasional draw
            return seated.Select(p => new ParticipantResult(p.Id, MatchOutcome.Draw)).ToList();

        var winner = seated[random.Next(seated.Count)];
        return seated.Select(p => new ParticipantResult(p.Id, p == winner ? MatchOutcome.Win : MatchOutcome.Loss)).ToList();
    }
}