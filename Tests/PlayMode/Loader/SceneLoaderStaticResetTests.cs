using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Loader;

public class SceneLoaderStaticResetTests
{
    private GameObject _go;

    [TearDown] public void TearDown() { if (_go) Object.DestroyImmediate(_go); }

    [Test]
    public void SceneLoader_Reset_Clears_Instance()
    {
        _go = new GameObject("loader");
        _go.AddComponent<SceneLoader>();
        Assert.IsNotNull(SceneLoader.Instance);

        var m = typeof(SceneLoader).GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.IsNotNull(m, "SceneLoader.ResetStatics should exist.");
        Assert.IsNotNull(m.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>());
        m.Invoke(null, null);

        Assert.IsNull(SceneLoader.Instance);
    }
}
