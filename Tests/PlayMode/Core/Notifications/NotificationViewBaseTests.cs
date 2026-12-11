using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Core.Events;
using ErccDev.Foundation.Core.Notifications;

public class NotificationViewBaseTests
{
    private class TestView : NotificationViewBase
    {
        public readonly List<string> Shown = new();
        protected override void Show(NotificationData data) => Shown.Add(data.Title);
    }

    private class TestManager : NotificationManagerBase
    {
        protected override void Awake() { }
    }

    private GameObject _viewGo, _mgrGo, _busGo;

    [SetUp]
    public void SetUp()
    {
        _busGo = new GameObject("eventbus");
        _busGo.AddComponent<EventBus>();
        NotificationService.ClearDefault(NotificationService.Default);   // start from the null object
    }

    [TearDown]
    public void TearDown()
    {
        if (_viewGo) Object.DestroyImmediate(_viewGo);
        if (_mgrGo)  Object.DestroyImmediate(_mgrGo);
        if (_busGo)  Object.DestroyImmediate(_busGo);
        NotificationService.ClearDefault(NotificationService.Default);
    }

    [Test]
    public void View_Enabled_Before_Manager_Still_Receives_Notifications()
    {
        _viewGo = new GameObject("view");
        var view = _viewGo.AddComponent<TestView>();   // binds to the null object

        _mgrGo = new GameObject("mgr");
        _mgrGo.AddComponent<TestManager>();            // registers as default after the view

        NotificationService.Notify("late", duration: 0f);

        Assert.AreEqual(new[] { "late" }, view.Shown.ToArray());
    }

    [Test]
    public void View_Rebinds_To_Null_Object_When_Manager_Disables_Without_Leaking()
    {
        _mgrGo = new GameObject("mgr");
        var mgr = _mgrGo.AddComponent<TestManager>();
        _viewGo = new GameObject("view");
        var view = _viewGo.AddComponent<TestView>();

        mgr.enabled = false;
        mgr.Notify(new NotificationData("direct", duration: 0f));   // the view must have unsubscribed from the old manager
        NotificationService.Notify("nobody", duration: 0f);         // null object re-broadcasts to the view

        Assert.AreEqual(new[] { "nobody" }, view.Shown.ToArray());
    }

    [Test]
    public void Disabled_View_Stops_Listening()
    {
        _viewGo = new GameObject("view");
        var view = _viewGo.AddComponent<TestView>();
        view.enabled = false;

        NotificationService.Notify("ignored", duration: 0f);

        Assert.IsEmpty(view.Shown);
    }
}
