using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ErccDev.Foundation.Core.Notifications;
using ErccDev.Foundation.UI.Screens;

public class UiToastViewTests
{
    private readonly ScreenTestScene _scene = new();
    private NotificationManagerBase _manager;
    private UiToastView _view;

    [SetUp]
    public void SetUp()
    {
        _manager = _scene.Track(new GameObject("notifications")).AddComponent<NotificationManagerBase>();

        var go = _scene.Node("toast", _scene.Canvas());
        go.SetActive(false);
        _view = go.AddComponent<UiToastView>();
        var panel = _scene.Image(go.transform, "panel");
        _view.panel   = panel.gameObject;
        _view.title   = _scene.Text(panel.transform, "title");
        _view.message = _scene.Text(panel.transform, "message");
        _view.icon    = _scene.Image(panel.transform, "icon");
        go.SetActive(true);
    }

    [TearDown] public void TearDown() => _scene.Clear();

    private void Notify(string title, string message = null, Sprite icon = null, float duration = .2f)
        => _manager.Notify(new NotificationData(title, message, icon, NotificationCategory.Info, duration));

    [UnityTest]
    public IEnumerator Shows_And_Hides_With_The_Duration()
    {
        Assert.IsFalse(_view.panel.activeSelf);
        var icon = _scene.Sprite();

        Notify("Title", "Message", icon);

        Assert.IsTrue(_view.panel.activeSelf);
        Assert.AreEqual("Title", _view.title.text);
        Assert.AreEqual("Message", _view.message.text);
        Assert.AreSame(icon, _view.icon.sprite);

        yield return new WaitForSeconds(.4f);
        Assert.IsFalse(_view.panel.activeSelf);
    }

    [UnityTest]
    public IEnumerator Next_Toast_Replaces_The_Current_One()
    {
        Notify("First", "Message", _scene.Sprite(), .1f);
        Notify("Second", duration: .5f);

        yield return new WaitForSeconds(.25f);

        Assert.IsTrue(_view.panel.activeSelf);
        Assert.AreEqual("Second", _view.title.text);
        Assert.IsFalse(_view.message.gameObject.activeSelf);
        Assert.IsFalse(_view.icon.gameObject.activeSelf);
    }

    [UnityTest]
    public IEnumerator Stays_While_The_Game_Is_Paused()
    {
        float scale = Time.timeScale;
        Time.timeScale = 0f;
        try
        {
            Notify("Title", duration: .05f);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.IsTrue(_view.panel.activeSelf);
        }
        finally { Time.timeScale = scale; }
    }

    [Test]
    public void Disabling_The_View_Hides_The_Toast()
    {
        Notify("Title");

        _view.enabled = false;

        Assert.IsFalse(_view.panel.activeSelf);
    }

    [Test]
    public void Blocks_No_Raycasts()
    {
        Notify("Title");

        var group = _view.GetComponent<CanvasGroup>();
        Assert.IsFalse(group.blocksRaycasts);
        Assert.IsFalse(group.interactable);
        Canvas.ForceUpdateCanvases();
        var image = _view.panel.GetComponent<Graphic>();
        Assert.IsFalse(image.Raycast(RectTransformUtility.WorldToScreenPoint(null, image.transform.position), null));
    }
}
