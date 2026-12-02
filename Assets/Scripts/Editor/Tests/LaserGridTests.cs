using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// =============================================================================
// LaserGridTests
// Author: Hamitha Viyyapu
//
// Edit Mode tests for the Level 5 reactor beam rules, including the real
// Level 5 mirror layout (both reactor phases must be solvable).
// Run: Window > General > Test Runner > EditMode > Run All
// =============================================================================
public class LaserGridTests
{
    // Level 5 layout: mirror cells and their solutions (true = "/").
    static readonly Vector2Int[] Cells =
    {
        new Vector2Int(1, 2), new Vector2Int(1, 1), new Vector2Int(2, 3), new Vector2Int(2, 2), new Vector2Int(2, 0),
        new Vector2Int(3, 2), new Vector2Int(5, 2), new Vector2Int(5, 1), new Vector2Int(6, 1), new Vector2Int(6, 0),
    };
    static readonly bool[] PhaseOne = { true, true, true, false, false, false, false, false, false, true };
    static readonly bool[] PhaseTwo = { true, true, true, true,  false, true,  true,  false, false, true };

    static readonly Vector2Int EntryA = new Vector2Int(0, 1);
    static readonly Vector2Int EntryB = new Vector2Int(6, 2);

    static LaserGrid Level5Grid() => new LaserGrid(7, 4, new Vector2Int(3, 3));

    static Dictionary<Vector2Int, bool> Layout(bool[] states)
    {
        var layout = new Dictionary<Vector2Int, bool>();
        for (int i = 0; i < Cells.Length; i++) layout[Cells[i]] = states[i];
        return layout;
    }

    static bool[] Flipped(bool[] states)
    {
        var result = new bool[states.Length];
        for (int i = 0; i < states.Length; i++) result[i] = !states[i];
        return result;
    }

    [Test]
    public void SlashTurnsRightIntoUp()
    {
        Assert.AreEqual(Vector2Int.up, LaserGrid.Reflect(Vector2Int.right, true));
        Assert.AreEqual(Vector2Int.right, LaserGrid.Reflect(Vector2Int.up, true));
        Assert.AreEqual(Vector2Int.down, LaserGrid.Reflect(Vector2Int.left, true));
    }

    [Test]
    public void BackslashTurnsRightIntoDown()
    {
        Assert.AreEqual(Vector2Int.down, LaserGrid.Reflect(Vector2Int.right, false));
        Assert.AreEqual(Vector2Int.left, LaserGrid.Reflect(Vector2Int.up, false));
        Assert.AreEqual(Vector2Int.up, LaserGrid.Reflect(Vector2Int.left, false));
    }

    [Test]
    public void EmptyGridBeamGoesStraightAcross()
    {
        var result = new LaserGrid(4, 2, new Vector2Int(1, 1)).Trace(null, new Vector2Int(0, 0), Vector2Int.right);
        Assert.AreEqual(4, result.Cells.Count);
        Assert.AreEqual(Vector2Int.right, result.ExitDirection);
        Assert.IsFalse(result.ReachesReceiver);
    }

    [Test]
    public void SingleMirrorCanReachTheReceiver()
    {
        var grid = new LaserGrid(3, 2, new Vector2Int(2, 1));
        var mirrors = new Dictionary<Vector2Int, bool> { { new Vector2Int(2, 1), true } };
        Assert.IsTrue(grid.Trace(mirrors, new Vector2Int(0, 1), Vector2Int.right).ReachesReceiver);
    }

    [Test]
    public void LeavingUpFromAnotherColumnDoesNotCount()
    {
        var grid = new LaserGrid(3, 2, new Vector2Int(2, 1));
        var mirrors = new Dictionary<Vector2Int, bool> { { new Vector2Int(1, 1), true } };
        var result = grid.Trace(mirrors, new Vector2Int(0, 1), Vector2Int.right);
        Assert.AreEqual(Vector2Int.up, result.ExitDirection);
        Assert.IsFalse(result.ReachesReceiver);
    }

    [Test]
    public void Level5PhaseOneSolutionReachesThePod()
    {
        Assert.IsTrue(Level5Grid().Trace(Layout(PhaseOne), EntryA, Vector2Int.right).ReachesReceiver);
    }

    [Test]
    public void Level5PhaseTwoSolutionReachesThePod()
    {
        Assert.IsTrue(Level5Grid().Trace(Layout(PhaseTwo), EntryB, Vector2Int.left).ReachesReceiver);
    }

    [Test]
    public void Level5StartLayoutIsUnsolvedInBothPhases()
    {
        var start = Layout(Flipped(PhaseOne));
        Assert.IsFalse(Level5Grid().Trace(start, EntryA, Vector2Int.right).ReachesReceiver);
        Assert.IsFalse(Level5Grid().Trace(start, EntryB, Vector2Int.left).ReachesReceiver);
    }

    [Test]
    public void Level5ReactorShiftBreaksTheOldRoute()
    {
        Assert.IsFalse(Level5Grid().Trace(Layout(PhaseOne), EntryB, Vector2Int.left).ReachesReceiver);
        int changes = 0;
        for (int i = 0; i < PhaseOne.Length; i++) if (PhaseOne[i] != PhaseTwo[i]) changes++;
        Assert.AreEqual(3, changes);
    }

    [Test]
    public void Level5PhaseOneRouteUsesNineMirrors()
    {
        var result = Level5Grid().Trace(Layout(PhaseOne), EntryA, Vector2Int.right);
        int used = 0;
        foreach (Vector2Int cell in Cells) if (result.Cells.Contains(cell)) used++;
        Assert.AreEqual(9, used);
    }

    [Test]
    public void InvalidGridIsRejected()
    {
        Assert.Throws<System.ArgumentException>(() => new LaserGrid(0, 3, Vector2Int.zero));
    }
}
