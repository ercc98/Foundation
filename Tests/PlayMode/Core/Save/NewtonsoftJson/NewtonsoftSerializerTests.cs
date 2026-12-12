using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Save;
using ErccDev.Foundation.Core.Save.NewtonsoftJson;

public class NewtonsoftSerializerTests
{
    private enum Difficulty { Easy, Hard }

    [Serializable] private class Plain { public string name; public int score; public float speed; public Difficulty difficulty; public List<int> list; public Vector3 position; public Color color; public Color32 tint; public Nested nested; }
    [Serializable] private class Nested { public bool on; }

    private class Inventory { public Dictionary<string, List<int>> slots = new(); public HashSet<string> tags = new(); }
    private class Holder    { public Inventory inventory = new(); }
    private class Defaults  { public List<int> list = new() { 1, 2 }; }

    private class BaseFields { [SerializeField] private int hidden; public int Hidden { get => hidden; set => hidden = value; } }

    private class Fields : BaseFields
    {
        [SerializeField] private string secret;
        private int                     notSaved;
        [NonSerialized] public int      skipped;
        public readonly int             fixedValue = 1;
        public const int                Constant   = 2;
        public static int               Shared     = 3;
        public int                      open;
        public Action                   callback;
        public Transform                target;

        public string Secret   { get => secret;   set => secret   = value; }
        public int    NotSaved { get => notSaved; set => notSaved = value; }
        public int    Auto     { get; set; }
    }

    private abstract class Item        { public string id; }
    private class          Sword : Item { public int damage; }
    private class          Potion : Item { public int heal; }
    private class          Bomb : Item { }
    private class          Bag         { public List<Item> items = new(); }

    private readonly ISaveSerializer _serializer = new NewtonsoftSaveSerializer();

    private T RoundTrip<T>(T value) => _serializer.Deserialize<T>(_serializer.Serialize(value, false));

    // ---------- Collections ----------

    [Test] public void Dictionary_With_String_Keys() => CollectionAssert.AreEquivalent(new Dictionary<string, int> { ["a"] = 1, ["b"] = 2 }, RoundTrip(new Dictionary<string, int> { ["a"] = 1, ["b"] = 2 }));
    [Test] public void Dictionary_With_Int_Keys()    => CollectionAssert.AreEquivalent(new Dictionary<int, string> { [1] = "a" }, RoundTrip(new Dictionary<int, string> { [1] = "a" }));
    [Test] public void HashSet()                     => CollectionAssert.AreEquivalent(new[] { "x", "y" }, RoundTrip(new HashSet<string> { "x", "y" }));
    [Test] public void Primitives_At_The_Root()      { Assert.AreEqual(5, RoundTrip(5)); Assert.AreEqual("2026-01-01T00:00:00", RoundTrip("2026-01-01T00:00:00")); }

