using System;
using NUnit.Framework;

// =============================================================================
// WallSequenceTests
// Author: Hamitha Viyyapu
//
// Edit Mode tests for the Level 3 wall riddle rules.
// Run: Window > General > Test Runner > EditMode > Run All
// =============================================================================
public class WallSequenceTests
{
    static readonly string[] Order = { "Bolt", "Star", "Orbit", "Waves", "Flower" };

    [Test]
    public void StartsAtZeroAndExpectsFirstSymbol()
    {
        var sequence = new WallSequence(Order);
        Assert.AreEqual(0, sequence.Progress);
        Assert.AreEqual(5, sequence.Length);
        Assert.AreEqual("Bolt", sequence.NextSymbol);
        Assert.IsFalse(sequence.Solved);
    }

    [Test]
    public void CorrectSymbolAdvancesProgress()
    {
        var sequence = new WallSequence(Order);
        Assert.AreEqual(WallSequence.Result.Correct, sequence.Press("Bolt"));
        Assert.AreEqual(1, sequence.Progress);
        Assert.AreEqual("Star", sequence.NextSymbol);
    }

    [Test]
    public void WrongSymbolResetsProgress()
    {
        var sequence = new WallSequence(Order);
        sequence.Press("Bolt");
        sequence.Press("Star");
        Assert.AreEqual(WallSequence.Result.Wrong, sequence.Press("Diamond"));
        Assert.AreEqual(0, sequence.Progress);
        Assert.AreEqual("Bolt", sequence.NextSymbol);
    }

    [Test]
    public void RightSymbolsInWrongOrderFail()
    {
        var sequence = new WallSequence(Order);
        Assert.AreEqual(WallSequence.Result.Wrong, sequence.Press("Star"));
        Assert.AreEqual(0, sequence.Progress);
    }

    [Test]
    public void FullOrderSolvesThePuzzle()
    {
        var sequence = new WallSequence(Order);
        for (int i = 0; i < Order.Length - 1; i++)
            Assert.AreEqual(WallSequence.Result.Correct, sequence.Press(Order[i]));
        Assert.AreEqual(WallSequence.Result.Solved, sequence.Press("Flower"));
        Assert.IsTrue(sequence.Solved);
        Assert.IsNull(sequence.NextSymbol);
    }

    [Test]
    public void PressesAfterSolvedAreIgnored()
    {
        var sequence = new WallSequence(Order);
        foreach (string symbol in Order) sequence.Press(symbol);
        Assert.AreEqual(WallSequence.Result.Ignored, sequence.Press("Diamond"));
        Assert.IsTrue(sequence.Solved);
    }

    [Test]
    public void CanRecoverAfterAMistake()
    {
        var sequence = new WallSequence(Order);
        sequence.Press("Bolt");
        sequence.Press("Waves");
        foreach (string symbol in Order) sequence.Press(symbol);
        Assert.IsTrue(sequence.Solved);
    }

    [Test]
    public void ForceSolvedOpensImmediately()
    {
        var sequence = new WallSequence(Order);
        sequence.ForceSolved();
        Assert.IsTrue(sequence.Solved);
        Assert.AreEqual(Order.Length, sequence.Progress);
    }

    [Test]
    public void ResetGoesBackToStart()
    {
        var sequence = new WallSequence(Order);
        sequence.Press("Bolt");
        sequence.Reset();
        Assert.AreEqual(0, sequence.Progress);
    }

    [Test]
    public void ShuffleMovesEveryButton()
    {
        var random = new Random(565);
        for (int run = 0; run < 200; run++)
        {
            int[] moves = WallSequence.Derangement(6, random);
            for (int i = 0; i < moves.Length; i++)
                Assert.AreNotEqual(i, moves[i], "A button stayed in its old spot.");
        }
    }

    [Test]
    public void ShuffleUsesEverySpotOnce()
    {
        int[] moves = WallSequence.Derangement(6, new Random(7));
        CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4, 5 }, moves);
    }

    [Test]
    public void ShuffleNeedsTwoSpots()
    {
        Assert.Throws<ArgumentException>(() => WallSequence.Derangement(1, new Random()));
    }

    [Test]
    public void EmptyOrderIsRejected()
    {
        Assert.Throws<ArgumentException>(() => new WallSequence(new string[0]));
        Assert.Throws<ArgumentNullException>(() => new WallSequence(null));
    }
}
