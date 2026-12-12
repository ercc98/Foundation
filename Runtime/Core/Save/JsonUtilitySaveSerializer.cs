using System;
using System.Collections.Generic;
using UnityEngine;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>
    /// Default serializer, over JsonUtility. Primitives, strings, enums, arrays and lists are written as {"value":...},
    /// because JsonUtility cannot write them at the root. No dictionaries, sets or polymorphism: those need another serializer.
    /// </summary>
    public sealed class JsonUtilitySaveSerializer : ISaveSerializer
    {
        [Serializable]
        private class ValueBox<TValue> { public TValue value; }

        public string Serialize<T>(T data, bool pretty)
        {
            if (NeedsBox(typeof(T))) return JsonUtility.ToJson(new ValueBox<T> { value = data }, pretty);

            if (IsSystemType(typeof(T)))
                Debug.LogWarning($"[JsonUtilitySaveSerializer] JsonUtility cannot save a {typeof(T).Name}: its data is lost. Wrap it in a [Serializable] class or use another serializer.");
            return JsonUtility.ToJson(data, pretty);
        }

        public T Deserialize<T>(string json)
        {
            if (!NeedsBox(typeof(T))) return JsonUtility.FromJson<T>(json);

            var box = JsonUtility.FromJson<ValueBox<T>>(json) ?? throw new FormatException("the text is empty");
            return box.value;
        }

        /// <summary>Dictionary, HashSet, DateTime, decimal, IList... (object is fine: JsonUtility uses the runtime type).</summary>
        private static bool IsSystemType(Type type)
            => type != typeof(object) && type.Namespace != null
            && (type.Namespace == "System" || type.Namespace.StartsWith("System.", StringComparison.Ordinal));

        private static bool NeedsBox(Type type)
            => type.IsPrimitive || type.IsEnum || type.IsArray || type == typeof(string)
            || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>));
    }
}
