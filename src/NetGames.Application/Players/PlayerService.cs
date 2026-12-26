using NetGames.Application.Abstractions;
using NetGames.Application.Common;
using NetGames.Domain.Players;

namespace NetGames.Application.Players;

public class PlayerService(IPlayerRepository players, IUnitOfWork unitOfWork, TimeProvider time)
{
    public async Task<PlayerProfile?> GetByUserIdAsync(string userId, CancellationToken ct = default)
    {
        var player = await players.GetByUserIdAsync(userId, ct);
        return player is null ? null : PlayerProfile.From(player);
    }

    /// <summary>Called after sign-up/sign-in: every logged-in user gets a player profile.</summary>
    public async Task<PlayerProfile> GetOrCreateAsync(string userId, string suggestedDisplayName, CancellationToken ct = default)
    {
        var existing = await players.GetByUserIdAsync(userId, ct);
        if (existing is not null)
            return PlayerProfile.From(existing);

        var name = string.IsNullOrWhiteSpace(suggestedDisplayName) ? "Player" : suggestedDisplayName.Trim();
        if (name.Length > Player.DisplayNameMaxLength)
            name = name[..Player.DisplayNameMaxLength];

        var player = Player.Create(userId, name, time.GetUtcNow().UtcDateTime);
        players.Add(player);
        await unitOfWork.SaveChangesAsync(ct);

        return PlayerProfile.From(player);
    }

    public async Task RenameAsync(Guid playerId, string newDisplayName, CancellationToken ct = default)
    {
        var player = await players.GetByIdAsync(playerId, ct)
            ?? throw new NotFoundException("Player not found.");

        player.Rename(newDisplayName);
        await unitOfWork.SaveChangesAsync(ct);
    }
}