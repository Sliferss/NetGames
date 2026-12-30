using Microsoft.Extensions.DependencyInjection;
using NetGames.Games.Abstractions;

namespace NetGames.Games.Cheat;

public sealed class CheatModule : GameModule<CheatGame>
{
    public override string Slug => "cheat";
    public override string Name => "Cheat";

    public override string Description =>
        "Get rid of all your cards by playing them face down, honestly or not. Call Cheat on a liar and they take the pile. 2 to 15 players.";

    public override int MinPlayers => CheatRules.MinPlayers;
    public override int MaxPlayers => CheatRules.MaxPlayers;
    public override string? IconUrl => "_content/NetGames.Games.Cheat/icon.svg";

    // One lobby for the whole app, shared by every player. AddGame<CheatModule>() calls this.
    public override void ConfigureServices(IServiceCollection services) =>
        services.AddSingleton<CheatLobby>();
}
