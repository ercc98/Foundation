using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.Core.Collection;
using ErccDev.Foundation.UI.Screens;
using ErccDev.Foundation.UI.UGUI;

public class CollectionScreenTests
{
    private class FakeCollection : ICollectionService
    {
        private readonly HashSet<string> _found = new();
        public event Action<CollectionEntryDefinition> OnDiscovered;

        public bool IsDiscovered(string id) => _found.Contains(id);
        public bool Discover(string id) => _found.Add(id);
        public void Discover(CollectionEntryDefinition entry)
        {
            if (Discover(entry.entryId)) OnDiscovered?.Invoke(entry);
        }
        public int DiscoveredCount => _found.Count;
        public int TotalCount => 0;
        public float Completion01 => 0f;
    }

    private class Provider : ICollectionCardProvider
    {
        public CollectionCardInfo Describe(CollectionEntryDefinition entry, bool owned)
            => new() { title = "T " + entry.entryId, how = "Win", state = "2/4", showProgress = true, progress01 = .5f, owned = owned };
    }

    private readonly ScreenTestScene _scene = new();
    private FakeCollection _collection;
    private CollectionCatalog _catalog;
    private CollectionScreen _screen;
    private ScreenNavigator _navigator;
    private CollectionEntryDefinition _fox, _owl, _ghost;

    [SetUp]
    public void SetUp()
    {
        _collection = new FakeCollection();
        _fox   = Entry("fox");
        _owl   = Entry("owl");
        _ghost = Entry("ghost");
        _ghost.hidden = true;
        _catalog = Catalog(_fox, _owl, _ghost);

        var canvas = _scene.Canvas();
        _navigator = _scene.Node("navigator").AddComponent<ScreenNavigator>();

        var go = _scene.Node("collection", canvas);
        go.SetActive(false);
        _screen         = go.AddComponent<CollectionScreen>();
        _screen.content = (RectTransform)_scene.Node("content", go.transform).transform;
        _screen.card    = Card();
        _screen.owned   = _scene.Text(go.transform, "owned");
        _screen.total   = _scene.Text(go.transform, "total");
    }

    [TearDown] public void TearDown() => _scene.Clear();

    private CollectionEntryDefinition Entry(string id)
    {
        var entry = _scene.Make<CollectionEntryDefinition>();
        entry.entryId     = id;
        entry.title       = "The " + id;
        entry.description = "About the " + id;
        entry.icon        = _scene.Sprite();
        return entry;
    }

    private CollectionCatalog Catalog(params CollectionEntryDefinition[] entries)
    {
        var catalog = _scene.Make<CollectionCatalog>();
        var json = new CatalogData { entries = entries };
        JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(json), catalog);
        return catalog;
    }

    [Serializable] private class CatalogData { public CollectionEntryDefinition[] entries; }

    private CollectionCard Card()
    {
        var go = _scene.Node("card");
        go.SetActive(false);
        var card = go.AddComponent<CollectionCard>();
        card.button   = _scene.Button(go.transform);
        card.title    = _scene.Text(go.transform, "title");
        card.how      = _scene.Text(go.transform, "how");
        card.state    = _scene.Text(go.transform, "state");
        card.icon     = _scene.Image(go.transform, "icon");
        var bar  = _scene.Node("bar", go.transform);
        var fill = _scene.Node("fill", bar.transform);
        card.progress = bar.AddComponent<UiProgressBar>();
        card.progress.fill = (RectTransform)fill.transform;
        return card;
    }

    private List<CollectionCard> Cards()
    {
        var cards = new List<CollectionCard>();
        foreach (Transform child in _screen.content)
            if (child.gameObject.activeSelf) cards.Add(child.GetComponent<CollectionCard>());
        return cards;
    }

    [Test]
    public void The_Lock_Marks_Only_What_Is_Not_Owned()
    {
        _screen.card.lockMark = _scene.Node("lock", _screen.card.transform);
        _collection.Discover("fox");

        _screen.Bind(_catalog, _collection);

        var cards = _screen.content.GetComponentsInChildren<CollectionCard>();
        Assert.IsFalse(cards[0].lockMark.activeSelf);
        Assert.IsTrue(cards[1].lockMark.activeSelf);
    }

    [Test]
    public void One_Card_Per_Catalog_Entry_In_Order()
    {
        _screen.Bind(_catalog, _collection);

        var cards = Cards();
        Assert.AreEqual(3, cards.Count);
        Assert.AreEqual("The fox", cards[0].title.text);
        Assert.AreEqual("About the fox", cards[0].how.text);
        Assert.AreSame(_fox.icon, cards[0].icon.sprite);
        Assert.AreEqual("The owl", cards[1].title.text);
        Assert.IsFalse(cards[0].state.gameObject.activeSelf);
        Assert.IsFalse(cards[0].progress.gameObject.activeSelf);
    }

    [Test]
    public void Discovering_Updates_The_Card_In_Place()
    {
        _screen.Bind(_catalog, _collection);
        _navigator.Push(_screen);
        var before = Cards();
        Assert.AreEqual("0 of 3", _screen.owned.text);

        _collection.Discover(_ghost);

        CollectionAssert.AreEqual(before, Cards());
        Assert.AreEqual("The ghost", before[2].title.text);
        Assert.AreEqual(Color.white, before[2].icon.color);
        Assert.AreEqual("1 of 3", _screen.owned.text);
        Assert.AreEqual("1/3", _screen.total.text);
    }

    [Test]
    public void Hidden_Entry_Does_Not_Reveal_Its_Title()
    {
        _screen.Bind(_catalog, _collection);

        var card = Cards()[2];
        Assert.AreEqual("?", card.title.text);
        Assert.IsFalse(card.how.gameObject.activeSelf);
        Assert.AreNotEqual(Color.white, card.icon.color);
    }

    [Test]
    public void Binding_Twice_Does_Not_Duplicate()
    {
        _screen.Bind(_catalog, _collection);
        _screen.Bind(_catalog, _collection);
        Assert.AreEqual(3, Cards().Count);

        var other = new FakeCollection();
        _screen.Bind(Catalog(_owl), other);
        Assert.AreEqual(1, Cards().Count);
        Assert.AreEqual("The owl", Cards()[0].title.text);

        _collection.Discover(_owl);
        Assert.AreEqual("0 of 1", _screen.owned.text, "the old service is let go");
    }

    [Test]
    public void A_Card_Tells_Which_Entry_Was_Picked()
    {
        var picked = new List<CollectionEntryDefinition>();
        _screen.Selected += picked.Add;
        _screen.Bind(_catalog, _collection);
        _screen.Bind(_catalog, _collection);

        Cards()[1].button.onClick.Invoke();

        CollectionAssert.AreEqual(new[] { _owl }, picked);
    }

    [Test]
    public void A_Provider_Of_The_Game_Fills_The_Card()
    {
        _screen.Bind(_catalog, _collection, new Provider());

        var card = Cards()[0];
        Assert.AreEqual("T fox", card.title.text);
        Assert.AreEqual("Win", card.how.text);
        Assert.AreEqual("2/4", card.state.text);
        Assert.IsTrue(card.progress.gameObject.activeSelf);
        Assert.AreEqual(.5f, card.progress.fill.anchorMax.x, .001f);
    }
}
