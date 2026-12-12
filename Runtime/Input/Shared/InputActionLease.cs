using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ErccDev.Foundation.Input.Shared
{
    /// <summary>
    /// Ref-counted Enable/Disable for actions shared by several modules. The action is disabled only when
    /// the last module releases it, and never when somebody else had already enabled it.
    /// </summary>
    internal static class InputActionLease
    {
        struct Lease
        {
            public int  Count;
            public bool Owned;   // we enabled it, so we disable it
        }

        static readonly Dictionary<InputAction, Lease> _leases = new();

        // Keeps counts from leaking between play sessions when domain reload is disabled.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _leases.Clear();

        internal static void ResetForTests() => ResetStatics();

        public static void Acquire(InputAction action)
        {
            if (action == null) return;

            if (!_leases.TryGetValue(action, out var lease))
                lease.Owned = !action.enabled;

            lease.Count++;
            _leases[action] = lease;

            if (!action.enabled)
                action.Enable();
        }

        public static void Release(InputAction action)
        {
            if (action == null || !_leases.TryGetValue(action, out var lease)) return;

            if (--lease.Count > 0)
            {
                _leases[action] = lease;
                return;
            }

            _leases.Remove(action);

            if (lease.Owned)
                action.Disable();
        }
    }
}
