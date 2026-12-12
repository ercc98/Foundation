using System;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using UnityEngine.Scripting;

namespace ErccDev.Foundation.Core.Save.NewtonsoftJson
{
    /// <summary>
    /// Serializer over Newtonsoft.Json: adds dictionaries, sets and, with known types, polymorphism.
    /// Saves the same fields as JsonUtility (see UnityFieldsContractResolver) and reads the files it wrote.
    /// </summary>
    public sealed class NewtonsoftSaveSerializer : ISaveSerializer
    {
        /// <summary>Shape JsonUtilitySaveSerializer gives to root primitives, strings, enums, arrays and lists.</summary>
        [Preserve]
        private class ValueBox<TValue>
        {
            [Preserve] public TValue value = default;
            [Preserve] public ValueBox() { }
        }

        private readonly JsonSerializer _serializer;

        /// <param name="knownTypes">
        /// Concrete types that may be stored in a field, list or value of a base type. Only these are ever created from a
        /// type name in the file. Empty: no type names are written or read.
        /// </param>
        public NewtonsoftSaveSerializer(params Type[] knownTypes)
        {
            bool polymorphic = knownTypes != null && knownTypes.Length > 0;

            // Create, not CreateDefault: the game's global JsonConvert.DefaultSettings must not change the save format.
            _serializer = JsonSerializer.Create(new JsonSerializerSettings
            {
                ContractResolver       = new UnityFieldsContractResolver(),
                TypeNameHandling       = polymorphic ? TypeNameHandling.Auto : TypeNameHandling.None,
                SerializationBinder    = polymorphic ? new KnownTypesBinder(knownTypes) : null,
                ObjectCreationHandling = ObjectCreationHandling.Replace,   // a list with default items is replaced, not appended to
                ConstructorHandling    = ConstructorHandling.AllowNonPublicDefaultConstructor,
                DateParseHandling      = DateParseHandling.None,
                CheckAdditionalContent = true
            });
        }

        public string Serialize<T>(T data, bool pretty)
        {
            using var text   = new StringWriter(CultureInfo.InvariantCulture);
            using var writer = new JsonTextWriter(text) { Formatting = pretty ? Formatting.Indented : Formatting.None };
            _serializer.Serialize(writer, data, typeof(T));
            return text.ToString();
        }

        public T Deserialize<T>(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new JsonSerializationException("the text is empty");

            return IsBoxed(typeof(T), json) ? Read<ValueBox<T>>(json).value : Read<T>(json);
        }

        // ---------- Helpers ----------

        private T Read<T>(string json)
        {
            using var reader = new JsonTextReader(new StringReader(json));
            return _serializer.Deserialize<T>(reader);
        }

        /// <summary>An object where this serializer writes a plain value or an array: the file comes from JsonUtilitySaveSerializer.</summary>
        private bool IsBoxed(Type type, string json)
            => json.TrimStart().StartsWith("{", StringComparison.Ordinal)
            && _serializer.ContractResolver.ResolveContract(type) is JsonPrimitiveContract or JsonStringContract or JsonArrayContract;
    }
}
