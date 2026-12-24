using NUnit.Framework;
using ErccDev.Foundation.Core.Haptics;

public class HapticsServiceTests
{
    private class FakeHaptics : IHapticsService
    {
        public int Calls;
        public void Vibrate() => Calls++;
    }

    private IHapticsService _original;

    [SetUp]    public void SetUp()    => _original = HapticsService.Default;
    [TearDown] public void TearDown() => HapticsService.SetDefault(_original);

    [Test]
    public void Default_Is_Never_Null_And_Vibrate_Is_Safe_Without_Setup()
    {
        Assert.IsNotNull(HapticsService.Default);
        Assert.DoesNotThrow(HapticsService.Vibrate);   // no-op off mobile
    }

    [Test]
    public void SetDefault_Routes_Vibrate_To_The_Custom_Service()
    {
        var fake = new FakeHaptics();
        HapticsService.SetDefault(fake);

        HapticsService.Vibrate();

        Assert.AreSame(fake, HapticsService.Default);
        Assert.AreEqual(1, fake.Calls);
    }

    [Test]
    public void SetDefault_Null_Keeps_The_Current_Service()
    {
        var fake = new FakeHaptics();
        HapticsService.SetDefault(fake);

        HapticsService.SetDefault(null);

        Assert.AreSame(fake, HapticsService.Default);
    }
}
