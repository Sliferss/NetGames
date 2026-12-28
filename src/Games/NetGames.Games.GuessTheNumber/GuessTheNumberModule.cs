using NetGames.Games.Abstractions;

namespace NetGames.Games.GuessTheNumber;

public sealed class GuessTheNumberModule : GameModule<GuessTheNumberGame>
{
    public override string Slug => "guess-the-number";
    public override string Name => "Guess the Number";
    public override string Description => "I'm thinking of a number from 1 to 100. Can you find it in 7 guesses?";
    public override int MinPlayers => 1;
    public override int MaxPlayers => 1;
    public override string? IconUrl => "_content/NetGames.Games.GuessTheNumber/icon.svg";
}