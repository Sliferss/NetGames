using Microsoft.EntityFrameworkCore;

using NetGames.Application.Abstractions;
using NetGames.Domain.Players;

namespace NetGames.Infrastructure.Persistence.Repositories;

internal sealed class PlayerRepository(AppDbContext db) : IPlayerRepository
{
    public Task<Player?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Players.FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<Player?> GetByUserIdAsync(string userId, CancellationToken ct = default) =>
        db.Players.FirstOrDefaultAsync(p => p.UserId == userId, ct);

    public async Task<IReadOnlyList<Player>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default)
    {
        var idList = ids.Distinct().ToList();
        return await db.Players.Where(p => idList.Contains(p.Id)).ToListAsync(ct);
    }

    public void Add(Player player) => db.Players.Add(player);
}