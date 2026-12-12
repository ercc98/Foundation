using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace ErccDev.Foundation.Core.Save.NewtonsoftJson
{
    /// <summary>
    /// Writes and resolves only the listed types, by full name. A save file can be edited by the player, so it must not
    /// decide which types are created.
    /// </summary>
    public sealed class KnownTypesBinder : ISerializationBinder
    {
        private readonly Dictionary<string, Type> _types = new(StringComparer.Ordinal);

        public KnownTypesBinder(IEnumerable<Type> knownTypes)
        {
            if (knownTypes == null) throw new ArgumentNullException(nameof(knownTypes));
            foreach (var type in knownTypes)
                if (type != null) _types[type.FullName] = type;
        }

        public Type BindToType(string assemblyName, string typeName)
            => _types.TryGetValue(typeName, out var type) ? type : throw Unknown(typeName);

        public void BindToName(Type serializedType, out string assemblyName, out string typeName)
        {
            assemblyName = null;
            typeName     = serializedType.FullName;
            if (!_types.TryGetValue(typeName, out var type) || type != serializedType) throw Unknown(typeName);
        }

        private static JsonSerializationException Unknown(string typeName)
            => new($"'{typeName}' is not one of the known types of the save serializer");
    }
}
