using UnityEngine;
using ErccDev.Foundation.Core.Services;

namespace ErccDev.Foundation.Core.Tutorial.UGUI
{
    /// <summary>Completes when the <see cref="TutorialTarget"/> with the id is tapped while the step is active.</summary>
    [CreateAssetMenu(menuName = "ErccDev/Tutorial/Conditions/Target Tapped")]
    public class TargetTappedCondition : TutorialCondition
    {
        [Tooltip("Id of the target. Empty = the active step's targetId.")]
        public string targetId;

        private string         _id;
        private TutorialTarget _target;   // kept after it is disabled or destroyed, so the tap that closes its panel still counts
        private bool           _tapped;

        public override void Initialize(IServiceContext context)
        {
            Cleanup();
            _tapped = false;
            _id     = string.IsNullOrEmpty(targetId) ? TutorialRunnerBase.InitializingTargetId : targetId;
            if (string.IsNullOrEmpty(_id))
            {
                Debug.LogWarning($"[{GetType().Name}] '{name}' has no targetId, nor has its step, and will never complete.", this);
                return;
            }
            Attach();
        }

        public override bool IsCompleted()
        {
            if (!_tapped) Attach();   // here and not on TutorialTarget.Changed: a click in progress must reach us first
            return _tapped;
        }

        public override void Cleanup()
        {
            Detach();
            _id = null;
        }

        private void Attach()
        {
            var found = TutorialTarget.Find(_id);
            if (!found || found == _target) return;
            Detach();
            _target = found;
            _target.Tapped += OnTapped;
        }

        private void Detach()
        {
            if (!ReferenceEquals(_target, null)) _target.Tapped -= OnTapped;
            _target = null;
        }

        private void OnTapped() => _tapped = true;
    }
}
