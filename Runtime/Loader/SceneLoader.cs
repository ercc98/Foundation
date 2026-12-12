using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace ErccDev.Foundation.Loader
{
    /// <summary>
    /// Reusable scene loader supporting both SceneManager and Addressables.
    /// One-per-project singleton; survives scene loads.
    /// </summary>
    public class SceneLoader : MonoBehaviour, ISceneLoader, ISceneLoadEvents
    {
        public static SceneLoader Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        // Track Addressables scene handles so we can unload by reference or key safely
        private readonly Dictionary<string, AsyncOperationHandle<SceneInstance>> _addressableHandles = new();
        private AssetReference _lastLoadedAddressableScene;

        /// <summary>True while a load/reload is in progress; further load requests are ignored until it finishes.</summary>
        public bool IsLoading { get; protected set; }

        // ---------- ISceneLoadEvents ----------
        public event Action        LoadStarted;
        public event Action<float> Progress;
        public event Action        LoadCompleted;

        private void NotifyStarted()          => Raise(LoadStarted);
        private void NotifyProgress(float p)  => Raise(Progress, Mathf.Clamp01(p));
        private void NotifyCompleted()        => Raise(LoadCompleted);

        // Each subscriber runs on its own: one that throws is logged and the rest (a loading screen's LoadCompleted) still get called.
        private static void Raise(Action evt)
        {
            if (evt == null) return;
            foreach (Action handler in evt.GetInvocationList())
            {
                try { handler(); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        private static void Raise<T>(Action<T> evt, T arg)
        {
            if (evt == null) return;
            foreach (Action<T> handler in evt.GetInvocationList())
            {
                try { handler(arg); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        protected virtual void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        // ---------- Public API ----------
        public virtual void LoadSceneAsync(string sceneName, bool additive = false)
            => StartCoroutine(LoadSceneCoroutine(sceneName, additive));

        public virtual void LoadSceneAsync(AssetReference sceneAssetReference, bool additive = false)
            => StartCoroutine(LoadSceneCoroutine(sceneAssetReference, additive));

        public virtual void UnloadSceneAsync(string sceneName)
            => StartCoroutine(UnloadSceneCoroutine(sceneName));

        public virtual void UnloadSceneAsync(AssetReference sceneAssetReference)
            => StartCoroutine(UnloadSceneCoroutine(sceneAssetReference));

        public virtual bool IsThisScene(string sceneName)
            => SceneManager.GetActiveScene().name == sceneName;

        public virtual void ReloadActiveSceneAsync()
            => StartCoroutine(ReloadActiveSceneCoroutine());

        public virtual bool IsSceneLoaded(string sceneName)
        {
            var scene = SceneManager.GetSceneByName(sceneName);
            return scene.IsValid() && scene.isLoaded;
        }

        // ---------- Coroutines ----------
        protected virtual IEnumerator LoadSceneCoroutine(string sceneName, bool additive = false)
        {
            if (IsLoading) { Debug.LogWarning($"[SceneLoader] Load of '{sceneName}' ignored: another load is in progress."); yield break; }
            IsLoading = true;
            NotifyStarted();
            try
            {
                _lastLoadedAddressableScene = null;
                if (!additive) _addressableHandles.Clear();   // Single replaces every scene: tracked handles are stale

                AsyncOperation op = SceneManager.LoadSceneAsync(
                    sceneName,
                    additive ? LoadSceneMode.Additive : LoadSceneMode.Single
                );
                while (op != null && !op.isDone) { NotifyProgress(op.progress / 0.9f); yield return null; }   // AsyncOperation stalls at 0.9 until activation
                NotifyProgress(1f);
            }
            finally { IsLoading = false; NotifyCompleted(); }
        }

        protected virtual IEnumerator LoadSceneCoroutine(AssetReference sceneAssetReference, bool additive = false)
        {
            if (IsLoading) { Debug.LogWarning($"[SceneLoader] Load of '{sceneAssetReference.RuntimeKey}' ignored: another load is in progress."); yield break; }
            IsLoading = true;
            NotifyStarted();
            try
            {
                _lastLoadedAddressableScene = sceneAssetReference;
                if (!additive) _addressableHandles.Clear();   // Single replaces every scene: tracked handles are stale

                var handle = sceneAssetReference.LoadSceneAsync(
                    additive ? LoadSceneMode.Additive : LoadSceneMode.Single,
                    activateOnLoad: true
                );

                // Use RuntimeKey as dictionary key (string)
                string key = sceneAssetReference.RuntimeKey.ToString();
                _addressableHandles[key] = handle;

                while (!handle.IsDone) { NotifyProgress(handle.PercentComplete); yield return null; }
                NotifyProgress(1f);
            }
            finally { IsLoading = false; NotifyCompleted(); }
        }

        protected virtual IEnumerator UnloadSceneCoroutine(string sceneName)
        {
            // If a non-addressable scene with this name is loaded, unload it
            var scene = SceneManager.GetSceneByName(sceneName);
            if (scene.isLoaded)
            {
                AsyncOperation op = SceneManager.UnloadSceneAsync(sceneName);
                while (op != null && !op.isDone) yield return null;   // null: last loaded scene can't be unloaded
                yield break;
            }

            // Fallback: if we tracked an addressable with this key/name, unload via Addressables
            if (_addressableHandles.TryGetValue(sceneName, out var handleByName))
            {
                var unloadHandle = Addressables.UnloadSceneAsync(handleByName, true);
                while (!unloadHandle.IsDone) yield return null;
                _addressableHandles.Remove(sceneName);
            }
        }

        protected virtual IEnumerator UnloadSceneCoroutine(AssetReference sceneAssetReference)
        {
            string key = sceneAssetReference.RuntimeKey.ToString();
            if (_addressableHandles.TryGetValue(key, out var handle))
            {
                var unloadHandle = Addressables.UnloadSceneAsync(handle, true);
                while (!unloadHandle.IsDone) yield return null;
                _addressableHandles.Remove(key);
            }
        }

        protected virtual IEnumerator ReloadActiveSceneCoroutine()
        {
            // Prefer the last loaded mechanism (addressable vs build scene).
            if (_lastLoadedAddressableScene != null)
            {
                yield return ReloadSceneCoroutine(_lastLoadedAddressableScene);
                yield break;
            }

            // Fallback: reload active by name (build scene workflow)
            var active = SceneManager.GetActiveScene();
            yield return ReloadSceneCoroutine(active.name);
        }

        protected virtual IEnumerator ReloadSceneCoroutine(string sceneName)
        {
            if (IsLoading) { Debug.LogWarning($"[SceneLoader] Load of '{sceneName}' ignored: another load is in progress."); yield break; }
            IsLoading = true;
            NotifyStarted();
            try
            {
                // A Single load replaces every loaded scene (the reloaded one included): no unload needed.
                _addressableHandles.Clear();
                var load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
                while (load != null && !load.isDone) { NotifyProgress(load.progress / 0.9f); yield return null; }
                NotifyProgress(1f);
            }
            finally { IsLoading = false; NotifyCompleted(); }
        }

        protected virtual IEnumerator ReloadSceneCoroutine(AssetReference sceneAssetReference)
        {
            if (IsLoading) { Debug.LogWarning($"[SceneLoader] Load of '{sceneAssetReference.RuntimeKey}' ignored: another load is in progress."); yield break; }
            IsLoading = true;
            NotifyStarted();
            try
            {
                // If we have a handle tracked for this reference, unload first
                string key = sceneAssetReference.RuntimeKey.ToString();
                if (_addressableHandles.TryGetValue(key, out var handle))
                {
                    var unloadHandle = Addressables.UnloadSceneAsync(handle, true);
                    while (!unloadHandle.IsDone) yield return null;
                    _addressableHandles.Remove(key);
                }

                // Then load again (Single: any other tracked handle is stale)
                _addressableHandles.Clear();
                var loadHandle = sceneAssetReference.LoadSceneAsync(LoadSceneMode.Single, activateOnLoad: true);
                _addressableHandles[key] = loadHandle;

                while (!loadHandle.IsDone) { NotifyProgress(loadHandle.PercentComplete); yield return null; }
                NotifyProgress(1f);
            }
            finally { IsLoading = false; NotifyCompleted(); }
        }
    }
}
