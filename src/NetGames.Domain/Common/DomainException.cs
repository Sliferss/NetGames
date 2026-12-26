namespace NetGames.Domain.Common;

/// <summary>Thrown when an action would break a business rule.</summary>
public class DomainException(string message) : Exception(message);