using UnityEngine;
using ErccDev.Foundation.Core.Services;

namespace ErccDev.Foundation.Core.Tutorial
{
    [CreateAssetMenu(menuName = "ErccDev/Tutorial/Tutorial Step")]
    public class TutorialStep : ScriptableObject
    {
        [Header("Meta")]
        public string stepId;
        public bool skippable = true;

        [Header("UI")]
        [TextArea]
        public string instructionText;
        public string arrowAnimationName;
        [Tooltip("Id of the TutorialTarget this step points at. Empty = no highlight and nothing blocked.")]
        public string targetId;
        [Tooltip("Gesture the hand acts out.")]
        public TutorialHandMotion handMotion;
        [Tooltip("Key for ITutorialTextProvider. Empty = instructionText as it is.")]
        public string textKey;

        [Header("Behavior")]
        public TutorialCondition condition;

        /// <summary>Forwards to the condition asset. The runner works on its CurrentCondition instead and no longer calls this, except for subclasses that replace StartStep.</summary>
        public void Initialize(IServiceContext context)
        {
            condition?.Initialize(context);
        }

        /// <inheritdoc cref="Initialize"/>
        public bool IsCompleted()
        {
            return condition != null && condition.IsCompleted();
        }

        /// <inheritdoc cref="Initialize"/>
        public void Cleanup()
        {
            condition?.Cleanup();
        }
    }
}