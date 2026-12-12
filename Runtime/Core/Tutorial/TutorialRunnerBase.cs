using System;
using System.Collections.Generic;
using UnityEngine;
using ErccDev.Foundation.Core.Save;

namespace ErccDev.Foundation.Core.Tutorial
{
    /// <summary>
    /// Generic step runner: plays a sequence of TutorialStep assets (condition + UI), advancing on its own
    /// as each condition completes. No mover or arrow — that stays in TutorialManagerBase.
    /// Skipping honors <c>TutorialStep.skippable</c>. Optional: autoStart, and persistence (set a save key
    /// and a finished or skipped tutorial won't start again).
    /// </summary>
    public class TutorialRunnerBase : MonoBehaviour, ITutorialManager, ITutorialManagerConfig
    {
        [Header("Setup")]
        [SerializeField] protected List<TutorialStep> steps = new();
        [SerializeField] protected MonoBehaviour uiProvider;            // optional ITutorialStepUI

        [Header("Flow")]
        [SerializeField] protected bool   autoStart = false;
        [Tooltip("Save file name for the 'already seen' flag. Empty = no persistence.")]
        [SerializeField] protected string saveKey;

        protected int          currentIndex;
        protected TutorialStep currentStep;
        protected ITutorialStepUI ui;
        protected ITutorialContext Context { get; private set; }

        public bool         IsRunning   => currentStep != null;
        public TutorialStep CurrentStep => currentStep;
        /// <summary>True while a step is active and it allows skipping.</summary>
        public bool         CanSkip     => currentStep != null && currentStep.skippable;
        public event Action OnTutorialEnded;

        // ---------- Lifecycle ----------

        protected virtual void OnValidate()
        {
#if UNITY_EDITOR
            WiringCheck.Implements<ITutorialStepUI>(this, uiProvider, nameof(uiProvider));
#endif
        }

        protected virtual void Awake()
        {
            ui = uiProvider as ITutorialStepUI;
            Context ??= new TutorialContext();   // empty fallback so conditions never see a null context before SetContext
        }

        protected virtual void Start()
        {
            if (autoStart) StartTutorial();
        }

        protected virtual void Update()
        {
            if (currentStep != null && currentStep.IsCompleted())
                Advance(skipped: false);
        }

        protected virtual void OnDestroy() => currentStep?.Cleanup();   // release the condition's listeners

        // ---------- ITutorialManager ----------

        public virtual void SetContext(ITutorialContext ctx) => Context = ctx;

        public virtual void StartTutorial()
        {
            if (IsRunning || steps == null || steps.Count == 0 || IsPersistedCompleted()) return;
            currentIndex = 0;
            StartStep();
        }

        /// <summary>Skips the current step (ignored when it isn't skippable) and moves on.</summary>
        public virtual void NextStep()
        {
            if (CanSkip) Advance(skipped: true);
        }

        /// <summary>Ends the whole tutorial (ignored when the current step isn't skippable).</summary>
        public virtual void SkipTutorial()
        {
            if (!CanSkip) return;
            TutorialEvents.StepSkipped(currentStep);
            currentStep.Cleanup();
            ui?.Hide();
            EndTutorial();
        }

        // ---------- Flow ----------

        protected virtual void StartStep()
        {
            while (currentIndex < steps.Count && steps[currentIndex] == null) currentIndex++;   // unassigned slots are skipped
            if (currentIndex >= steps.Count) { EndTutorial(); return; }

            currentStep = steps[currentIndex];
            currentStep.Initialize(Context);
            ui?.Show(currentStep);
        }

        private void Advance(bool skipped)
        {
            if (skipped) TutorialEvents.StepSkipped(currentStep);
            currentStep.Cleanup();
            ui?.Hide();

            currentIndex++;
            if (currentIndex >= steps.Count) EndTutorial();
            else StartStep();
        }

        protected virtual void EndTutorial()
        {
            currentStep = null;
            PersistCompleted();
            OnTutorialEnded?.Invoke();
        }

        // ---------- Persistence ----------

        protected virtual bool IsPersistedCompleted()
            => !string.IsNullOrEmpty(saveKey) && SaveService.TryLoadObject<TutorialProgress>(saveKey, out var data) && data is { completed: true };

        protected virtual void PersistCompleted()
        {
            if (!string.IsNullOrEmpty(saveKey)) SaveService.SaveObject(new TutorialProgress { completed = true }, saveKey);
        }
    }
}
