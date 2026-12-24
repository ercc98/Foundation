using UnityEngine;

namespace ErccDev.Foundation.Core.Tutorial.UGUI
{
    /// <summary>A hand that acts out a gesture, moved by code on unscaled time. Its pivot is the finger tip.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class TutorialHand : MonoBehaviour
    {
        [Tooltip("Seconds one gesture takes.")]
        [SerializeField, Min(0.1f)] float period = 1.2f;
        [SerializeField] float tapDistance   = 40f;
        [SerializeField] float swipeDistance = 260f;

        TutorialHandMotion _motion;
        Vector2            _position;
        float              _start;
        Vector3            _scale = Vector3.one;   // what a prefab variant set; the press multiplies it

        /// <summary>Acts out the motion around a position in the parent's space. Calling it again only moves it.</summary>
        public void Play(TutorialHandMotion motion, Vector2 localPosition)
        {
            if (motion == TutorialHandMotion.None) { Stop(); return; }

            _position = localPosition;
            if (motion == _motion && gameObject.activeSelf) return;

            _motion = motion;
            _start  = Time.unscaledTime;
            gameObject.SetActive(true);
            Apply();
        }

        public void Stop()
        {
            _motion = TutorialHandMotion.None;
            gameObject.SetActive(false);
        }

        protected virtual void Awake()  => _scale = transform.localScale;
        protected virtual void Update() => Apply();

        void Apply()
        {
            float phase  = Mathf.Repeat((Time.unscaledTime - _start) / period, 1f);
            var   offset = Vector2.zero;
            float press  = 0f;

            switch (_motion)
            {
                case TutorialHandMotion.Tap:  press  = Mathf.Max(0f, Mathf.Sin(phase * 2f * Mathf.PI)); break;
                case TutorialHandMotion.Hold: press  = Mathf.Clamp01(Mathf.Min(phase, 1f - phase) * 4f); break;
                case TutorialHandMotion.None: return;
                default:                      offset = Direction(_motion) * (swipeDistance * (Mathf.SmoothStep(0f, 1f, phase / 0.8f) - 0.5f)); break;
            }

            if (_motion == TutorialHandMotion.Tap || _motion == TutorialHandMotion.Hold)
                offset = new Vector2(tapDistance, -tapDistance) * (1f - press);

            var t = transform;
            t.localPosition = _position + offset;
            t.localScale    = _scale * (1f - 0.15f * press);
        }

        static Vector2 Direction(TutorialHandMotion motion) => motion switch
        {
            TutorialHandMotion.SwipeLeft  => Vector2.left,
            TutorialHandMotion.SwipeRight => Vector2.right,
            TutorialHandMotion.SwipeUp    => Vector2.up,
            TutorialHandMotion.SwipeDown  => Vector2.down,
            _                             => Vector2.zero,
        };
    }
}
