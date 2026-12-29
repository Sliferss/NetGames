namespace NetGames.Games.TicTacToe;

public enum Mark { None, X, O }

/// <summary>The rules of noughts and crosses. Plain C#: no Blazor, no database, easy to unit test.</summary>
public sealed class TicTacToeBoard
{
    private static readonly int[][] Lines =
    [
        [0, 1, 2], [3, 4, 5], [6, 7, 8],   // rows
        [0, 3, 6], [1, 4, 7], [2, 5, 8],   // columns
        [0, 4, 8], [2, 4, 6]               // diagonals
    ];

    private readonly Mark[] cells = new Mark[9];

    public IReadOnlyList<Mark> Cells => cells;
    public Mark Turn { get; private set; } = Mark.X;   // X always starts
    public Mark Winner { get; private set; } = Mark.None;
    public IReadOnlyList<int> WinningLine { get; private set; } = [];

    public bool IsDraw => Winner == Mark.None && cells.All(c => c != Mark.None);
    public bool IsOver => Winner != Mark.None || IsDraw;

    public bool CanPlay(int index, Mark mark) =>
        !IsOver && mark != Mark.None && mark == Turn && index is >= 0 and <= 8 && cells[index] == Mark.None;

    public void Play(int index, Mark mark)
    {
        if (!CanPlay(index, mark))
            throw new InvalidOperationException("That move isn't allowed.");

        cells[index] = mark;

        var line = Lines.FirstOrDefault(l => l.All(i => cells[i] == mark));
        if (line is not null)
        {
            Winner = mark;
            WinningLine = line;
        }
        else
        {
            Turn = mark == Mark.X ? Mark.O : Mark.X;
        }
    }
}