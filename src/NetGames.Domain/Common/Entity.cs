namespace NetGames.Domain.Common;

public abstract class Entity
{
    // Version 7 GUIDs are time-ordered, which keeps database indexes efficient.
    public Guid Id { get; protected init; } = Guid.CreateVersion7();
}