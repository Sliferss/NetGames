using Microsoft.AspNetCore.Components;

namespace NetGames.Games.Abstractions;

/// <summary>Every game's main component inherits this to get access to the platform.</summary>
public abstract class GameComponentBase : ComponentBase
{
    /// <summary>Supplied by the platform. Use it to start matches and report results.</summary>
    [Parameter, EditorRequired]
    public IGameSession Session { get; set; } = default!;

    /// <summary>Shortcut for the signed-in player.</summary>
    protected GamePlayer Me => Session.Player;
}