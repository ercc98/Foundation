using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Save;

public class JsonUtilitySerializerTests
{
    private enum Difficulty { Easy, Normal, Hard }

    [Serializable] private class Data { public string name = "a"; public List<int> list = new() { 1, 2 }; public Vector3 position = Vector3.up; }

    private readonly ISaveSerializer _serializer = new JsonUtilitySaveSerializer();

    private T RoundTrip<T>(T value) => _serializer.Deserialize<T>(_serializer.Serialize(value, false));

    [Test] public void Int_Round_Trip()    => Assert.AreEqual(5, RoundTrip(5));
    [Test] public void Bool_Round_Trip()   => Assert.IsTrue(RoundTrip(true));
    [Test] public void Float_Round_Trip()  => Assert.AreEqual(0.1f, RoundTrip(0.1f));
    [Test] public void Long_Round_Trip()   => Assert.AreEqual(long.MaxValue, RoundTrip(long.MaxValue));
    [Test] public void String_Round_Trip() => Assert.AreEqual("a \"quoted\" Zoë", RoundTrip("a \"quoted\" Zoë"));
    [Test] public void Enum_Round_Trip()   => Assert.AreEqual(Difficulty.Hard, RoundTrip(Difficulty.Hard));
    [Test] public void List_Round_Trip()   => CollectionAssert.AreEqual(new[] { 1, 2, 3 }, RoundTrip(new List<int> { 1, 2, 3 }));
    [Test] public void Array_Round_Trip()  => CollectionAssert.AreEqual(new[] { 1, 2, 3 }, RoundTrip(new[] { 1, 2, 3 }));
    [Test] public void Struct_Round_Trip() => Assert.AreEqual(Vector3.one, RoundTrip(Vector3.one));

    [TestCase(true)]
    [TestCase(false)]
    public void A_Serializable_Class_Is_Written_Exactly_As_JsonUtility_Does(bool pretty)
        => Assert.AreEqual(JsonUtility.ToJson(new Data(), pretty), _serializer.Serialize(new Data(), pretty));

    [Test]
    public void An_Old_Empty_Object_Gives_The_Default()
    {
        Assert.AreEqual(0, _serializer.Deserialize<int>("{}"));
        Assert.IsTrue(string.IsNullOrEmpty(_serializer.Deserialize<string>("{}")));
    }

    [Test]
    public void A_Type_JsonUtility_Cannot_Save_Warns()
    {
        LogAssert.Expect(LogType.Warning, new Regex("cannot save a Dictionary"));
        Assert.AreEqual("{}", _serializer.Serialize(new Dictionary<string, int> { ["a"] = 1 }, false));
        _serializer.Serialize(new Data(), false);
        _serializer.Serialize<object>(new Data(), false);
        LogAssert.NoUnexpectedReceived();
    }

    [Test] public void Empty_Text_Is_Not_A_Value() => Assert.Throws<FormatException>(() => _serializer.Deserialize<int>(""));
    [Test] public void Invalid_Json_Throws()       => Assert.Catch(() => _serializer.Deserialize<int>("{ not json"));
}
