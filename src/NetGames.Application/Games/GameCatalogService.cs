using NetGames.Application.Abstractions;
using NetGames.Domain.Games;

namespace NetGames.Application.Games;

public class GameCatalogService(IGameRepository games, IUnitOfWork unitOfWork)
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

    /// <summary>
    /// Makes the database match the installed games: adds new ones, updates changed details,
    /// re-enables returning ones, and disables any that are no longer installed.
    /// </summary>
    public async Task SyncAsync(IReadOnlyCollection<GameRegistration> installed, CancellationToken ct = default)
    {
        var duplicateSlugs = installed
            .GroupBy(r => r.Slug.Trim().ToLowerInvariant())
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        if (duplicateSlugs.Count > 0)
            throw new InvalidOperationException($"More than one game uses the slug: {string.Join(", ", duplicateSlugs)}");

        var existing = (await games.GetAllAsync(ct)).ToDictionary(g => g.Slug);

        foreach (var registration in installed)
        {
            var slug = registration.Slug.Trim().ToLowerInvariant();

            if (existing.Remove(slug, out var game))
            {
                game.UpdateDetails(registration.Name, registration.Description,
                    registration.MinPlayers, registration.MaxPlayers, registration.IconUrl);
                game.Enable();
            }
            else
            {
                games.Add(Game.Create(slug, registration.Name, registration.Description,
                    registration.MinPlayers, registration.MaxPlayers, registration.IconUrl));
            }
        }

        foreach (var notInstalled in existing.Values)
            notInstalled.Disable(); // Kept (match history stays valid) but hidden from the library

        await unitOfWork.SaveChangesAsync(ct);
    }
}