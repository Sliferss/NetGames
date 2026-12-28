namespace NetGames.Application.Games;

/// <summary>A game the running app has installed. Kept separate from the game contract so Application stays independent of it.</summary>
public sealed record GameRegistration(
    string Slug, string Name, string Description, int MinPlayers, int MaxPlayers, string? IconUrl);