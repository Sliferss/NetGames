using System;

namespace NetGames.Games.Abstractions;

/// <summary>Describes a game so the platform can list it in the library and host it.</summary>
public interface IGameModule
{
    /// <summary>Unique, URL-friendly key, e.g. "guess-the-number" → /games/guess-the-number.</summary>
    string Slug { get; }
    string Name { get; }
    string Description { get; }
    int MinPlayers { get; }
    int MaxPlayers { get; }

    /// <summary>Square logo, e.g. "_content/NetGames.Games.MyGame/icon.svg". Null shows the game's initials.</summary>
    string? IconUrl { get; }

    /// <summary>The Blazor component that renders the game. Must inherit GameComponentBase.</summary>
    Type ComponentType { get; }
}

/// <summary>Base class for a game's module. TComponent is the game's main component.</summary>
public abstract class GameModule<TComponent> : IGameModule where TComponent : GameComponentBase
{
    public abstract string Slug { get; }
    public abstract string Name { get; }
    public abstract string Description { get; }
    public abstract int MinPlayers { get; }
    public abstract int MaxPlayers { get; }
    public virtual string? IconUrl => null;
    public Type ComponentType => typeof(TComponent);
}