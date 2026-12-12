using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ErccDev.Foundation.Core.Events;
using ErccDev.Foundation.Core.Save;
using ErccDev.Foundation.Core.Services;
using ErccDev.Foundation.Core.Rewards;

namespace ErccDev.Foundation.Core.Achievements
{
    /// <summary>
    /// Generic achievement engine: tracks progress, unlocks, persists, and grants rewards.
    /// All game content lives in the AchievementDefinition / Condition / Reward assets — this
    /// base only orchestrates them. Subclass to add custom popups, analytics, etc.
    ///
    /// Call Evaluate() when something relevant happens (or subscribe it to your gameplay
    /// EventBus events) rather than polling every frame - or enable autoEvaluate and let
    /// conditions that implement IProgressNotifier trigger it. Conditions that implement
    /// IPersistentCondition get their running progress saved by achievement id.
    /// </summary>
    public class AchievementManagerBase : MonoBehaviour, IAchievementService
    {
        [Header("Setup")]
        [SerializeField] protected List<AchievementDefinition> achievements = new();
        [SerializeField] protected MonoBehaviour contextProvider;          // optional IServiceContext
        [SerializeField] protected string saveFileName = "achievements";

        [Header("Behavior")]
        [Tooltip("Evaluate automatically whenever a condition reports progress (IProgressNotifier). Off = call Evaluate() yourself.")]
        [SerializeField] protected bool autoEvaluate = false;

        [Tooltip("Min seconds between saves of partial condition progress (0 = on every change). Unlocks, pause, focus loss and destroy always flush.")]
        [SerializeField, Min(0f)] protected float saveInterval = 5f;

        protected readonly HashSet<string> _unlocked = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _conditionStates = new(StringComparer.Ordinal);   // achievement id -> persisted state
        private readonly List<IProgressNotifier> _notifiers = new();
        private bool  _evaluating, _reevaluate;
        private Coroutine _flushRoutine;
        private bool  _dirty;
        private float _lastSave = float.NegativeInfinity;
        protected IServiceContext Context { get; private set; }

        public event Action<AchievementDefinition> OnUnlocked;

        // ---------- Lifecycle ----------

        protected virtual void OnValidate()
        {
#if UNITY_EDITOR
            WiringCheck.Implements<IServiceContext>(this, contextProvider, nameof(contextProvider));
            foreach (var id in AchievementDefinition.FindDuplicateIds(achievements))
                Debug.LogWarning($"[{GetType().Name}] Duplicate achievement id '{id}'.", this);
#endif
        }

        protected virtual void Awake()
        {
            Context = contextProvider as IServiceContext;
            LoadProgress();

            foreach (var a in achievements)
                if (a != null && !IsUnlocked(a.achievementId))
                    a.Initialize(Context);

            RestoreConditionStates();
            CaptureConditionStates();   // baseline: only later changes count as dirty
            if (autoEvaluate) SubscribeNotifiers();
        }

        protected virtual void OnDestroy()
        {
            foreach (var n in _notifiers) n.ProgressChanged -= OnConditionProgress;
            _notifiers.Clear();

            FlushProgress();   // progress made since the last save

            foreach (var a in achievements)
                a?.Cleanup();
        }

        // ---------- IAchievementService ----------

        public bool IsUnlocked(string achievementId)
            => achievementId != null && _unlocked.Contains(achievementId);

        public float GetProgress01(string achievementId)
        {
            if (IsUnlocked(achievementId)) return 1f;
            var def = Find(achievementId);
            return def != null ? def.Progress01 : 0f;
        }

        public virtual void Evaluate()
        {
            for (int i = 0; i < achievements.Count; i++)
            {
                var a = achievements[i];
                if (a == null || IsUnlocked(a.achievementId)) continue;
                if (a.IsCompleted()) Unlock(a);
            }

            _dirty |= CaptureConditionStates();
            if (!_dirty) return;

            float wait = saveInterval - (Time.unscaledTime - _lastSave);
            if (wait <= 0f) FlushProgress();                                           // debounced partial progress
            else if (_flushRoutine == null && isActiveAndEnabled) _flushRoutine = StartCoroutine(FlushAfter(wait));   // no later trigger needed
        }

        protected virtual void OnApplicationPause(bool paused) { if (paused) FlushProgress(); }
        protected virtual void OnApplicationFocus(bool focus)  { if (!focus) FlushProgress(); }

