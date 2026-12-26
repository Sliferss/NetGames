using Microsoft.AspNetCore.Identity;

namespace NetGames.Infrastructure.Identity;

/// <summary>The login account (email, password hash, etc.). Game data lives on Player, not here.</summary>
public class ApplicationUser : IdentityUser
{
}