using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

/// <summary>Builds UI objects and theme assets, and destroys them after each test.</summary>
internal class UiTestScene
{
    private readonly List<Object> _spawned = new();

    public T Make<T>() where T : ScriptableObject { var o = ScriptableObject.CreateInstance<T>(); _spawned.Add(o); return o; }
    public T Track<T>(T o) where T : Object { _spawned.Add(o); return o; }

    /// <summary>Unity ignores a change to a transform too small to matter, so a tween may end a hair short.</summary>
    public static void AssertClose(Vector3 expected, Vector3 actual)
        => Assert.Less(Vector3.Distance(expected, actual), .001f, $"expected {expected}, was {actual}");

    /// <summary>Waits on the clock of the tweens: after a slow frame a wall clock wait ends before they do.</summary>
    public static IEnumerator Wait(float seconds)
    {
        for (float time = 0f; time < seconds;)
        {
            yield return null;
            time += Mathf.Min(Time.unscaledDeltaTime, .05f);
        }
    }

    public void Clear()
    {
        for (int i = _spawned.Count - 1; i >= 0; i--) if (_spawned[i]) Object.DestroyImmediate(_spawned[i]);
        _spawned.Clear();
    }

    public GameObject Node(string name, Transform parent = null, params System.Type[] components)
    {
        var go = Track(new GameObject(name, typeof(RectTransform)));
        go.transform.SetParent(parent, false);
        foreach (var type in components) go.AddComponent(type);
        return go;
    }

    public RectTransform Canvas()
    {
        var go = Node("canvas", null, typeof(Canvas), typeof(GraphicRaycaster));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        return (RectTransform)go.transform;
    }

    public UiThemeProvider Provider(UiTheme theme, Transform parent = null)
    {
        var provider = Node("provider", parent).AddComponent<UiThemeProvider>();
        provider.Theme = theme;
        return provider;
    }

    public UiTheme Theme(Color advance = default)
    {
        var theme = Make<UiTheme>();
        theme.palette = Make<UiPalette>();
        theme.palette.Set(UiColorToken.Advance, advance == default ? Color.green : advance);
        theme.style = Make<UiStyle>();
        return theme;
    }

    public Sprite Sprite()
    {
        var texture = Track(new Texture2D(4, 4));
        return Track(UnityEngine.Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f)));
    }
}
