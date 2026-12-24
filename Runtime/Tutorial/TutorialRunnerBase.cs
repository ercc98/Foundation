using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ErccDev.Foundation.Core.Services;

namespace ErccDev.Foundation.Core.Tutorial
{
    /// <summary>
    /// Generic step runner: plays a sequence of TutorialStep assets (condition + UI), advancing on its own
    /// as each condition completes. Skipping honors <c>TutorialStep.skippable</c>. Optional: autoStart,
    /// persistence (set a save key and a finished or skipped tutorial won't start again; it can also resume an unfinished one), a mover object
    /// shown while it runs, disabling the GameObject after the end, runtime copies of the conditions, and trigger-gated stepping
    /// (<c>stepsWaitForNextStep</c>: each step starts on <c>NextStep()</c>, e.g. from a trigger zone; NextStep is ignored while a step is active).
    /// </summary>
    public class TutorialRunnerBase : MonoBehaviour, ITutorialManager, ITutorialManagerConfig, ITutorialEvents
    {
        [Header("Setup")]
        [SerializeField] protected List<TutorialStep> steps = new();
        [SerializeField] protected MonoBehaviour uiProvider;            // optional ITutorialStepUI
        [Tooltip("Id sent with the EventBus events. Empty = the save key.")]
        [SerializeField] protected string tutorialId;

        [Header("Flow")]
        [SerializeField] protected bool   autoStart = false;
        [Tooltip("Off: steps follow each other automatically. On: StartTutorial starts nothing and every step begins on NextStep() (trigger zones).")]
        [SerializeField] protected bool   stepsWaitForNextStep = false;
        [Tooltip("Run each step on a runtime copy of its condition, so runners sharing a condition asset don't share its state. Recommended on.")]
        [SerializeField] protected bool   cloneConditions = false;
        [Tooltip("With a save key: an unfinished tutorial continues from the step after the last one completed or skipped.")]
        [SerializeField] protected bool   resumeFromSavedStep = false;
        [Tooltip("Optional object (arrow, mover...) activated while the tutorial runs and deactivated after it ends.")]
        [SerializeField] protected GameObject tutorialMover;
        [Tooltip("Disable this GameObject after the tutorial ends.")]
        [SerializeField] protected bool   disableOnEnd = false;
        [Tooltip("Seconds between the end and the mover/GameObject being disabled.")]
        [SerializeField] protected float  endDisableDelay = 6f;
        [Tooltip("Save file name for the progress (already seen, and the step to resume from). Empty = no persistence.")]
        [SerializeField] protected string saveKey;

        protected int          currentIndex;
        protected TutorialStep currentStep;
        protected ITutorialStepUI ui;
        private bool _awaitingNext;   // stepsWaitForNextStep: between steps, waiting for NextStep()
        private bool _leavingStep;    // inside LeaveStep: its listeners must not leave the same step again
        private bool _skipRequested;  // SkipTutorial was called inside LeaveStep
        private bool _conditionIsClone;
        private TutorialEndReason _endReason;
        private Coroutine _endRoutine;
        protected IServiceContext Context { get; private set; }

        /// <summary>True while a step is active; with stepsWaitForNextStep also between steps, when <see cref="CurrentStep"/> is null.</summary>
        public bool         IsRunning   => currentStep != null || _awaitingNext;
        public TutorialStep CurrentStep => currentStep;
        /// <summary>The condition instance the active step runs on: a copy with cloneConditions, otherwise the step's asset. Null when no step is active.</summary>
        public TutorialCondition CurrentCondition { get; private set; }
        /// <summary>Id sent with the EventBus events; falls back to the save key. Can be empty.</summary>
        public string       TutorialId  => string.IsNullOrEmpty(tutorialId) ? saveKey : tutorialId;
        /// <summary>How the last finished run ended.</summary>
        public TutorialEndReason LastEndReason { get; private set; }
        /// <summary>True when <see cref="SkipTutorial"/> would end the tutorial: a skippable step is active, or (stepsWaitForNextStep) it is waiting between steps.</summary>
        public bool         CanSkip     => _awaitingNext || (currentStep != null && currentStep.skippable);

        public event Action                    OnTutorialEnded;
        public event Action                    Started;
        public event Action<TutorialStep>      StepStarted;
        public event Action<TutorialStep>      StepCompleted;
        public event Action<TutorialStep>      StepSkipped;
        public event Action<TutorialEndReason> Ended;

