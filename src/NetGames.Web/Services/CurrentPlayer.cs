using System.Security.Claims;

using Microsoft.AspNetCore.Components.Authorization;

using NetGames.Application.Players;

namespace NetGames.Web.Services;

/// <summary>
/// Gets the Player profile for whoever is signed in, creating it on their first visit.
/// Pages (and later, games) use this instead of touching Identity directly.
/// </summary>
public sealed class CurrentPlayer(AuthenticationStateProvider authStateProvider, PlayerService players)
{
    private PlayerProfile? cached;

    public async Task<PlayerProfile?> GetAsync(CancellationToken ct = default)
    {
        if (cached is not null)
            return cached;

        var user = (await authStateProvider.GetAuthenticationStateAsync()).User;
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
            return null; // Not signed in

        // "sam.jones@company.com" → "sam.jones" (they can rename later)
        var suggestedName = user.Identity?.Name?.Split('@')[0] ?? "Player";

        cached = await players.GetOrCreateAsync(userId, suggestedName, ct);
        return cached;
    }
}