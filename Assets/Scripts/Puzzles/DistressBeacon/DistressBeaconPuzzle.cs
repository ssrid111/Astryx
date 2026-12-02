using System;

/// <summary>Short, ordered beacon puzzles. Room inventory is owned by the scene controller.</summary>
public sealed class DistressBeaconPuzzle
{
    readonly bool[] filters = new bool[3];
    public const int TargetFrequency = 64;
    public const int FrequencyTolerance = 2;
    public bool CrystalCollected { get; private set; }
    public bool CrystalInstalled { get; private set; }
    public bool Transmitted { get; private set; }
    public int Frequency { get; private set; } = 20;
    public bool SignalClear => filters[0] && !filters[1] && filters[2];
    public bool Aligned => CrystalInstalled && Math.Abs(Frequency - TargetFrequency) <= FrequencyTolerance;
    public bool FilterAt(int index) => index >= 0 && index < filters.Length && filters[index];
    public bool ToggleFilter(int index)
    {
        if (index < 0 || index >= filters.Length || CrystalCollected) return false;
        filters[index] = !filters[index]; return true;
    }
    public bool CollectCrystal()
    {
        if (!SignalClear || CrystalCollected) return false;
        CrystalCollected = true; return true;
    }
    public bool InstallCrystal()
    {
        if (!CrystalCollected || CrystalInstalled) return false;
        CrystalInstalled = true; return true;
    }
    public bool Tune(int frequency)
    {
        if (!CrystalInstalled || Transmitted) return false;
        Frequency = Math.Max(0, Math.Min(100, frequency)); return true;
    }
    public bool Transmit()
    {
        if (!Aligned || Transmitted) return false;
        Transmitted = true; return true;
    }
}