        /// <summary>True when NextStep doesn't skip, so a skip button that calls it has nothing to do.</summary>
        internal bool Gated => stepsWaitForNextStep;

        // ---------- Lifecycle ----------

        protected virtual void OnValidate()
        {
#if UNITY_EDITOR
            TutorialWiringCheck.Implements<ITutorialStepUI>(this, uiProvider, nameof(uiProvider));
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
            if (currentStep == null) return;
            // No CurrentCondition: the step has none, or a subclass replaced StartStep and runs the step itself.
            if (CurrentCondition != null ? CurrentCondition.IsCompleted() : currentStep.IsCompleted())
                Advance(skipped: false);
        }

        protected virtual void OnDestroy() => ReleaseCondition();   // release the condition's listeners

        // ---------- ITutorialManager ----------

        public virtual void SetContext(IServiceContext ctx) => Context = ctx;

        public virtual void StartTutorial()
        {
            if (IsRunning || steps == null || steps.Count == 0 || IsPersistedCompleted()) return;
            CancelEndDisable();
            if (tutorialMover) tutorialMover.SetActive(true);
            currentIndex  = resumeFromSavedStep ? ResolveResumeIndex(TutorialProgressStore.Load(saveKey)) : 0;
            _awaitingNext = true;   // already running, so a Started listener can call NextStep or SkipTutorial
            TutorialEvents.Started(TutorialId);
            if (IsRunning) Raise(Started);   // an EventBus listener may have ended it already
            if (stepsWaitForNextStep || !_awaitingNext) return;
            _awaitingNext = false;
            StartStep();
        }

        /// <summary>Skips the current step (ignored when it isn't skippable) and moves on. With stepsWaitForNextStep it only starts the next step (and does nothing while a step is active).</summary>
        public virtual void NextStep()
        {
            if (_leavingStep) return;   // called from a step event: the step is already being left
            if (_awaitingNext) { _awaitingNext = false; StartStep(); return; }
            if (stepsWaitForNextStep) return;   // gated: a trigger re-entering mid-step must not skip it (use SkipTutorial)
            if (CanSkip) Advance(skipped: true);
        }

        /// <summary>Ends the whole tutorial (ignored when the current step isn't skippable; always allowed while waiting between steps).</summary>
        public virtual void SkipTutorial()
        {
            if (_leavingStep) { _skipRequested = true; return; }   // called from a step event: whoever is leaving the step ends the tutorial
            if (!CanSkip) return;
            if (currentStep != null && !LeaveStep(skipped: true)) return;   // null while waiting between steps: nothing to clean up
            EndSkipped();
        }

        // ---------- Flow ----------

        protected virtual void StartStep()
        {
            while (currentIndex < steps.Count && steps[currentIndex] == null) currentIndex++;   // unassigned slots are skipped
            if (currentIndex >= steps.Count) { EndTutorial(); return; }

            var step = currentStep = steps[currentIndex];
            _conditionIsClone = cloneConditions && step.condition;
            CurrentCondition  = _conditionIsClone ? Instantiate(step.condition) : step.condition;
            if (CurrentCondition != null) InitializeCondition(step);
            ui?.Show(step);
            if (currentStep != step) return;   // the UI already moved on
            TutorialEvents.StepStarted(step);
            if (currentStep != step) return;   // so did an EventBus listener
            Raise(StepStarted, step);
        }

        /// <summary>The targetId of the step whose condition is being initialized, for conditions that have no id of their own.</summary>
        internal static string InitializingTargetId { get; private set; }

        private void InitializeCondition(TutorialStep step)
        {
            var previous = InitializingTargetId;
            InitializingTargetId = step.targetId;
            try     { CurrentCondition.Initialize(Context); }
            finally { InitializingTargetId = previous; }
        }

        private void Advance(bool skipped)
        {
            if (!LeaveStep(skipped)) return;
            if (_skipRequested) { EndSkipped(); return; }

            currentIndex++;
            if (currentIndex >= steps.Count) { EndTutorial(); return; }

            SavePosition();
            if (stepsWaitForNextStep) { currentStep = null; _awaitingNext = true; }   // only reached by completion: gated NextStep never skips
            else StartStep();
        }

