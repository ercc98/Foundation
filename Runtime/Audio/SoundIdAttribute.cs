using System;
using UnityEngine;

namespace ErccDev.Foundation.Audio
{
    /// <summary>Draws a string field as a list of the ids in every <see cref="SoundGroup"/>. The value stays a plain string.</summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class SoundIdAttribute : PropertyAttribute { }
}
