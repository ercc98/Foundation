using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using UnityEngine;

namespace ErccDev.Foundation.Core.Save.NewtonsoftJson
{
    /// <summary>
    /// Follows JsonUtility's rules: instance fields only, public or [SerializeField] / [SerializeReference], base classes included.
    /// Skips properties and [NonSerialized], readonly, const and static fields, and also delegates and UnityEngine.Object
    /// references, alone or in arrays and generic collections: they mean nothing in a save file.
    /// </summary>
    /// <remarks>
    /// Vector2/3/4, Quaternion, Color and Color32 work because their fields are public. Unity types without them
    /// (Rect, Bounds, Vector2Int, Vector3Int, RectInt, BoundsInt, LayerMask, AnimationCurve, Gradient...) are not covered:
    /// they throw instead of being saved empty. Store their numbers in fields of your own.
    /// </remarks>
    public class UnityFieldsContractResolver : DefaultContractResolver
    {
        private const BindingFlags DeclaredFields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        protected override List<MemberInfo> GetSerializableMembers(Type objectType)
        {
            var members = new List<MemberInfo>();
            for (var type = objectType; type != null && type != typeof(object); type = type.BaseType)
            {
                int index = 0;   // base fields first, as JsonUtility writes them
                foreach (var field in type.GetFields(DeclaredFields))
                    if (IsSaved(field)) members.Insert(index++, field);
            }

            if (members.Count == 0 && IsUnityType(objectType))
                throw new JsonSerializationException($"{objectType.Name} has no public fields, so it cannot be saved. Store its values in fields of your own.");

            return members;
        }

        protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
        {
            var property = base.CreateProperty(member, memberSerialization);
            property.Readable = true;   // also the private [SerializeField] ones
            property.Writable = true;
            return property;
        }

        // ---------- Helpers ----------

        private static bool IsSaved(FieldInfo field)
            => !field.IsInitOnly
            && !field.IsNotSerialized
            && (field.IsPublic || field.IsDefined(typeof(SerializeField), false) || field.IsDefined(typeof(SerializeReference), false))
            && !HoldsReferences(field.FieldType);

        /// <summary>A delegate or a UnityEngine.Object, or an array or generic collection of them.</summary>
        private static bool HoldsReferences(Type type)
        {
            if (typeof(Delegate).IsAssignableFrom(type) || typeof(UnityEngine.Object).IsAssignableFrom(type)) return true;
            if (type.IsArray) return HoldsReferences(type.GetElementType());

            return type.IsGenericType && typeof(IEnumerable).IsAssignableFrom(type) && Array.Exists(type.GetGenericArguments(), HoldsReferences);
        }

        private static bool IsUnityType(Type type)
            => type.Namespace != null && type.Namespace.StartsWith("UnityEngine", StringComparison.Ordinal);
    }
}
