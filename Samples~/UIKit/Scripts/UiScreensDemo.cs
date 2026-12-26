using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ErccDev.Foundation.Core.Collection;
using ErccDev.Foundation.Core.Notifications;
using ErccDev.Foundation.Core.Pause;
using ErccDev.Foundation.UI.Screens;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.Samples.UiKitSample
{
    /// <summary>
    /// The ready screens of one family on one <see cref="ScreenNavigator"/>: home, modes with a pretend wallet,
    /// results, pause, settings and a collection. A run is skipped: playing a mode goes straight to its results.
    /// The Language button of Settings picks the curtain and More changes the look. A family has its own prefabs, so the
    /// scene holds one of these per family: past its last look, More hands over to the next one. Coins, unlocked modes,
    /// found entries and the curtain are kept per family.
    /// </summary>
    public class UiScreensDemo : MonoBehaviour
    {
        [SerializeField] private UiThemeProvider provider;
        [SerializeField] private UiTheme[] looks;
        [SerializeField] private UiCurtain[] curtains;
        [SerializeField] private ScreenNavigator navigator;
        [SerializeField] private UiPopup popup;
        [Tooltip("The screens of the next family, shown after the last look of this one.")]
        [SerializeField] private UiScreensDemo next;

        [Header("Screens")]
        [SerializeField] private UiScreen home;
        [SerializeField] private UiScreen settings;
        [SerializeField] private PauseScreen pause;
        [SerializeField] private ResultScreen results;
        [SerializeField] private CollectionScreen collection;
        [SerializeField] private ModeScreen modes;

        [Header("Buttons")]
        [SerializeField] private UiButton play;
        [SerializeField] private UiButton pauseGame, openCollection, homeSettings;
        [SerializeField] private UiButton settingsBack, curtainChoice, lookChoice;
        [SerializeField] private UiButton collectionBack, collectionContext;
        [SerializeField] private UiButton modesBack, modesSettings;

        [Header("Data")]
        [SerializeField] private CollectionCatalog catalog;
        [SerializeField] private int coins = 500;

        private readonly PauseService _pause = new();
        private readonly FakeCollection _owned = new();
        private readonly List<ModeInfo> _modes = new();
        private UiCurtain _curtain;
        private int _look, _choice;
        private bool _changing;

        private void Start()
        {
            pause.Bind(_pause, navigator);
            modes.Bind(navigator);

            _owned.Catalog = catalog;
            for (int i = 0; i < catalog.Count; i += 2) _owned.Discover(catalog.Entries[i].entryId);
            collection.Bind(catalog, _owned);

            play.onClick.AddListener(() => navigator.Push(modes));
            pauseGame.onClick.AddListener(() => _pause.Pause());
            openCollection.onClick.AddListener(() => navigator.Push(collection));
            homeSettings.onClick.AddListener(() => navigator.Push(settings));
            modesSettings.onClick.AddListener(() => navigator.Push(settings));
            settingsBack.onClick.AddListener(() => navigator.Back());
            collectionBack.onClick.AddListener(() => navigator.Back());
            modesBack.onClick.AddListener(() => navigator.Back());
            collectionContext.onClick.AddListener(() => Say("Den", "Nothing to place yet."));
            curtainChoice.onClick.AddListener(NextCurtain);
            lookChoice.onClick.AddListener(NextLook);

            pause.onRestart.AddListener(() => Behind(ShowResults));
            pause.onLeave.AddListener(() => Behind(() => navigator.Reset(home)));
            results.onReplay.AddListener(() => Behind(ShowResults));
            results.onMenu.AddListener(() => Behind(() => navigator.Reset(home)));
            results.onContext.AddListener(() => Say("Den", "Nothing to place yet."));

            modes.Played += _ => Behind(ShowResults);
            modes.UnlockRequested += Unlock;

            _modes.Add(new ModeInfo { id = "classic", title = "Classic",   text = "Run as far as you can",      state = ModeState.Open });
            _modes.Add(new ModeInfo { id = "night",   title = "Night run", text = "Little light, double coins", state = ModeState.Purchasable, cost = 300, how = "Buy it with coins" });
            _modes.Add(new ModeInfo { id = "storm",   title = "Storm",     text = "The wind pushes you back",   state = ModeState.Locked, how = "Reach 1000 m" });
            modes.Show(_modes);

            Caption(curtainChoice, $"Curtain: {curtains[_choice].name}");
        }

        // ---------- Screens ----------

        private void ShowResults()
        {
            results.Show(new ResultData
            {
                title       = "New record!",
                stars       = 2,
                rule        = "One star for each record you beat",
                rewardTitle = "You earned a well!",
                rewardText  = "You ran 500 m.",
                stats       = new[]
                {
                    new ResultStat { label = "Distance", value = 512f,  format = "{0:0} m", note = "New best!", isBest = true },
                    new ResultStat { label = "Coins",    value = 132f,  note = "Best 140" },
                    new ResultStat { label = "Score",    value = 1832f, note = "New best!", isBest = true }
                }
            });
            navigator.Reset(home);
            navigator.Push(results);
        }

        private void Unlock(string id)
        {
            int at = _modes.FindIndex(mode => mode.id == id);
            if (at < 0) return;

            var mode = _modes[at];
            if (coins < mode.cost)
            {
                Say(mode.title, "Not enough coins.");
                return;
            }

            coins     -= mode.cost;
            mode.state = ModeState.Open;
            mode.how   = null;
            _modes[at] = mode;
            modes.Set(mode);
            Say(mode.title, $"Unlocked. {coins} coins left.");
        }

        private static void Say(string title, string message) => NotificationService.Notify(title, message);

        // ---------- Curtain and look ----------

        // What SceneLoader with a CurtainSceneLoader does around a scene, here around a change of screen.
        private void Behind(Action change)
        {
            if (_changing) return;
            _changing = true;
            Block(true);

            if (_curtain) Destroy(_curtain.gameObject);
            _curtain = Instantiate(curtains[_choice]);
            _curtain.GetComponent<UiThemeProvider>().Theme = looks[_look];

            var touch = Pointer.current != null ? Pointer.current.position.ReadValue() : new Vector2(Screen.width, Screen.height) / 2f;
            _curtain.Cover(touch, () =>
            {
                change();
                _curtain.Open(() =>
                {
                    Destroy(_curtain.gameObject);
                    _changing = false;
                    Block(false);
                });
            });
        }

        // No touch and no key reaches the screens under the curtain.
        private void Block(bool on)
        {
            navigator.GetComponent<GraphicRaycaster>().enabled = !on;
            navigator.enabled = !on;
            if (on && EventSystem.current && !EventSystem.current.alreadySelecting) EventSystem.current.SetSelectedGameObject(null);
        }

        private void NextCurtain()
        {
            _choice = (_choice + 1) % curtains.Length;
            Caption(curtainChoice, $"Curtain: {curtains[_choice].name}");
            Behind(() => { });
        }

        private void NextLook()
        {
            _look          = (_look + 1) % looks.Length;
            provider.Theme = looks[_look];
            if (_look > 0 || !next) return;

            _pause.Resume();
            navigator.Reset(home);
            next.Open();
            gameObject.SetActive(false);
        }

        // Where the player was: the More button of Settings.
        private void Open()
        {
            gameObject.SetActive(true);
            navigator.Reset(home);
            navigator.Push(settings);
        }

        private static void Caption(UiButton button, string text) => button.GetComponentInChildren<TMP_Text>(true).text = text;

        // ---------- Pretend progress ----------

        private sealed class FakeCollection : ICollectionService
        {
            private readonly HashSet<string> _found = new();

            public CollectionCatalog Catalog;

            public event Action<CollectionEntryDefinition> OnDiscovered;

            public int   DiscoveredCount => _found.Count;
            public int   TotalCount      => Catalog.Count;
            public float Completion01    => TotalCount > 0 ? (float)DiscoveredCount / TotalCount : 0f;

            public bool IsDiscovered(string entryId) => _found.Contains(entryId);

            public bool Discover(string entryId)
            {
                if (!_found.Add(entryId)) return false;

                OnDiscovered?.Invoke(Catalog.Get(entryId));
                return true;
            }
        }
    }
}
