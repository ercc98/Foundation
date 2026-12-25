using NUnit.Framework;
using ErccDev.Foundation.Audio;

public class AudioCurrentTests : AudioFixtureBase
{
    [Test]
    public void Current_Is_Public_And_Is_The_Running_Manager()
    {
        Assert.IsNotNull(typeof(AudioManagerBase).GetProperty("Current"), "public static property");
        Assert.AreSame(_mgr, AudioManagerBase.Current);
    }
}
