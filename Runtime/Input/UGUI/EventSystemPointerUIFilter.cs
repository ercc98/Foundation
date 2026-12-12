using System.Collections.Generic;
using ErccDev.Foundation.Input.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ErccDev.Foundation.Input.UGUI
{
    /// <summary>
    /// Asks the current EventSystem what is under the pointer. It raycasts on demand because
    /// IsPointerOverGameObject is not reliable inside Input System callbacks. Every raycaster counts,
    /// so a PhysicsRaycaster in the scene also reports its colliders as UI.
    /// </summary>
    public sealed class EventSystemPointerUIFilter : IPointerUIFilter
    {
        readonly List<RaycastResult> _results = new();
        PointerEventData _data;
        EventSystem      _dataOwner;

        // AfterAssembliesLoaded: SubsystemRegistration is when PointerUIFilter resets.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        internal static void InstallIfDefault()
        {
            if (PointerUIFilter.IsDefaultNoOp)
                PointerUIFilter.SetDefault(new EventSystemPointerUIFilter());
        }

        public bool IsOverUI(Vector2 screenPosition)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null) return false;

            if (_data == null || _dataOwner != eventSystem)
            {
                _data      = new PointerEventData(eventSystem);
                _dataOwner = eventSystem;
            }

            _data.position = screenPosition;
            _results.Clear();
            eventSystem.RaycastAll(_data, _results);

            bool overUI = _results.Count > 0;
            _results.Clear();
            return overUI;
        }
    }
}
