using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ErccDev.Foundation.Core.Tutorial
{
    [Obsolete("Use TutorialRunnerBase instead (tutorialMover, endDisableDelay and stepsWaitForNextStep cover the mover, the auto-disable and the trigger flow). Will be removed in 2.0.")]
    public class TutorialManagerBase : MonoBehaviour, ITutorialManager, ITutorialManagerConfig
    {
        [Header("Setup")]
        [SerializeField] protected List<TutorialStep> steps;
        [SerializeField] protected MonoBehaviour uiProvider;
        [SerializeField] protected GameObject tutorialMoverPrefab;
             
        protected int currentIndex;
        protected bool currentStepCompleted = false;
        protected readonly float stepDelay = 6f;
        protected Coroutine startedCoroutine;
        protected TutorialStep currentStep;
        

        protected ITutorialStepUI ui;
        protected ITutorialContext Context { get; private set; }

        public bool IsRunning => currentStep != null;
        public event Action OnTutorialEnded;   

        protected virtual void OnValidate()
        {
#if UNITY_EDITOR
            WiringCheck.Implements<ITutorialStepUI>(this, uiProvider, nameof(uiProvider));
#endif
        }

        protected virtual void Awake()
        {
            ui = uiProvider as ITutorialStepUI;
        }

        public virtual void SetContext(ITutorialContext ctx) => Context = ctx;

        public virtual void StartTutorial()
        {
            if (tutorialMoverPrefab) tutorialMoverPrefab.SetActive(true);
            currentIndex = 0;
        }

        protected virtual void StartStep()
        {
            currentStepCompleted = false;
            currentStep = steps[currentIndex];
            currentStep.Initialize(Context);
            ui?.Show(currentStep);
        }

        protected virtual void Update()
        {
            if (currentStep == null) return;

            if (!currentStepCompleted && currentStep.IsCompleted())
                CompleteStep();

        }

        protected virtual void CompleteStep()
        {
            currentStep.Cleanup();
            ui?.Hide();

            currentIndex++;            
            currentStepCompleted = true;
            if (currentIndex >= steps.Count)
            {
                EndTutorial();
                return;
            }

        }

        protected virtual void EndTutorial()
        {
            OnTutorialEnded?.Invoke();
            currentStep = null;
            startedCoroutine = StartCoroutine(DisableGameObjectCorroutine());
        }

        protected virtual IEnumerator DisableGameObjectCorroutine()
        {
            yield return new WaitForSeconds(stepDelay);
            if (tutorialMoverPrefab) tutorialMoverPrefab.SetActive(false);
            startedCoroutine = null;
            gameObject.SetActive(false);
        }

        public virtual void SkipTutorial()
        {
            if (currentStep != null && !currentStepCompleted) TutorialEvents.StepSkipped(currentStep);
            currentStep?.Cleanup();
            ui?.Hide();
            EndTutorial();
        }

        public virtual void NextStep()
        {
            if (steps == null) return;

            // Moving on from a step that never completed: release its condition and skip past it.
            if (currentStep != null && !currentStepCompleted)
            {
                TutorialEvents.StepSkipped(currentStep);
                currentStep.Cleanup();
                ui?.Hide();
                currentIndex++;
                if (currentIndex >= steps.Count)
                {
                    EndTutorial();
                    return;
                }
            }

            if (currentIndex < 0 || currentIndex >= steps.Count) return;   // past the last step
            StartStep();
        }

        protected virtual void OnDisable()
        {
            if (startedCoroutine != null)
            {
                StopCoroutine(startedCoroutine);
                startedCoroutine = null;
            }
        }
    }
}