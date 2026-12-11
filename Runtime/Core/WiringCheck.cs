#if UNITY_EDITOR
using UnityEngine;

namespace ErccDev.Foundation.Core
{
    /// <summary>Editor-only OnValidate helper: warns when a MonoBehaviour slot holds a component that lacks the expected interface.</summary>
    internal static class WiringCheck
    {
        public static void Implements<T>(Object owner, MonoBehaviour field, string fieldName)
        {
            if (field && field is not T)
                Debug.LogWarning($"[{owner.GetType().Name}] '{fieldName}' ({field.GetType().Name}) does not implement {typeof(T).Name}.", owner);
        }
    }
}
#endif
