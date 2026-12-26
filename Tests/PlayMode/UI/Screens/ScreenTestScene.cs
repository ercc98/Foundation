using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

/// <summary>Builds screens and their parts, and destroys them after each test.</summary>
internal class ScreenTestScene
{
    private readonly List<Object> _spawned = new();

    public T Track<T>(T o) where T : Object { _spawned.Add(o); return o; }
    public T Make<T>() where T : ScriptableObject => Track(ScriptableObject.CreateInstance<T>());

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

    public TMP_Text Text(Transform parent, string name = "text") => Node(name, parent).AddComponent<TextMeshProUGUI>();

    public Image Image(Transform parent, string name = "image") => Node(name, parent).AddComponent<Image>();

    public UiButton Button(Transform parent)
    {
        var go     = Node("button", parent);
        var button = go.AddComponent<UiButton>();
        button.label = Text(go.transform, "label");
        return button;
    }

    public Sprite Sprite()
    {
        var texture = Track(new Texture2D(4, 4));
        return Track(UnityEngine.Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f)));
    }
}
