using System.Collections.Generic;
using UnityEngine;

namespace ErccDev.Foundation.Input.Shared
{
    /// <summary>Editor-only warning for an assigned config that cannot do anything.</summary>
    internal static class ConfigWarnings
    {
        public static void EmptyFields(Object context, params (string name, Object value)[] fields)
        {
            var empty = new List<string>();

            foreach (var (name, value) in fields)
                if (value == null) empty.Add(name);

            if (empty.Count > 0)
                Debug.LogWarning($"[{context.GetType().Name}] The config has empty fields: {string.Join(", ", empty)}.", context);
        }
    }
}