        /// <summary>Reports the active step and releases its condition and UI. False when a listener ended the tutorial meanwhile (a subclass calling EndTutorial): the caller must stop.</summary>
        private bool LeaveStep(bool skipped)
        {
            var step = currentStep;
            _leavingStep   = true;
            _skipRequested = false;
            if (skipped)
            {
                TutorialEvents.StepSkipped(step);
                Raise(StepSkipped, step);
                if (!_leavingStep) return false;
            }
            ReleaseCondition();
            if (ui != null) Raise(ui.Hide);
            if (!skipped)
            {
                TutorialEvents.StepCompleted(step);
                Raise(StepCompleted, step);
            }
            bool stillLeaving = _leavingStep;   // EndTutorial clears it
            _leavingStep = false;
            return stillLeaving;
        }

        private void EndSkipped()
        {
            _endReason = TutorialEndReason.Skipped;
            EndTutorial();
            _endReason = TutorialEndReason.Completed;   // an override may not have reached the base, which resets it too
        }

        private void ReleaseCondition()
        {
            if (CurrentCondition == null)   // see Update
            {
                if (currentStep != null) Raise(currentStep.Cleanup);
                return;
            }
            Raise(CurrentCondition.Cleanup);
            if (_conditionIsClone) Destroy(CurrentCondition);
            CurrentCondition  = null;
            _conditionIsClone = false;
        }

        protected virtual void EndTutorial()
        {
            if (_conditionIsClone) ReleaseCondition();   // a subclass ended it mid-step: don't leak the copy
            CurrentCondition = null;
            currentStep = null;
            _awaitingNext = false;
            _leavingStep  = false;
            var reason = LastEndReason = _endReason;
            _endReason = TutorialEndReason.Completed;   // for the next run, which a listener may start below
            PersistCompleted();
            bool cleanup = tutorialMover || disableOnEnd;
            if (cleanup && isActiveAndEnabled && endDisableDelay > 0f) _endRoutine = StartCoroutine(DisableRoutine());   // scheduled first, so a listener restarting the tutorial can cancel it
            TutorialEvents.Ended(TutorialId, reason == TutorialEndReason.Skipped);
            Raise(Ended, reason);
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

        // ---------- Events ----------

        // These run in the middle of the flow: a failure in game code (listener, UI, condition) is logged instead of
        // leaving the tutorial half advanced. The EventBus goes first, so its listeners see the events in order even
        // when a C# listener drives the runner.
        private void Raise(Action action)
        {
            try { action?.Invoke(); }
            catch (Exception e) { Debug.LogException(e, this); }
        }

        private void Raise<T>(Action<T> action, T arg)
        {
            try { action?.Invoke(arg); }
            catch (Exception e) { Debug.LogException(e, this); }
        }

        // ---------- Persistence ----------

        protected virtual bool IsPersistedCompleted()
            => TutorialProgressStore.IsCompleted(saveKey);

        protected virtual void PersistCompleted()
            => TutorialProgressStore.Save(saveKey, new TutorialProgress { completed = true });

        /// <summary>Forgets the saved progress, so the next StartTutorial plays it from the first step. A run in progress continues.</summary>
        public void ResetProgress() => TutorialProgressStore.Reset(saveKey);

        private void SavePosition()
        {
            if (!resumeFromSavedStep) return;
            int next = steps.FindIndex(currentIndex, s => s);   // past unassigned slots, which have no id to find them by
            TutorialProgressStore.Save(saveKey, next < 0
                ? new TutorialProgress { stepIndex = currentIndex }
                : new TutorialProgress { stepIndex = next, stepId = steps[next].stepId });
        }

        /// <summary>Index to resume from. The step id wins over the index, so reordering the list is safe; a step that is gone restarts from 0.</summary>
        protected virtual int ResolveResumeIndex(TutorialProgress progress)
        {
            if (progress.stepIndex <= 0) return 0;

            bool inRange = progress.stepIndex < steps.Count;
            if (string.IsNullOrEmpty(progress.stepId))
            {
                if (inRange) return progress.stepIndex;
            }
            else
            {
                if (inRange && HasId(steps[progress.stepIndex])) return progress.stepIndex;   // before searching: ids can repeat
                int found = steps.FindIndex(HasId);
                if (found >= 0) return found;
            }

            Debug.LogWarning($"[{GetType().Name}] The step saved in '{saveKey}' (index {progress.stepIndex}, id '{progress.stepId}') no longer exists; starting from the first one.", this);
            return 0;

            bool HasId(TutorialStep step) => step && step.stepId == progress.stepId;
        }
    }
}
