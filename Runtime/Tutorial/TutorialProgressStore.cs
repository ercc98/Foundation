using ErccDev.Foundation.Core.Save;

namespace ErccDev.Foundation.Core.Tutorial
{
    /// <summary>
    /// Reads and writes a tutorial's saved progress by save key, without a runner (menus, "replay tutorial" buttons).
    /// An empty key means no persistence: it loads the defaults and saves nothing.
    /// </summary>
    public static class TutorialProgressStore
    {
        /// <summary>The saved progress, or a fresh one. Never null.</summary>
        public static TutorialProgress Load(string saveKey)
            => !string.IsNullOrEmpty(saveKey) && SaveService.TryLoadObject<TutorialProgress>(saveKey, out var progress) && progress != null
                ? progress
                : new TutorialProgress();

        public static void Save(string saveKey, TutorialProgress progress)
        {
            if (!string.IsNullOrEmpty(saveKey)) SaveService.SaveObject(progress, saveKey);
        }

        public static bool IsCompleted(string saveKey) => Load(saveKey).completed;

        /// <summary>Forgets the progress. Saves a fresh one instead of deleting, so it works with any ISaveService.</summary>
        public static void Reset(string saveKey) => Save(saveKey, new TutorialProgress());
    }
}
