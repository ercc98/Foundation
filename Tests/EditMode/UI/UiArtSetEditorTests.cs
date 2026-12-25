using System.Linq;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.UI.Editor;
using ErccDev.Foundation.UI.UGUI;

public class UiArtSetEditorTests
{
    private UiArtSet _game, _generic;

    [SetUp]
    public void SetUp()
    {
        _game    = ScriptableObject.CreateInstance<UiArtSet>();
        _generic = ScriptableObject.CreateInstance<UiArtSet>();
        _generic.entries.Add(new UiArtEntry { key = "icon/play" });
        _game.fallback = _generic;
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_game);
        Object.DestroyImmediate(_generic);
    }

    [Test]
    public void Known_Keys_Are_The_Built_In_Ones_And_Those_Of_The_Set_Chain()
    {
        _game.entries.Add(new UiArtEntry { key = "icon/kennel" });

        var keys = UiArtKeyList.For(_game).ToList();

        CollectionAssert.IsSubsetOf(new[] { "logo", "emblem", "hero", "currency", "star/on", "star/off", "curtain/pattern", "icon/play", "icon/kennel" }, keys);
        CollectionAssert.AllItemsAreUnique(keys);
        CollectionAssert.DoesNotContain(keys, "");
    }

    [Test]
    public void An_Entry_Is_Set_Once_And_Removed()
    {
        UiArtSetEditor.Set(_game, new UiArtEntry { key = "logo" });
        UiArtSetEditor.Set(_game, new UiArtEntry { key = "logo", tint = true });

        Assert.AreEqual(1, _game.entries.Count);
        Assert.IsTrue(_game.entries[0].tint);

        UiArtSetEditor.Remove(_game, "logo");
        Assert.IsEmpty(_game.entries);
    }
}
