namespace NetGames.Application.Abstractions;

/// <summary>Saves all pending changes in one transaction.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}