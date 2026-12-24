using UnityEngine;
using UnityEngine.InputSystem;
using ErccDev.Foundation.Core.Events;
using ErccDev.Foundation.Core.Tutorial;

namespace ErccDev.Foundation.Samples.GuidedTutorialSample
{
    /// <summary>
    /// The only game code of the sample: it raises an event when the player swipes (the second step waits for it) and shows
    /// a message when the tutorial ends. The two tap steps need no code.
    /// </summary>
    public class GuidedTutorialDemo : MonoBehaviour
    {
        private const string Swiped = "swiped";

        [SerializeField] private TutorialRunnerBase tutorial;
        [SerializeField] private GameObject         doneMessage;
        [Tooltip("Pixels the finger must travel to count as a swipe.")]
        [SerializeField] private float swipeDistance = 100f;

        private Vector2 _start;
        private bool    _pressed;

        private void OnEnable()  => tutorial.Ended += OnEnded;
        private void OnDisable() => tutorial.Ended -= OnEnded;

        private void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;

            if (pointer.press.wasPressedThisFrame)
            {
                _start   = pointer.position.ReadValue();
                _pressed = true;
            }
            if (!pointer.press.wasReleasedThisFrame || !_pressed) return;

            _pressed = false;
            if (Vector2.Distance(_start, pointer.position.ReadValue()) >= swipeDistance) EventBus.Trigger(Swiped);
        }

        private void OnEnded(TutorialEndReason reason) => doneMessage.SetActive(true);
    }
}
