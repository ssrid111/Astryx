using NUnit.Framework;

public sealed class DistressBeaconTests
{
    static DistressBeaconPuzzle ClearSignal()
    { var p=new DistressBeaconPuzzle();p.ToggleFilter(0);p.ToggleFilter(2);return p; }
    static DistressBeaconPuzzle Installed()
    {var p=ClearSignal();p.CollectCrystal();p.InstallCrystal();return p;}
    [Test] public void StartsWithNoiseAndNoCrystal()
    {var p=new DistressBeaconPuzzle();Assert.IsFalse(p.SignalClear);Assert.IsFalse(p.CrystalCollected);Assert.IsFalse(p.CrystalInstalled);Assert.IsFalse(p.Transmit());}
    [Test] public void OnlyCorrectBandsClearTheSignal()
    {
        for(int mask=0;mask<8;mask++)
        {var p=new DistressBeaconPuzzle();for(int i=0;i<3;i++)if((mask&(1<<i))!=0)p.ToggleFilter(i);Assert.AreEqual(mask==5,p.SignalClear);}
    }
    [Test] public void CannotCollectBeforeClearingSignal()
    {var p=new DistressBeaconPuzzle();Assert.IsFalse(p.CollectCrystal());Assert.IsFalse(p.CrystalCollected);}
    [Test] public void CrystalCanOnlyBeClaimedOnce()
    {var p=ClearSignal();Assert.IsTrue(p.CollectCrystal());Assert.IsFalse(p.CollectCrystal());Assert.IsFalse(p.ToggleFilter(0));Assert.IsTrue(p.SignalClear);}
    [Test] public void BeaconCannotSkipFirstPuzzle()
    {var p=new DistressBeaconPuzzle();Assert.IsFalse(p.InstallCrystal());Assert.IsFalse(p.Tune(64));Assert.IsFalse(p.Transmit());}
    [Test] public void CrystalInstallsOnce()
    {var p=ClearSignal();p.CollectCrystal();Assert.IsTrue(p.InstallCrystal());Assert.IsFalse(p.InstallCrystal());}
    [TestCase(61,false)] [TestCase(62,true)] [TestCase(64,true)] [TestCase(66,true)] [TestCase(67,false)]
    public void TuningToleranceHasClearBoundaries(int frequency,bool aligned)
    {var p=Installed();p.Tune(frequency);Assert.AreEqual(aligned,p.Aligned);Assert.AreEqual(aligned,p.Transmit());}
    [Test] public void FrequencyIsClampedToDialRange()
    {var p=Installed();p.Tune(-100);Assert.AreEqual(0,p.Frequency);p.Tune(200);Assert.AreEqual(100,p.Frequency);}
    [Test] public void TransmissionCannotRepeatOrRetune()
    {var p=Installed();p.Tune(64);Assert.IsTrue(p.Transmit());Assert.IsFalse(p.Transmit());Assert.IsFalse(p.Tune(20));Assert.IsTrue(p.Transmitted);Assert.AreEqual(64,p.Frequency);}
    [TestCase(-1)] [TestCase(3)]
    public void InvalidFilterCannotChangeState(int index)
    {var p=new DistressBeaconPuzzle();Assert.IsFalse(p.ToggleFilter(index));Assert.IsFalse(p.SignalClear);}
}