        private IEnumerator FlushAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            _flushRoutine = null;
            FlushProgress();
        }

        /// <summary>Saves now if partial progress is pending.</summary>
        protected void FlushProgress()
        {
            _dirty |= CaptureConditionStates();
            if (_dirty) SaveProgress();
        }

        // ---------- Unlock / rewards ----------

        protected virtual void Unlock(AchievementDefinition def)
        {
            if (def == null || !_unlocked.Add(def.achievementId)) return;

            def.Cleanup();
            if (def.condition is IProgressNotifier n && _notifiers.Remove(n))
                n.ProgressChanged -= OnConditionProgress;   // earned: stop listening to it
            GrantRewards(def);
            SaveProgress();

            OnUnlocked?.Invoke(def);
            EventBus.Trigger(FoundationEvents.AchievementUnlocked, new() { [FoundationEvents.PayloadId] = def.achievementId });
        }

        protected virtual void GrantRewards(AchievementDefinition def)
        {
            if (def.rewards == null) return;
            foreach (var r in def.rewards)
                r?.Grant(Context);
        }

        // ---------- Persistence ----------

        protected virtual void LoadProgress()
        {
            if (SaveService.TryLoadObject<AchievementProgress>(saveFileName, out var data) && data?.unlockedIds != null)
                foreach (var id in data.unlockedIds)
                    _unlocked.Add(id);

            if (data?.conditionStates != null)
                foreach (var s in data.conditionStates)
                    if (s != null && s.achievementId != null) _conditionStates[s.achievementId] = s.state;
        }

        protected virtual void SaveProgress()
        {
            CaptureConditionStates();
            _dirty    = false;
            _lastSave = Time.unscaledTime;

            var data = new AchievementProgress { unlockedIds = new List<string>(_unlocked) };
            foreach (var kv in _conditionStates)
                if (Find(kv.Key) != null && !IsUnlocked(kv.Key))   // drop states of achievements removed from the list
                    data.conditionStates.Add(new AchievementProgress.ConditionState { achievementId = kv.Key, state = kv.Value });

            SaveService.SaveObject(data, saveFileName);
        }

        // ---------- Persistent conditions ----------

        /// <summary>Hands the saved state back to each locked persistent condition (after Initialize, which resets it).</summary>
        protected virtual void RestoreConditionStates()
        {
            foreach (var a in achievements)
                if (a != null && !IsUnlocked(a.achievementId) &&
                    a.condition is IPersistentCondition pc &&
                    _conditionStates.TryGetValue(a.achievementId, out var state))
                    pc.LoadState(state);
        }

        /// <summary>Snapshots the state of every locked persistent condition; true when anything changed since the last snapshot.</summary>
        protected virtual bool CaptureConditionStates()
        {
            bool changed = false;
            foreach (var a in achievements)
            {
                if (a == null || a.achievementId == null) continue;

                if (IsUnlocked(a.achievementId))
                {
                    changed |= _conditionStates.Remove(a.achievementId);   // earned: its running state is moot
                    continue;
                }

                if (a.condition is not IPersistentCondition pc) continue;
                string state = pc.SaveState();
                if (_conditionStates.TryGetValue(a.achievementId, out var old) && old == state) continue;
                _conditionStates[a.achievementId] = state;
                changed = true;
            }
            return changed;
        }

        // ---------- Auto evaluate ----------

        private void SubscribeNotifiers()
        {
            foreach (var a in achievements)
                if (a != null && !IsUnlocked(a.achievementId) && a.condition is IProgressNotifier n)
                {
                    n.ProgressChanged += OnConditionProgress;
                    _notifiers.Add(n);
                }
        }

        private void OnConditionProgress()
        {
            if (_evaluating) { _reevaluate = true; return; }   // raised mid-Evaluate (e.g. by a reward): no nesting, run once more after
            _evaluating = true;
            try
            {
                do { _reevaluate = false; Evaluate(); }
                while (_reevaluate);
            }
            finally { _evaluating = false; _reevaluate = false; }
        }

        // ---------- Helpers ----------

        protected AchievementDefinition Find(string id)
        {
            for (int i = 0; i < achievements.Count; i++)
                if (achievements[i] != null && achievements[i].achievementId == id)
                    return achievements[i];
            return null;
        }
    }
}
