using Microsoft.EntityFrameworkCore;

using NetGames.Application.Abstractions;
using NetGames.Domain.Matches;

namespace NetGames.Infrastructure.Persistence.Repositories;

internal sealed class MatchRepository(AppDbContext db) : IMatchRepository
{
    public Task<Match?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Matches.Include(m => m.Participants)
                  .FirstOrDefaultAsync(m => m.Id == id, ct);

    public void Add(Match match) => db.Matches.Add(match);
}