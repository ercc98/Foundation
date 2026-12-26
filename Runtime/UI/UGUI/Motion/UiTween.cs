using System;
using System.Collections;
using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>A coroutine on unscaled time: it also runs with the game paused.</summary>
    internal static class UiTween
    {
        private const float MaxFrame = .05f;   // an animation is still seen after a loading hitch

        /// <summary>Calls <paramref name="step"/> with 0..1 and then <paramref name="done"/>. When it cannot animate it does both at once.</summary>
        public static Coroutine Run(MonoBehaviour host, float seconds, Action<float> step, Action done = null)
        {
            if (UiMotionSettings.Reduced || seconds <= 0f || !host || !host.gameObject.activeInHierarchy)
            {
                step(1f);
                done?.Invoke();
                return null;
            }

            return host.StartCoroutine(Tween(seconds, step, done));
        }

        public static float EaseOut(float t, float sharpness = 3f) => 1f - Mathf.Pow(1f - Mathf.Clamp01(t), sharpness);

        /// <summary>Ease out that passes the end and comes back; more overshoot goes further.</summary>
        public static float Back(float t, float overshoot)
        {
            float u = Mathf.Clamp01(t) - 1f;
            return 1f + (overshoot + 1f) * u * u * u + overshoot * u * u;
        }

        private static IEnumerator Tween(float seconds, Action<float> step, Action done)
        {
            step(0f);
            for (float time = 0f; time < seconds;)
            {
                yield return null;
                time += Mathf.Min(Time.unscaledDeltaTime, MaxFrame);
                if (time < seconds) step(time / seconds);
            }
            step(1f);
            done?.Invoke();
        }
    }
}
