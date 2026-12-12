using UnityEngine;

namespace ErccDev.Foundation.Input.Shared
{
    /// <summary>Average velocity over the last seconds, from a ring buffer of (time, position) samples.</summary>
    internal sealed class VelocityTracker
    {
        const int Capacity = 64;

        readonly double[]  _times     = new double[Capacity];
        readonly Vector2[] _positions = new Vector2[Capacity];
        int _next;
        int _count;

        public void Clear() => _next = _count = 0;

        public void Add(Vector2 position, double time)
        {
            _times[_next]     = time;
            _positions[_next] = position;
            _next  = (_next + 1) % Capacity;
            _count = Mathf.Min(_count + 1, Capacity);
        }

        /// <summary>
        /// Pixels/second in the <paramref name="window"/> seconds before <paramref name="now"/>. The position at the
        /// start of the window is interpolated, so a pointer that stopped reads zero and a jitter is not a flick.
        /// </summary>
        public Vector2 Evaluate(double now, double window)
        {
            if (_count < 2) return Vector2.zero;

            double  from      = now - window;
            Vector2 last      = _positions[IndexOf(0)];
            Vector2 firstPos  = last;
            double  firstTime = _times[IndexOf(0)];

            if (firstTime <= from) return Vector2.zero;   // nothing moved inside the window

            for (int age = 1; age < _count; age++)
            {
                double  time     = _times[IndexOf(age)];
                Vector2 position = _positions[IndexOf(age)];

                if (time <= from)
                {
                    firstPos  = Vector2.Lerp(position, firstPos, (float)((from - time) / (firstTime - time)));
                    firstTime = from;
                    break;
                }

                firstPos  = position;
                firstTime = time;
            }

            double elapsed = now - firstTime;
            return elapsed > 0d ? (last - firstPos) / (float)elapsed : Vector2.zero;
        }

        int IndexOf(int age) => (_next - 1 - age + Capacity * 2) % Capacity;   // 0 = newest
    }
}
