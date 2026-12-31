using Microsoft.Extensions.DependencyInjection;
using NetGames.Games.Abstractions;

namespace NetGames.Games.CastleDuel;

public sealed class CastleDuelModule : GameModule<CastleDuelGame>
{
    public override string Slug => "castle-duel";
    public override string Name => "Castle Duel";

    public override string Description =>
        "Two castles, one winner. Play building, attack and magic cards to raise your castle to 100 or bring your rival's crashing down to 0.";

    public override int MinPlayers => DuelRules.Players;
    public override int MaxPlayers => DuelRules.Players;
    public override string? IconUrl => "_content/NetGames.Games.CastleDuel/icon.svg";

    // One lobby for the whole app, shared by every player. AddGame<CastleDuelModule>() calls this.
    public override void ConfigureServices(IServiceCollection services) =>
        services.AddSingleton<DuelLobby>();
}
