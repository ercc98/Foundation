using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.Core.Save;

namespace ErccDev.Foundation.Samples.SaveSlotsSample
{
    /// <summary>A slot menu and a coin counter. The counter does not know about slots: it only uses SaveStore.</summary>
    public class SaveSlotsDemo : MonoBehaviour
    {
        private const string CoinsKey = "coins";

        [Header("Menu")]
        [SerializeField] private GameObject menu;
        [SerializeField] private Button[]   slotButtons;

        [Header("Game")]
        [SerializeField] private GameObject game;
        [SerializeField] private Text       coinsLabel;
        [SerializeField] private Text       statusLabel;
        [SerializeField] private Button     addButton;
        [SerializeField] private Button     saveButton;
        [SerializeField] private Button     deleteButton;
        [SerializeField] private Button     backButton;

        private void Awake()
        {
            for (int i = 0; i < slotButtons.Length; i++)
            {
                int number = i + 1;
                slotButtons[i].onClick.AddListener(() => Play(number));
            }
            addButton.onClick.AddListener(AddCoin);
            saveButton.onClick.AddListener(Save);
            deleteButton.onClick.AddListener(Delete);
            backButton.onClick.AddListener(Back);
        }

        private void OnEnable()  => SaveService.WriteFailed += ShowError;
        private void OnDisable() => SaveService.WriteFailed -= ShowError;

        private void Start() => ShowMenu();

        // ---------- Menu ----------

        private void ShowMenu()
        {
            menu.SetActive(true);
            game.SetActive(false);

            var slots = new Dictionary<string, SaveSlotInfo>();
            foreach (var slot in SaveSlots.List()) slots[slot.Id] = slot;

            for (int i = 0; i < slotButtons.Length; i++)
            {
                var label = slotButtons[i].GetComponentInChildren<Text>();
                label.text = slots.TryGetValue(IdOf(i + 1), out var slot)
                    ? $"{slot.Title}\n{slot.SavedAtUtc.ToLocalTime():g}   {slot.PlayTime:hh\\:mm\\:ss}"
                    : $"Slot {i + 1}\nEmpty";
            }
        }

        private void Play(int number)
        {
            SaveSlots.Select(IdOf(number), $"Slot {number}");
            menu.SetActive(false);
            game.SetActive(true);
            statusLabel.text = "";
            ShowCoins();
        }

        // ---------- Game ----------

        private void AddCoin()
        {
            SaveStore.Set(CoinsKey, SaveStore.Get(CoinsKey, 0) + 1);   // in memory: written by Save, on pause and on quit
            ShowCoins();
        }

        private async void Save()
        {
            statusLabel.text = "Saving...";
            try                 { await SaveStore.FlushAsync(); }
            catch (Exception)   { return; }   // WriteFailed shows it
            if (this) statusLabel.text = "Saved";
        }

        private void Delete()
        {
            string id = SaveSlots.Current;
            SaveSlots.Deselect();   // the selected slot cannot be deleted
            SaveSlots.Delete(id);
            ShowMenu();
        }

        private void Back()
        {
            SaveSlots.Deselect();   // also writes what is pending
            ShowMenu();
        }

        private void ShowCoins() => coinsLabel.text = $"Coins: {SaveStore.Get(CoinsKey, 0)}";

        private void ShowError(string file, Exception error) => statusLabel.text = $"Could not save: {error.Message}";

        private static string IdOf(int number) => $"slot{number}";
    }
}
