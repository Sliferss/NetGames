using System;
using System.Collections.Generic;

namespace NetGames.Games.GuessTheNumber;

public enum GuessFeedback { TooLow, TooHigh, Correct }

public sealed record GuessAttempt(int Number, GuessFeedback Feedback);

/// <summary>One round of the game. Pure logic, so it can be unit tested without Blazor.</summary>
public sealed class GuessTheNumberRound
{
    public const int Min = 1;
    public const int Max = 100;
    public const int MaxGuesses = 7;

    private readonly int secret;
    private readonly List<GuessAttempt> history = [];

    /// <param name="secret">Leave null for a random number. Tests can pass a fixed one.</param>
    public GuessTheNumberRound(int? secret = null)
    {
        if (secret is < Min or > Max)
            throw new ArgumentOutOfRangeException(nameof(secret));

        this.secret = secret ?? Random.Shared.Next(Min, Max + 1);
    }

    public IReadOnlyList<GuessAttempt> History => history;
    public int GuessesLeft => MaxGuesses - history.Count;
    public bool IsWon => history.Count > 0 && history[^1].Feedback == GuessFeedback.Correct;
    public bool IsOver => IsWon || GuessesLeft == 0;

    /// <summary>Only revealed once the round is over.</summary>
    public int? RevealedNumber => IsOver ? secret : null;

    public GuessFeedback Guess(int number)
    {
        if (IsOver)
            throw new InvalidOperationException("The round is over.");
        if (number is < Min or > Max)
            throw new ArgumentOutOfRangeException(nameof(number), $"Guess must be {Min}–{Max}.");

        var feedback = number == secret ? GuessFeedback.Correct
                     : number < secret ? GuessFeedback.TooLow
                     : GuessFeedback.TooHigh;

        history.Add(new GuessAttempt(number, feedback));
        return feedback;
    }
}