using System.Collections.Generic;
using ErccDev.Foundation.Input.UI;
using UnityEngine;
using ETouch = UnityEngine.InputSystem.EnhancedTouch;

namespace ErccDev.Foundation.Input.Shared
{
    /// <summary>
    /// Follows the same two fingers by touch id for the two-finger gestures, or simulates them with the mouse
    /// when fewer than two touch the screen. Needs EnhancedTouchSupport enabled by its owner, which calls
    /// <see cref="TryGetPair"/> once per frame.
    /// </summary>
    internal sealed class TwoFingerTracker
    {
        enum Source { None, Touch, Mouse }

        Source _source;
        int    _idA;
        int    _idB;

        readonly Dictionary<int, bool> _startedOverUI = new();   // by touch id, asked once per finger
        readonly MouseFingerSimulator  _mouse         = new();

        public void Reset()
        {
            _source = Source.None;
            _startedOverUI.Clear();
            _mouse.Reset();
        }

        /// <summary>
        /// Current positions of the tracked pair. <paramref name="pairChanged"/> is true when they are not the
        /// fingers of the previous call, so the gesture must restart instead of jumping.
        /// </summary>
        public bool TryGetPair(in TwoFingerSettings settings, out Vector2 a, out Vector2 b, out bool pairChanged)
        {
            var previous = _source;

            if (TryGetTouches(settings, out a, out b, out int count, out bool samePair))
            {
                _source     = Source.Touch;
                pairChanged = previous != Source.None && !samePair;
                return true;
            }

            if (count < 2 && _mouse.TryGetPair(settings, out a, out b))
            {
                _source     = Source.Mouse;
                pairChanged = previous == Source.Touch;
                return true;
            }

            _source     = Source.None;
            pairChanged = false;
            return false;
        }

        // ---------- Touches ----------

        bool TryGetTouches(in TwoFingerSettings settings, out Vector2 a, out Vector2 b, out int count, out bool samePair)
        {
            a = b = default;
            count = 0;

            bool tracking = _source == Source.Touch;
            bool hasA = false, hasB = false;
            ETouch.Touch first = default, second = default;   // the two that started earliest

            foreach (var touch in ETouch.Touch.activeTouches)
            {
                if (!touch.isInProgress)   // activeTouches keeps lifted fingers for one more frame
                {
                    _startedOverUI.Remove(touch.touchId);
                    continue;
                }

                if (settings.IgnorePressOverUI && StartedOverUI(touch)) continue;

                count++;

                if      (tracking && touch.touchId == _idA) { a = touch.screenPosition; hasA = true; }
                else if (tracking && touch.touchId == _idB) { b = touch.screenPosition; hasB = true; }

                if (count == 1 || touch.startTime < first.startTime)
                {
                    second = first;
                    first  = touch;
                }
                else if (count == 2 || touch.startTime < second.startTime)
                {
                    second = touch;
                }
            }

            samePair = hasA && hasB;

            if (count < 2 || (count > 2 && !settings.LockToFirstTwoFingers))
                return false;

            if (samePair)
                return true;

            _idA = first.touchId;
            _idB = second.touchId;
            a    = first.screenPosition;
            b    = second.screenPosition;
            return true;
        }

        bool StartedOverUI(ETouch.Touch touch)
        {
            if (!_startedOverUI.TryGetValue(touch.touchId, out bool overUI))
                _startedOverUI[touch.touchId] = overUI = PointerUIFilter.IsOverUI(touch.startScreenPosition);

            return overUI;
        }
    }
}
