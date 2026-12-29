using Microsoft.Extensions.DependencyInjection;
using NetGames.Games.Abstractions;

namespace NetGames.Games.Coup;

public sealed class CoupModule : GameModule<CoupGame>
{
    public override string Slug => "coup";
    public override string Name => "Coup";

    public override string Description =>
        "Bluff your way to power. Claim any character, call out the liars, and be the last player with influence. 2 to 6 players.";

    public override int MinPlayers => CoupRules.MinPlayers;
    public override int MaxPlayers => CoupRules.MaxPlayers;
    public override string? IconUrl => "_content/NetGames.Games.Coup/icon.svg";

    // One lobby for the whole app, shared by every player. AddGame<CoupModule>() calls this.
    public override void ConfigureServices(IServiceCollection services) =>
        services.AddSingleton<CoupLobby>();
}
