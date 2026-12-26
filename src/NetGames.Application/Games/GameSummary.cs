using NetGames.Domain.Games;

namespace NetGames.Application.Games;

/// <summary>What the UI needs to show a game card. The UI never receives Domain entities directly.</summary>
public sealed record GameSummary(Guid Id, string Slug, string Name, string Description, int MinPlayers, int MaxPlayers)
{
    public static GameSummary From(Game game) =>
        new(game.Id, game.Slug, game.Name, game.Description, game.MinPlayers, game.MaxPlayers);
}