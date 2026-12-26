using NUnit.Framework;
using ErccDev.Foundation.Core.Pause;
using ErccDev.Foundation.UI.Screens;
using ErccDev.Foundation.UI.UGUI;

public class PauseScreenTests
{
    private readonly ScreenTestScene _scene = new();
    private PauseService _pause;
    private ScreenNavigator _navigator;
    private UiScreen _run, _settings;
    private PauseScreen _screen;
    private UiPopup _popup;
    private int _restarts, _leaves;

    [SetUp]
    public void SetUp()
    {
        _restarts = _leaves = 0;
        _pause     = new PauseService();
        var canvas = _scene.Canvas();
        _navigator = _scene.Node("navigator").AddComponent<ScreenNavigator>();
        _run       = _scene.Node("run", canvas).AddComponent<UiScreen>();
        _settings  = _scene.Node("settings", canvas).AddComponent<UiScreen>();
        _settings.gameObject.SetActive(false);
        _navigator.Push(_run);

        var popup = _scene.Node("popup", canvas);
        popup.SetActive(false);
        _popup       = popup.AddComponent<UiPopup>();
        _popup.title = _scene.Text(popup.transform);
        _popup.left  = _scene.Button(popup.transform);
        _popup.right = _scene.Button(popup.transform);

        var go = _scene.Node("pause", canvas);
        go.SetActive(false);
        _screen         = go.AddComponent<PauseScreen>();
        _screen.resume  = _scene.Button(go.transform);
        _screen.restart = _scene.Button(go.transform);
        _screen.leave   = _scene.Button(go.transform);
        _screen.popup   = _popup;
        _screen.onRestart.AddListener(() => _restarts++);
        _screen.onLeave.AddListener(() => _leaves++);
        _screen.Bind(_pause, _navigator);
    }

    [TearDown] public void TearDown() => _scene.Clear();

    [Test]
    public void Opens_And_Closes_With_The_Service()
    {
        _pause.Pause();
        Assert.AreSame(_screen, _navigator.Current);
        Assert.IsTrue(_screen.gameObject.activeSelf);

        _pause.Resume();
        Assert.AreSame(_run, _navigator.Current);
        Assert.AreEqual(1, _navigator.Depth);
    }

    [Test]
    public void Bound_While_Paused_It_Opens_At_Once()
    {
        _pause.Pause();
        _pause.Resume();
        var service = new PauseService();
        service.Pause();

        _screen.Bind(service, _navigator);

        Assert.AreSame(_screen, _navigator.Current);
        _pause.Pause();
        service.Resume();
        Assert.AreSame(_run, _navigator.Current, "the old service is let go");
    }

    [Test]
    public void Opened_By_Navigation_It_Pauses_The_Game()
    {
        _navigator.Push(_screen);

        Assert.IsTrue(_pause.IsPaused);
    }

    [Test]
    public void Back_Resumes()
    {
        _pause.Pause();

        _navigator.Back();

        Assert.IsFalse(_pause.IsPaused);
        Assert.AreSame(_run, _navigator.Current);
    }

    [Test]
    public void The_Resume_Button_Resumes()
    {
        _pause.Pause();

        _screen.resume.onClick.Invoke();

        Assert.IsFalse(_pause.IsPaused);
        Assert.AreSame(_run, _navigator.Current);
    }

    [Test]
    public void Leave_Needs_Confirmation()
    {
        _pause.Pause();

        _screen.leave.onClick.Invoke();
        Assert.AreSame(_popup, _navigator.Current);
        Assert.AreEqual(0, _leaves);

        _popup.right.onClick.Invoke();   // keep playing
        Assert.AreSame(_screen, _navigator.Current);
        Assert.AreEqual(0, _leaves);
        Assert.IsTrue(_pause.IsPaused);

        _screen.leave.onClick.Invoke();
        _popup.left.onClick.Invoke();
        Assert.AreEqual(1, _leaves);
        Assert.IsFalse(_pause.IsPaused);
        Assert.AreSame(_run, _navigator.Current);
    }

    [Test]
    public void Restart_Needs_Confirmation()
    {
        _pause.Pause();

        _screen.restart.onClick.Invoke();
        _navigator.Back();   // dismissed
        Assert.AreEqual(0, _restarts);

        _screen.restart.onClick.Invoke();
        _popup.left.onClick.Invoke();
        Assert.AreEqual(1, _restarts);
        Assert.AreEqual(0, _leaves);
    }

    [Test]
    public void Resume_From_Code_Closes_Popup_And_Settings_Too()
    {
        _pause.Pause();
        _screen.leave.onClick.Invoke();
        _pause.Resume();
        Assert.AreSame(_run, _navigator.Current);
        Assert.AreEqual(1, _navigator.Depth);
        Assert.AreEqual(0, _leaves);

        _pause.Pause();
        _navigator.Push(_settings);   // not an overlay: it hides the pause screen
        _pause.Resume();
        Assert.AreSame(_run, _navigator.Current);
        Assert.AreEqual(1, _navigator.Depth);
        Assert.IsFalse(_pause.IsPaused, "showing the pause screen again must not pause again");
    }

    [Test]
    public void A_Pause_Raised_While_Closing_Can_Still_Be_Resumed()
    {
        _pause.Pause();
        bool again = true;
        _navigator.Changed += top =>
        {
            if (top != _run || !again) return;
            again = false;
            _pause.Pause();
        };

        _pause.Resume();
        Assert.AreSame(_screen, _navigator.Current);

        _pause.Resume();
        Assert.AreSame(_run, _navigator.Current);
    }

    [Test]
    public void A_Listener_That_Throws_While_Closing_Does_Not_Leave_It_Stuck()
    {
        _pause.Pause();
        bool fail = true;
        _navigator.Changed += _ =>
        {
            if (!fail) return;
            fail = false;
            throw new System.InvalidOperationException();
        };
        Assert.Throws<System.InvalidOperationException>(() => _pause.Resume());

        _pause.Pause();
        _pause.Resume();

        Assert.AreSame(_run, _navigator.Current);
    }

    [Test]
    public void A_Listener_That_Resumes_At_Once_Wins()
    {
        var service = new PauseService();
        service.Changed += (paused, _) => { if (paused) service.Resume(); };
        _screen.Bind(service, _navigator);

        service.Pause();

        Assert.IsFalse(service.IsPaused);
        Assert.AreSame(_run, _navigator.Current);
    }

    [Test]
    public void Resume_Without_A_Binding_Does_Not_Throw()
    {
        var go = _scene.Node("unbound", _run.transform.parent);
        go.SetActive(false);
        var screen = go.AddComponent<PauseScreen>();
        _navigator.Push(screen);

        Assert.DoesNotThrow(screen.Resume);
    }

    [Test]
    public void Back_From_Settings_Returns_To_The_Pause_Screen()
    {
        _pause.Pause();
        _navigator.Push(_settings);

        _navigator.Back();

        Assert.AreSame(_screen, _navigator.Current);
        Assert.IsTrue(_pause.IsPaused);
    }
}