    [Test]
    public void A_Nested_Class_With_A_Dictionary_Of_Lists()
    {
        var holder = new Holder();
        holder.inventory.slots["bag"] = new List<int> { 1, 2, 3 };
        holder.inventory.tags.Add("rare");

        var loaded = RoundTrip(holder);

        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, loaded.inventory.slots["bag"]);
        CollectionAssert.Contains(loaded.inventory.tags, "rare");
    }

    [Test]
    public void A_List_With_Default_Items_Is_Replaced_Not_Appended_To()
        => CollectionAssert.AreEqual(new[] { 7 }, RoundTrip(new Defaults { list = new List<int> { 7 } }).list);

    // ---------- Field rules ----------

    [Test]
    public void Saves_The_Same_Fields_As_JsonUtility()
    {
        var go   = new GameObject("target");
        var data = new Fields { Secret = "s", Hidden = 9, NotSaved = 1, skipped = 1, open = 4, Auto = 5, callback = () => { }, target = go.transform };

        string json = _serializer.Serialize(data, false);
        UnityEngine.Object.DestroyImmediate(go);

        Assert.AreEqual("{\"hidden\":9,\"secret\":\"s\",\"open\":4}", json);
        var loaded = _serializer.Deserialize<Fields>(json);
        Assert.AreEqual("s", loaded.Secret);
        Assert.AreEqual(9, loaded.Hidden);
        Assert.AreEqual(4, loaded.open);
    }

    private class UnityCollections
    {
        public Transform[]                           array;
        public List<Transform>                       list;
        public List<Transform[]>                     nested;
        public Dictionary<string, ScriptableObject>  byId;
        public List<Action>                          callbacks;
        public List<Vector3>                         points;
    }

    [Test]
    public void Collections_Of_Unity_Objects_Or_Delegates_Are_Skipped()
    {
        var go   = new GameObject("target");
        var t    = go.transform;
        var data = new UnityCollections
        {
            array = new[] { t }, list = new List<Transform> { t }, nested = new List<Transform[]> { new[] { t } },
            byId  = new Dictionary<string, ScriptableObject> { ["a"] = null },
            callbacks = new List<Action> { () => { } }, points = new List<Vector3> { Vector3.up }
        };

        string json;
        try     { json = _serializer.Serialize(data, false); }
        finally { UnityEngine.Object.DestroyImmediate(go); }

        Assert.AreEqual("{\"points\":[{\"x\":0.0,\"y\":1.0,\"z\":0.0}]}", json);
        CollectionAssert.AreEqual(data.points, _serializer.Deserialize<UnityCollections>(json).points);
    }

    [Test] public void Vector3_Round_Trip()    => Assert.AreEqual(new Vector3(1.5f, -2, 3), RoundTrip(new Vector3(1.5f, -2, 3)));
    [Test] public void Quaternion_Round_Trip() => Assert.AreEqual(new Quaternion(0.1f, 0.2f, 0.3f, 0.9f), RoundTrip(new Quaternion(0.1f, 0.2f, 0.3f, 0.9f)));
    [Test] public void Color_Round_Trip()      => Assert.AreEqual(new Color(0.1f, 0.2f, 0.3f, 0.4f), RoundTrip(new Color(0.1f, 0.2f, 0.3f, 0.4f)));
    [Test] public void Color32_Round_Trip()    => Assert.AreEqual((Color)new Color32(1, 2, 3, 4), (Color)RoundTrip(new Color32(1, 2, 3, 4)));

    [Test]
    public void Unity_Types_Without_Public_Fields_Throw_Instead_Of_Saving_Nothing()
    {
        Assert.Throws<JsonSerializationException>(() => _serializer.Serialize(new Rect(1, 2, 3, 4), false));
        Assert.Throws<JsonSerializationException>(() => _serializer.Serialize(new Bounds(), false));
        Assert.Throws<JsonSerializationException>(() => _serializer.Serialize(new Vector2Int(1, 2), false));
        Assert.Throws<JsonSerializationException>(() => _serializer.Serialize(AnimationCurve.Linear(0, 0, 1, 1), false));
        Assert.Throws<JsonSerializationException>(() => _serializer.Serialize(new Gradient(), false));
    }

    // ---------- Files written by the default serializer ----------

    [Test]
    public void Reads_A_Plain_Class_Written_By_JsonUtility()
    {
        var data = new Plain { name = "n", score = 3, speed = 1.5f, difficulty = Difficulty.Hard, list = new List<int> { 1, 2 }, position = Vector3.up, color = Color.red, tint = new Color32(1, 2, 3, 4), nested = new Nested { on = true } };

        var loaded = _serializer.Deserialize<Plain>(JsonUtility.ToJson(data, true));

        Assert.AreEqual(JsonUtility.ToJson(data), JsonUtility.ToJson(loaded));
        Assert.AreEqual(JsonUtility.ToJson(data), _serializer.Serialize(data, false), "JsonUtility can read it back too.");
    }

    [Test]
    public void Reads_Root_Values_Written_By_The_Default_Serializer()
    {
        var old = new JsonUtilitySaveSerializer();
        Assert.AreEqual(5, _serializer.Deserialize<int>(old.Serialize(5, true)));
        Assert.AreEqual("text", _serializer.Deserialize<string>(old.Serialize("text", false)));
        Assert.AreEqual(Difficulty.Hard, _serializer.Deserialize<Difficulty>(old.Serialize(Difficulty.Hard, false)));
        CollectionAssert.AreEqual(new[] { 1, 2 }, _serializer.Deserialize<List<int>>(old.Serialize(new List<int> { 1, 2 }, false)));
    }

    // ---------- Polymorphism ----------

    [Test]
    public void A_List_Of_A_Base_Type_Keeps_The_Concrete_Types()
    {
        var serializer = new NewtonsoftSaveSerializer(typeof(Sword), typeof(Potion));
        var bag        = new Bag { items = { new Sword { id = "s", damage = 5 }, new Potion { id = "p", heal = 3 } } };

        string json = serializer.Serialize(bag, false);
        var loaded  = serializer.Deserialize<Bag>(json);

        StringAssert.Contains($"\"$type\":\"{typeof(Sword).FullName}\"", json);
        StringAssert.DoesNotContain(typeof(Sword).Assembly.GetName().Name, json, "Only the type name is written, not its assembly.");
        Assert.AreEqual(5, ((Sword)loaded.items[0]).damage);
        Assert.AreEqual(3, ((Potion)loaded.items[1]).heal);
    }

    [Test]
    public void Unknown_Types_Throw_On_Write_And_On_Read()
    {
        var serializer = new NewtonsoftSaveSerializer(typeof(Sword));
        Assert.Throws<JsonSerializationException>(() => serializer.Serialize(new Bag { items = { new Bomb() } }, false));
        Assert.Throws<JsonSerializationException>(() => serializer.Deserialize<Bag>($"{{\"items\":[{{\"$type\":\"{typeof(Bomb).FullName}\"}}]}}"));
    }

    [Test]
    public void A_File_With_An_Unknown_Type_Is_Unreadable()
    {
        string dir = Path.Combine(Application.persistentDataPath, "test_" + Guid.NewGuid().ToString("N"));
        try
        {
            var service = new JsonFileSaveService(new SaveFileStorage(dir), new NewtonsoftSaveSerializer(typeof(Sword)));
            service.Storage.Write("bag.json", "{\"items\":[{\"$type\":\"System.IO.FileInfo\"}]}");

            LogAssert.Expect(LogType.Warning, new Regex("Could not read"));
            Assert.IsFalse(service.TryLoadObject("bag.json", out Bag bag));
            Assert.IsNull(bag);
        }
        finally { Directory.Delete(dir, true); }
    }

    // ---------- Isolation and bad input ----------

    [Test]
    public void Global_Json_Settings_Do_Not_Change_The_Save_Format()
    {
        var previous = JsonConvert.DefaultSettings;
        try
        {
            JsonConvert.DefaultSettings = () => new JsonSerializerSettings { Formatting = Formatting.Indented, TypeNameHandling = TypeNameHandling.All, DefaultValueHandling = DefaultValueHandling.Ignore };
            Assert.AreEqual("{\"on\":false}", new NewtonsoftSaveSerializer().Serialize(new Nested(), false));
        }
        finally { JsonConvert.DefaultSettings = previous; }
    }

    [TestCase("")]
    [TestCase("{ not json")]
    [TestCase("{\"on\":true} trailing")]
    public void Bad_Text_Throws(string json) => Assert.Catch<JsonException>(() => _serializer.Deserialize<Nested>(json));
}
