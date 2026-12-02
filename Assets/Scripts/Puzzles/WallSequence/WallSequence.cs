using System;
using System.Collections.Generic;

// =============================================================================
// WallSequence
// Author: Hamitha Viyyapu
//
// Plain C# rules for the Level 3 wall riddle: the symbols have to be pressed
// in one exact order. A wrong symbol resets the progress back to the start.
// Kept separate from MonoBehaviours so it can be unit tested.
// =============================================================================
public sealed class WallSequence
{
    public enum Result { Correct, Wrong, Solved, Ignored }

    private readonly string[] order;

    public int    Progress { get; private set; }
    public int    Length   => order.Length;
    public bool   Solved   => Progress >= order.Length;
    public string NextSymbol => Solved ? null : order[Progress];

    public WallSequence(IEnumerable<string> symbols)
    {
        if (symbols == null) throw new ArgumentNullException(nameof(symbols));
        order = new List<string>(symbols).ToArray();
        if (order.Length == 0) throw new ArgumentException("The sequence needs at least one symbol.");
    }

    public Result Press(string symbol)
    {
        if (Solved) return Result.Ignored;

        if (symbol != order[Progress])
        {
            Progress = 0;
            return Result.Wrong;
        }

        Progress++;
        return Solved ? Result.Solved : Result.Correct;
    }

    public void Reset() => Progress = 0;

    // Load game -> the hatch was already open.
    public void ForceSolved() => Progress = order.Length;
}
