using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Cameras;
using ErccDev.Foundation.Core.Haptics;

public class CameraShakerHapticsTests
{
    private class FakeHaptics : IHapticsService
    {
        public int Calls;
        public void Vibrate() => Calls++;
    }

    private GameObject _go;
    private CameraShakerBase _shaker;
    private CameraShakeProfile _profile;
    private FakeHaptics _fake;
    private IHapticsService _original;

    [SetUp]
    public void SetUp()
    {
        _original = HapticsService.Default;
        _fake = new FakeHaptics();
        HapticsService.SetDefault(_fake);

        _go = new GameObject("CameraShaker_Haptics");
        _shaker = _go.AddComponent<CameraShakerBase>();
        _profile = ScriptableObject.CreateInstance<CameraShakeProfile>();
    }

    [TearDown]
    public void TearDown()
    {
        HapticsService.SetDefault(_original);
        Object.DestroyImmediate(_go);
        Object.DestroyImmediate(_profile);
    }

    static void SetVibrate(CameraShakerBase s, bool value)
        => typeof(CameraShakerBase).GetField("vibrateMobile", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(s, value);

    [Test]
    public void Shake_Without_Vibrate_Flags_Does_Not_Vibrate()
    {
        _shaker.Shake(_profile);
        _shaker.Shake(1f, 1f, 0.1f);

        Assert.AreEqual(0, _fake.Calls);
    }

    [Test]
    public void Component_Flag_Vibrates_Through_HapticsService()
    {
        SetVibrate(_shaker, true);

        _shaker.Shake(1f, 1f, 0.1f);

        Assert.AreEqual(1, _fake.Calls);
    }

    [Test]
    public void Profile_Flag_Vibrates_Once_Even_When_The_Component_Flag_Is_Also_On()
    {
        _profile.vibrateMobile = true;
        SetVibrate(_shaker, true);

        _shaker.Shake(_profile);

        Assert.AreEqual(1, _fake.Calls);
    }
}
