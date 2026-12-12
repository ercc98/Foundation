using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ErccDev.Foundation.Core.Save;
using ErccDev.Foundation.Core.Services;

namespace ErccDev.Foundation.Core.Tutorial
{
    /// <summary>
    /// Generic step runner: plays a sequence of TutorialStep assets (condition + UI), advancing on its own
    /// as each condition completes. Skipping honors <c>TutorialStep.skippable</c>. Optional: autoStart,
    /// persistence (set a save key and a finished or skipped tutorial won't start again), a mover object
    /// shown while it runs, disabling the GameObject after the end, and trigger-gated stepping
    /// (<c>stepsWaitForNextStep</c>: each step starts on <c>NextStep()</c>, e.g. from a trigger zone; NextStep is ignored while a step is active).
    /// </summary>
    public class TutorialRunnerBase : MonoBehaviour, ITutorialManager, ITutorialManagerConfig
    {
        [Header("Setup")]
        [SerializeField] protected List<TutorialStep> steps = new();
        [SerializeField] protected MonoBehaviour uiProvider;            // optional ITutorialStepUI

        [Header("Flow")]
        [SerializeField] protected bool   autoStart = false;
        [Tooltip("Off: steps follow each other automatically. On: StartTutorial starts nothing and every step begins on NextStep() (trigger zones).")]
        [SerializeField] protected bool   stepsWaitForNextStep = false;
        [Tooltip("Optional object (arrow, mover...) activated while the tutorial runs and deactivated after it ends.")]
        [SerializeField] protected GameObject tutorialMover;
        [Tooltip("Disable this GameObject after the tutorial ends.")]
        [SerializeField] protected bool   disableOnEnd = false;
        [Tooltip("Seconds between the end and the mover/GameObject being disabled.")]
        [SerializeField] protected float  endDisableDelay = 6f;
        [Tooltip("Save file name for the 'already seen' flag. Empty = no persistence.")]
        [SerializeField] protected string saveKey;

        protected int          currentIndex;
        protected TutorialStep currentStep;
        protected ITutorialStepUI ui;
        private bool _awaitingNext;   // stepsWaitForNextStep: between steps, waiting for NextStep()
        private Coroutine _endRoutine;
        protected IServiceContext Context { get; private set; }

        /// <summary>True while a step is active; with stepsWaitForNextStep also between steps, when <see cref="CurrentStep"/> is null.</summary>
        public bool         IsRunning   => currentStep != null || _awaitingNext;
        public TutorialStep CurrentStep => currentStep;
        /// <summary>True when <see cref="SkipTutorial"/> would end the tutorial: a skippable step is active, or (stepsWaitForNextStep) it is waiting between steps.</summary>
        public bool         CanSkip     => _awaitingNext || (currentStep != null && currentStep.skippable);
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
            Context ??= new ServiceContext();   // empty fallback so conditions never see a null context before SetContext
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

        public virtual void SetContext(IServiceContext ctx) => Context = ctx;

        public virtual void StartTutorial()
        {
            if (IsRunning || steps == null || steps.Count == 0 || IsPersistedCompleted()) return;
            CancelEndDisable();
            if (tutorialMover) tutorialMover.SetActive(true);
            currentIndex = 0;
            if (stepsWaitForNextStep) _awaitingNext = true;
            else StartStep();
        }

        /// <summary>Skips the current step (ignored when it isn't skippable) and moves on. With stepsWaitForNextStep it only starts the next step (and does nothing while a step is active).</summary>
        public virtual void NextStep()
        {
            if (_awaitingNext) { _awaitingNext = false; StartStep(); return; }
            if (stepsWaitForNextStep) return;   // gated: a trigger re-entering mid-step must not skip it (use SkipTutorial)
            if (CanSkip) Advance(skipped: true);
        }

        /// <summary>Ends the whole tutorial (ignored when the current step isn't skippable; always allowed while waiting between steps).</summary>
        public virtual void SkipTutorial()
        {
            if (!CanSkip) return;
            if (currentStep != null)   // null while waiting between steps: nothing to clean up
            {
                TutorialEvents.StepSkipped(currentStep);
                currentStep.Cleanup();
                ui?.Hide();
            }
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
            else if (stepsWaitForNextStep) { currentStep = null; _awaitingNext = true; }   // only reached by completion: gated NextStep never skips
            else StartStep();
        }

        protected virtual void EndTutorial()
        {
            currentStep = null;
            _awaitingNext = false;
            PersistCompleted();
            bool cleanup = tutorialMover || disableOnEnd;
            if (cleanup && isActiveAndEnabled && endDisableDelay > 0f) _endRoutine = StartCoroutine(DisableRoutine());   // scheduled first, so a listener restarting the tutorial can cancel it
            OnTutorialEnded?.Invoke();
            if (cleanup && _endRoutine == null && !IsRunning) ApplyEndDisable();   // immediate case: after the listeners, unless one restarted the run
        }

        private IEnumerator DisableRoutine()
        {
            yield return new WaitForSeconds(endDisableDelay);
            _endRoutine = null;
            ApplyEndDisable();
        }

        private void CancelEndDisable()
        {
            if (_endRoutine == null) return;
            StopCoroutine(_endRoutine);
            _endRoutine = null;
        }

        protected virtual void OnDisable()
        {
            if (_endRoutine == null) return;   // disabled before the delay ran out: don't leave the mover active
            CancelEndDisable();
            if (tutorialMover) tutorialMover.SetActive(false);
        }

        private void ApplyEndDisable()
        {
            if (tutorialMover) tutorialMover.SetActive(false);
            if (disableOnEnd) gameObject.SetActive(false);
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
