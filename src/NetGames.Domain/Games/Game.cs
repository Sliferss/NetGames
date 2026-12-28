using NetGames.Domain.Common;

namespace NetGames.Domain.Games;

/// <summary>An entry in the game catalogue, e.g. "Tic Tac Toe".</summary>
public class Game : Entity
{
    public const int SlugMaxLength = 50;
    public const int NameMaxLength = 80;
    public const int DescriptionMaxLength = 500;
    public const int IconUrlMaxLength = 300;

    /// <summary>URL-friendly unique key, e.g. "tic-tac-toe". Used in routes like /games/tic-tac-toe.</summary>
    public string Slug { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public int MinPlayers { get; private set; }
    public int MaxPlayers { get; private set; }
    public bool IsEnabled { get; private set; }

    /// <summary>Path to the game's square logo, e.g. "games/icons/tic-tac-toe.svg". Optional.</summary>
    public string? IconUrl { get; private set; }

    private Game() { } // Required by EF Core

    public static Game Create(string slug, string name, string description, int minPlayers, int maxPlayers, string? iconUrl = null)
    {
        slug = slug?.Trim().ToLowerInvariant() ?? string.Empty;

        if (slug.Length is 0 or > SlugMaxLength ||
            !slug.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-'))
            throw new DomainException("Slug must use lowercase letters, numbers and hyphens, e.g. \"tic-tac-toe\".");

        var game = new Game { Slug = slug, IsEnabled = true };
        game.UpdateDetails(name, description, minPlayers, maxPlayers, iconUrl);
        return game;
    }

    public void UpdateDetails(string name, string description, int minPlayers, int maxPlayers, string? iconUrl = null)
    {
        name = name?.Trim() ?? string.Empty;
        description = description?.Trim() ?? string.Empty;
        iconUrl = string.IsNullOrWhiteSpace(iconUrl) ? null : iconUrl.Trim();

        if (name.Length is 0 or > NameMaxLength)
            throw new DomainException($"Game name must be 1–{NameMaxLength} characters.");
        if (description.Length > DescriptionMaxLength)
            throw new DomainException($"Description must be at most {DescriptionMaxLength} characters.");
        if (minPlayers < 1 || maxPlayers < minPlayers)
            throw new DomainException("Player limits must satisfy 1 ≤ min ≤ max.");
        if (iconUrl is { Length: > IconUrlMaxLength })
            throw new DomainException($"Icon URL must be at most {IconUrlMaxLength} characters.");

        Name = name;
        Description = description;
        MinPlayers = minPlayers;
        MaxPlayers = maxPlayers;
        IconUrl = iconUrl;
    }

    public void Enable() => IsEnabled = true;
    public void Disable() => IsEnabled = false;
}