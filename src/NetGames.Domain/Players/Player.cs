using NetGames.Domain.Common;

namespace NetGames.Domain.Players;

/// <summary>A person's game profile. Linked to (but separate from) their login account.</summary>
public class Player : Entity
{
    public const int DisplayNameMaxLength = 32;

    public string UserId { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public DateTime JoinedAtUtc { get; private set; }

    private Player() { } // Required by EF Core

    public static Player Create(string userId, string displayName, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new DomainException("A player must be linked to a user account.");

        var player = new Player { UserId = userId, JoinedAtUtc = nowUtc };
        player.Rename(displayName);
        return player;
    }

    public void Rename(string displayName)
    {
        displayName = displayName?.Trim() ?? string.Empty;

        if (displayName.Length is 0 or > DisplayNameMaxLength)
            throw new DomainException($"Display name must be 1–{DisplayNameMaxLength} characters.");

        DisplayName = displayName;
    }
}