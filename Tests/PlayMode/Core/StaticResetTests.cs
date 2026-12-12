using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Audio;
using ErccDev.Foundation.Core.Events;
using ErccDev.Foundation.Core.Gameplay;
using ErccDev.Foundation.Core.Notifications;
using ErccDev.Foundation.Loader;
using ErccDev.Foundation.Services;

/// <summary>
/// The private ResetStatics hooks (RuntimeInitializeOnLoadMethod, SubsystemRegistration) keep static state
/// from leaking between play sessions when domain reload is disabled. Invoked here by reflection.
/// </summary>
public class StaticResetTests
{
    private const BindingFlags Any = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    private static void Reset(Type t)
    {
        var m = t.GetMethod("ResetStatics", Any);
        Assert.IsNotNull(m, $"{t.Name}.ResetStatics should exist.");
        Assert.IsNotNull(m.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>(), $"{t.Name}.ResetStatics needs the attribute.");
        m.Invoke(null, null);
    }

    private class TestAudio : AudioManagerBase { }
    private class TestData : GameDataServiceBase { protected override List<ScriptableObject> BuildObjects() => new(); }

    private GameObject _go;

    [TearDown]
    public void TearDown()
    {
        if (_go) UnityEngine.Object.DestroyImmediate(_go);
        if (EventBus.Instance) UnityEngine.Object.DestroyImmediate(EventBus.Instance.gameObject);
    }

    [Test]
    public void EventBus_Reset_Clears_The_Singleton()
    {
        _go = new GameObject("bus");
        _go.AddComponent<EventBus>();
        Assert.IsNotNull(EventBus.Instance);

        Reset(typeof(EventBus));

        Assert.IsNull(EventBus.Instance);
    }

    [Test]
    public void NotificationService_Reset_Restores_Null_Object_And_Clears_DefaultChanged()
    {
        int changes = 0;
        NotificationService.DefaultChanged += _ => changes++;
        var fake = new GameObject("n").AddComponent<TestNotificationManager>();
        _go = fake.gameObject;
        NotificationService.SetDefault(fake);
        Assert.AreSame(fake, NotificationService.Default);
        int before = changes;

        Reset(typeof(NotificationService));

        Assert.AreNotSame(fake, NotificationService.Default);
        NotificationService.SetDefault(fake);     // would have raised the old handler
        Assert.AreEqual(before, changes, "DefaultChanged subscribers are cleared.");
        NotificationService.ClearDefault(fake);
    }

    private class TestNotificationManager : NotificationManagerBase { protected override void Awake() { } }

#pragma warning disable 0618   // GameEvents is deprecated; its reset is still covered until 2.0
    [Test]
    public void GameEvents_Reset_Drops_Subscribers()
    {
        int started = 0, over = 0;
        Action a = () => started++, b = () => over++;
        GameEvents.GameStarted += a;
        GameEvents.GameOver    += b;

        Reset(typeof(GameEvents));
        GameEvents.RaiseGameStarted();
        GameEvents.RaiseGameOver();

        Assert.AreEqual(0, started);
        Assert.AreEqual(0, over);
    }
#pragma warning restore 0618

    [Test]
    public void SceneLoader_Reset_Clears_Instance()
    {
        _go = new GameObject("loader");
        _go.AddComponent<SceneLoader>();
        Assert.IsNotNull(SceneLoader.Instance);

        Reset(typeof(SceneLoader));

        Assert.IsNull(SceneLoader.Instance);
    }

    [Test]
    public void AudioManagerBase_And_GameDataServiceBase_Reset_Clear_Their_Slot()
    {
        var audioField = typeof(AudioManagerBase).GetField("_instance", Any);
        var dataField  = typeof(GameDataServiceBase).GetField("_instance", Any);

        _go = new GameObject("both");
        _go.AddComponent<TestAudio>();
        _go.AddComponent<TestData>();
        Assert.IsNotNull(audioField.GetValue(null));
        Assert.IsNotNull(dataField.GetValue(null));

        Reset(typeof(AudioManagerBase));
        Reset(typeof(GameDataServiceBase));

        Assert.IsNull(audioField.GetValue(null));
        Assert.IsNull(dataField.GetValue(null));
    }
}
