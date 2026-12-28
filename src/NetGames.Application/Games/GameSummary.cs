using NetGames.Domain.Games;

namespace NetGames.Application.Games;

/// <summary>What the UI needs to show a game tile. The UI never receives Domain entities directly.</summary>
public sealed record GameSummary(
    Guid Id, string Slug, string Name, string Description, int MinPlayers, int MaxPlayers, string? IconUrl)
{
    public string PlayersLabel =>
        MinPlayers == MaxPlayers
            ? $"{MinPlayers} player{(MinPlayers == 1 ? "" : "s")}"
            : $"{MinPlayers}–{MaxPlayers} players";

    public static GameSummary From(Game game) =>
        new(game.Id, game.Slug, game.Name, game.Description, game.MinPlayers, game.MaxPlayers, game.IconUrl);
}