using Microsoft.EntityFrameworkCore;

using NetGames.Application.Abstractions;
using NetGames.Domain.Games;

namespace NetGames.Infrastructure.Persistence.Repositories;

internal sealed class GameRepository(AppDbContext db) : IGameRepository
{
    public Task<Game?> GetBySlugAsync(string slug, CancellationToken ct = default) =>
        db.Games.FirstOrDefaultAsync(g => g.Slug == slug, ct);

    public async Task<IReadOnlyList<Game>> GetEnabledAsync(CancellationToken ct = default) =>
        await db.Games.AsNoTracking()
                      .Where(g => g.IsEnabled)
                      .OrderBy(g => g.Name)
                      .ToListAsync(ct);
    public async Task<IReadOnlyList<Game>> GetAllAsync(CancellationToken ct = default) =>
        await db.Games.ToListAsync(ct);

    public void Add(Game game) => db.Games.Add(game);
}