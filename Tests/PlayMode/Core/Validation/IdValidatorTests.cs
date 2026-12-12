using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Achievements;
using ErccDev.Foundation.Core.Collection;
using ErccDev.Foundation.Core.Validation;

public class IdValidatorTests
{
    private readonly List<Object> _made = new();

    [TearDown]
    public void TearDown() { foreach (var o in _made) if (o) Object.DestroyImmediate(o); _made.Clear(); }

    private T Make<T>() where T : ScriptableObject { var o = ScriptableObject.CreateInstance<T>(); _made.Add(o); return o; }

    private CollectionEntryDefinition Entry(string id) { var e = Make<CollectionEntryDefinition>(); e.entryId = id; return e; }
    private AchievementDefinition     Ach(string id)   { var a = Make<AchievementDefinition>();     a.achievementId = id; return a; }

    [Test]
    public void Unique_Ids_Have_No_Duplicates() => CollectionAssert.IsEmpty(IdValidator.FindDuplicates(new[] { "a", "b", "c" }));

    [Test]
    public void Repeated_Id_Is_Reported_Once()
        => CollectionAssert.AreEqual(new[] { "a" }, IdValidator.FindDuplicates(new[] { "a", "b", "a", "a" }));

    [Test]
    public void Ids_Are_Case_Sensitive() => CollectionAssert.IsEmpty(IdValidator.FindDuplicates(new[] { "a", "A" }));

    [Test]
    public void Null_And_Empty_Ids_Are_Ignored() => CollectionAssert.IsEmpty(IdValidator.FindDuplicates(new[] { null, "", null, "" }));

    [Test]
    public void Null_Input_Is_Safe()
    {
        CollectionAssert.IsEmpty(IdValidator.FindDuplicates((IEnumerable<string>)null));
        CollectionAssert.IsEmpty(AchievementDefinition.FindDuplicateIds(null));
    }

    [Test]
    public void Catalog_Duplicate_Entry_Ids_Are_Found()
    {
        var catalog = Make<CollectionCatalog>();
        var list = new List<CollectionEntryDefinition> { Entry("x"), Entry("y"), Entry("x"), null };
        typeof(CollectionCatalog).GetField("entries", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(catalog, list);

        CollectionAssert.AreEqual(new[] { "x" }, catalog.FindDuplicateIds());
    }

    [Test]
    public void Achievement_Duplicate_Ids_Are_Found()
        => CollectionAssert.AreEqual(new[] { "win" }, AchievementDefinition.FindDuplicateIds(new[] { Ach("win"), Ach("lose"), Ach("win"), null }));

    // ---------- OnValidate warnings ----------
    private static void Validate(object target)
    {
        var m = target.GetType().GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.IsNotNull(m, "OnValidate should exist.");
        m.Invoke(target, null);
    }

    [Test]
    public void Catalog_OnValidate_Warns_On_Duplicate()
    {
        var catalog = Make<CollectionCatalog>();
        typeof(CollectionCatalog).GetField("entries", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(catalog, new List<CollectionEntryDefinition> { Entry("x"), Entry("x") });

        LogAssert.Expect(LogType.Warning, new Regex("Duplicate entry id 'x'"));
        Validate(catalog);
    }

    [Test]
    public void Catalog_OnValidate_Is_Quiet_When_Unique()
    {
        var catalog = Make<CollectionCatalog>();
        typeof(CollectionCatalog).GetField("entries", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(catalog, new List<CollectionEntryDefinition> { Entry("x"), Entry("y") });

        Validate(catalog);   // an unexpected warning would not fail, so assert nothing was logged
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void AchievementManager_OnValidate_Warns_On_Duplicate()
    {
        var go  = new GameObject("ach");
        var mgr = go.AddComponent<AchievementManagerBase>();
        try
        {
            typeof(AchievementManagerBase).GetField("achievements", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(mgr, new List<AchievementDefinition> { Ach("a"), Ach("a") });

            LogAssert.Expect(LogType.Warning, new Regex("Duplicate achievement id 'a'"));
            Validate(mgr);
        }
        finally { Object.DestroyImmediate(go); }
    }
}
