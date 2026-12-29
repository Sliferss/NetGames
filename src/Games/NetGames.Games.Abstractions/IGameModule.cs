using Microsoft.Extensions.DependencyInjection;

namespace NetGames.Games.Abstractions;

/// <summary>Describes a game so the platform can list it in the library and host it.</summary>
public interface IGameModule
{
    string Slug { get; }
    string Name { get; }
    string Description { get; }
    int MinPlayers { get; }
    int MaxPlayers { get; }
    string? IconUrl { get; }
    Type ComponentType { get; }

    /// <summary>Optional: register services the game needs, such as a shared lobby. Called once by AddGame.</summary>
    void ConfigureServices(IServiceCollection services) { }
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

    public virtual void ConfigureServices(IServiceCollection services) { }
}