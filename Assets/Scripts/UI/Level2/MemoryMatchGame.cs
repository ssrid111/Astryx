using System;

/// <summary>Six pairs, twelve shuffled cards. No Unity scene or presentation dependencies.</summary>
public sealed class MemoryMatchGame
{
    public const int PairCount = 6;
    public const int CardCount = PairCount * 2;
    public enum Pick { Ignored, First, Mismatch, Match, Completed }
    readonly Random random;
    readonly int[] patterns = new int[CardCount];
    readonly bool[] matched = new bool[CardCount];
    readonly bool[] seen = new bool[CardCount];
    public int First { get; private set; } = -1;
    public int Second { get; private set; } = -1;
    public int Moves { get; private set; }
    public int Pairs { get; private set; }
    public float Elapsed { get; private set; }
    public bool Paused { get; private set; } = true;
    public bool Complete => Pairs == PairCount;
    public bool ShowingHint { get; private set; }
    public bool Resolving => Second >= 0 || ShowingHint;
    float revealRemaining;

    public MemoryMatchGame(int? seed = null)
    {
        random = seed.HasValue ? new Random(seed.Value) : new Random();
        Reset();
    }
    public int PatternAt(int index) => patterns[index];
    public bool IsMatched(int index) => matched[index];
    public bool IsFaceUp(int index) => matched[index] || index == First || index == Second || (ShowingHint && !seen[index]);
    public void SetPaused(bool paused) => Paused = paused;
    public void Reset()
    {
        for (int i = 0; i < CardCount; i++) { patterns[i] = i / 2; matched[i] = seen[i] = false; }
        for (int i = CardCount - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            int saved = patterns[i]; patterns[i] = patterns[j]; patterns[j] = saved;
        }
        First = Second = -1; Moves = Pairs = 0; Elapsed = revealRemaining = 0; Paused = true;
        ShowingHint = false;
    }
    public Pick Choose(int index)
    {
        if (Paused || Complete || Resolving || index < 0 || index >= CardCount || matched[index] || index == First)
            return Pick.Ignored;
        seen[index] = true;
        if (First < 0) { First = index; return Pick.First; }
        Second = index; Moves++;
        if (patterns[First] != patterns[Second]) { revealRemaining = 0.9f; return Pick.Mismatch; }
        matched[First] = matched[Second] = true;
        Pairs++; First = Second = -1;
        return Complete ? Pick.Completed : Pick.Match;
    }
    public bool RevealUnseenCards()
    {
        if (Paused || Complete || Resolving || First >= 0) return false;
        for (int i = 0; i < CardCount; i++)
        {
            if (seen[i]) continue;
            ShowingHint = true;
            revealRemaining = 3f;
            return true;
        }
        return false;
    }

    // Returns true when a mismatch or hint has finished revealing. Pause freezes the reveal.
    public bool Tick(float seconds)
    {
        if (Paused || Complete || float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0) return false;
        Elapsed += seconds;
        if (!Resolving) return false;
        revealRemaining -= seconds;
        if (revealRemaining > 0) return false;
        if (ShowingHint)
        {
            for (int i = 0; i < CardCount; i++) seen[i] = true;
            ShowingHint = false;
        }
        First = Second = -1; revealRemaining = 0;
        return true;
    }
}
