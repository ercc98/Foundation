#if UNITY_EDITOR
using UnityEngine;

namespace ErccDev.Foundation.Core.Tutorial
{
    /// <summary>
    /// Editor-only OnValidate helper. A copy of core's WiringCheck, which is internal there: sharing it would
    /// mean making it public or tying core to this assembly through InternalsVisibleTo.
    /// </summary>
    internal static class TutorialWiringCheck
    {
        public static void Implements<T>(Object owner, MonoBehaviour field, string fieldName)
        {
            if (field && field is not T)
                Debug.LogWarning($"[{owner.GetType().Name}] '{fieldName}' ({field.GetType().Name}) does not implement {typeof(T).Name}.", owner);
        }
    }
}
#endif
