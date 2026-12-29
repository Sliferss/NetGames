using Microsoft.Extensions.DependencyInjection;

using NetGames.Games.Abstractions;

namespace NetGames.Games.TicTacToe;

public sealed class TicTacToeModule : GameModule<TicTacToeGame>
{
    public override string Slug => "tic-tac-toe";
    public override string Name => "Tic Tac Toe";
    public override string Description => "Classic noughts and crosses against another player. Get three in a row to win.";
    public override int MinPlayers => 2;
    public override int MaxPlayers => 2;
    public override string? IconUrl => "_content/NetGames.Games.TicTacToe/icon.svg";

    // One lobby shared by every player
    public override void ConfigureServices(IServiceCollection services) =>
        services.AddSingleton<TicTacToeLobby>();
}