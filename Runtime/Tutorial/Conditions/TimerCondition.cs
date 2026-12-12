using UnityEngine;
using ErccDev.Foundation.Core.Services;

namespace ErccDev.Foundation.Core.Tutorial.Conditions
{
    /// <summary>Completes a number of seconds after the step starts, for steps that only show a message.</summary>
    [CreateAssetMenu(menuName = "ErccDev/Tutorial/Conditions/Timer")]
    public class TimerCondition : TutorialCondition
    {
        [Min(0)] public float seconds = 2f;

        [Tooltip("Keep counting while Time.timeScale is 0.")]
        public bool unscaledTime;

        private float _startTime;

        private float Now => unscaledTime ? Time.unscaledTime : Time.time;

        public override void Initialize(IServiceContext context) => _startTime = Now;
        public override bool IsCompleted() => Now - _startTime >= seconds;
        public override void Cleanup() { }
    }
}
