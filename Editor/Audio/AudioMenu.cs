using UnityEditor;
using UnityEngine;

namespace ErccDev.Foundation.Audio.Editor
{
    /// <summary>Audio menu items: add the manager to the scene, validate the sound groups.</summary>
    public static class AudioMenu
    {
        private const string UndoName = "Create Audio Manager";

        [MenuItem("GameObject/ErccDev/Audio/Audio Manager", false, 10)]
        private static void MenuAudioManager(MenuCommand command)
        {
            // A GameObject menu item runs once per selected object.
            if (command.context == null || command.context == Selection.activeObject) CreateAudioManager();
        }

        /// <summary>Adds a DefaultAudioManager at the scene root, or selects the manager the scene already has, whatever its class.</summary>
        public static AudioManagerBase CreateAudioManager()
        {
            var manager = Object.FindAnyObjectByType<AudioManagerBase>(FindObjectsInactive.Include);
            if (manager == null)
            {
                var go = new GameObject("AudioManager");
                manager = go.AddComponent<DefaultAudioManager>();
                Undo.RegisterCreatedObjectUndo(go, UndoName);
            }
            Selection.activeGameObject = manager.gameObject;
            return manager;
        }

        /// <summary>Logs a warning per duplicate id, empty id and missing clip in every SoundGroup. Returns how many there are.</summary>
        [MenuItem("ErccDev/Audio/Validate Sound Groups")]
        public static int ValidateSoundGroups()
        {
            int problems = 0;
            foreach (var group in SoundIdIndex.LoadGroups())
                foreach (var problem in SoundGroupValidator.FindProblems(group))
                { problems++; Debug.LogWarning($"[Audio] {group.name}: {problem}", group); }

            Debug.Log(problems == 0 ? "[Audio] Validation passed: no problems in the sound groups." : $"[Audio] Validation found {problems} problem(s).");
            return problems;
        }
    }
}
