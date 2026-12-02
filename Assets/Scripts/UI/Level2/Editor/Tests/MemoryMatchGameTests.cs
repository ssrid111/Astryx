using System.Linq;
using NUnit.Framework;

public sealed class MemoryMatchGameTests
{
    MemoryMatchGame Make() { var game = new MemoryMatchGame(42); game.SetPaused(false); return game; }
    [Test] public void DeckHasExactlySixPairs()
    {
        var game = Make();
        var groups = Enumerable.Range(0,12).GroupBy(game.PatternAt).ToArray();
        Assert.AreEqual(6,groups.Length); Assert.IsTrue(groups.All(g=>g.Count()==2));
    }
    [Test] public void SameCardCannotMatchItself()
    {
        var game=Make();Assert.AreEqual(MemoryMatchGame.Pick.First,game.Choose(0));
        Assert.AreEqual(MemoryMatchGame.Pick.Ignored,game.Choose(0));Assert.AreEqual(0,game.Moves);
    }
    [Test] public void MatchingPairStaysRevealed()
    {
        var game=Make();int other=Enumerable.Range(1,11).First(i=>game.PatternAt(i)==game.PatternAt(0));
        game.Choose(0);Assert.AreEqual(MemoryMatchGame.Pick.Match,game.Choose(other));
        game.Tick(2);Assert.IsTrue(game.IsFaceUp(0));Assert.IsTrue(game.IsMatched(other));Assert.AreEqual(1,game.Pairs);Assert.AreEqual(1,game.Moves);
        Assert.AreEqual(MemoryMatchGame.Pick.Ignored,game.Choose(other));
    }
    [Test] public void ThirdCardIsBlockedDuringMismatch()
    {
        var game=Make();int other=Enumerable.Range(1,11).First(i=>game.PatternAt(i)!=game.PatternAt(0));
        game.Choose(0);Assert.AreEqual(MemoryMatchGame.Pick.Mismatch,game.Choose(other));
        int third=Enumerable.Range(0,12).First(i=>i!=0&&i!=other);
        Assert.AreEqual(MemoryMatchGame.Pick.Ignored,game.Choose(third));Assert.AreEqual(1,game.Moves);
    }
    [Test] public void MismatchClosesAfterDelay()
    {
        var game=Make();int other=Enumerable.Range(1,11).First(i=>game.PatternAt(i)!=game.PatternAt(0));
        game.Choose(0);game.Choose(other);Assert.IsFalse(game.Tick(.4f));Assert.IsTrue(game.IsFaceUp(0));
        Assert.IsTrue(game.Tick(.6f));Assert.IsFalse(game.IsFaceUp(0));Assert.IsFalse(game.Resolving);
    }
    [Test] public void PauseFreezesBothClockAndMismatch()
    {
        var game=Make();int other=Enumerable.Range(1,11).First(i=>game.PatternAt(i)!=game.PatternAt(0));
        game.Choose(0);game.Choose(other);game.Tick(.2f);game.SetPaused(true);game.Tick(100);
        Assert.AreEqual(.2f,game.Elapsed,.001);Assert.IsTrue(game.Resolving);
        Assert.AreEqual(MemoryMatchGame.Pick.Ignored,game.Choose(3));
        game.SetPaused(false);Assert.IsFalse(game.Tick(.2f));Assert.IsTrue(game.Tick(.6f));
    }
    [Test] public void SixthPairCompletesGameAndStopsClock()
    {
        var game=Make();game.Tick(12);
        foreach(var pair in Enumerable.Range(0,12).GroupBy(game.PatternAt))
        { var cards=pair.ToArray();game.Choose(cards[0]);game.Choose(cards[1]); }
        Assert.IsTrue(game.Complete);Assert.AreEqual(6,game.Moves);Assert.AreEqual(6,game.Pairs);
        game.Tick(100);Assert.AreEqual(12,game.Elapsed);Assert.AreEqual(MemoryMatchGame.Pick.Ignored,game.Choose(0));
    }
    [Test] public void HintRevealsAllUnseenCardsForThreeSecondsWithoutScoring()
    {
        var game = Make();
        int other = Enumerable.Range(1, MemoryMatchGame.CardCount - 1).First(i => game.PatternAt(i) != game.PatternAt(0));
        game.Choose(0);
        game.Choose(other);
        game.Tick(1f);

        Assert.IsTrue(game.RevealUnseenCards());
        var revealed = Enumerable.Range(0, MemoryMatchGame.CardCount).Where(game.IsFaceUp).ToArray();
        Assert.AreEqual(MemoryMatchGame.CardCount - 2, revealed.Length);
        Assert.IsFalse(revealed.Contains(0));
        Assert.IsFalse(revealed.Contains(other));
        Assert.AreEqual(0, game.Pairs);
        Assert.AreEqual(1, game.Moves);

        game.SetPaused(true);
        Assert.IsFalse(game.Tick(10f));
        Assert.IsTrue(game.ShowingHint);
        game.SetPaused(false);
        Assert.IsFalse(game.Tick(2.75f));
        Assert.IsTrue(revealed.All(game.IsFaceUp));
        Assert.IsTrue(game.Tick(.25f));
        Assert.IsFalse(revealed.Any(game.IsFaceUp));
        Assert.IsFalse(game.RevealUnseenCards());
    }
    [Test] public void RestartClearsAllTransientState()
    {
        var game=Make();game.Choose(0);game.Tick(10);var before=Enumerable.Range(0,12).Select(game.PatternAt).ToArray();game.Reset();
        Assert.AreEqual(0,game.Moves);Assert.AreEqual(0,game.Pairs);Assert.AreEqual(0,game.Elapsed);Assert.AreEqual(-1,game.First);Assert.IsTrue(game.Paused);
        Assert.IsTrue(Enumerable.Range(0,12).All(i=>!game.IsFaceUp(i)));Assert.IsFalse(before.SequenceEqual(Enumerable.Range(0,12).Select(game.PatternAt)));
    }
    [TestCase(-1)] [TestCase(12)] [TestCase(99)] public void InvalidIndexIsIgnored(int index)
    { Assert.AreEqual(MemoryMatchGame.Pick.Ignored,Make().Choose(index)); }
    [Test] public void InvalidDeltaCannotCorruptClock()
    { var game=Make();game.Tick(float.NaN);game.Tick(float.PositiveInfinity);game.Tick(-1);Assert.AreEqual(0,game.Elapsed); }
}
