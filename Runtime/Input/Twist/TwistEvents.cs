using UnityEngine;
using UnityEngine.Events;

namespace ErccDev.Foundation.Input.Twist
{
    /// <summary>The twist as a UnityEvent: degrees since the last one, positive counter-clockwise.</summary>
    [RequireComponent(typeof(TwistInputSystem))]
    [AddComponentMenu("ErccDev/Input/Twist Events")]
    public class TwistEvents : MonoBehaviour
    {
        public UnityEvent<float> onTwist = new();

        TwistInputSystem _system;

        protected virtual void OnEnable()
        {
            _system = GetComponent<TwistInputSystem>();
            _system.Twisted += OnTwisted;
        }

        protected virtual void OnDisable()
        {
            if (_system != null) _system.Twisted -= OnTwisted;
        }

        void OnTwisted(float degrees) => onTwist?.Invoke(degrees);
    }
}
