using System;
using UnityEngine;

namespace ErccDev.Foundation.Audio
{
    /// <summary>
    /// Sounds with a place in the world. They return the same handle as <see cref="IAudioControlService"/>, never null.
    /// The 3D settings come from the category's source; one left as 2D gets a full 3D blend.
    /// </summary>
    public interface IAudioPositionService
    {
        /// <summary>Plays at a fixed world position.</summary>
        IAudioHandle PlayAt(string id, SoundCategory category, Vector3 position, bool loop = false);
        IAudioHandle PlayAt(Enum id,  SoundCategory category, Vector3 position, bool loop = false);

        /// <summary>
        /// Plays following <paramref name="target"/>. When the target is destroyed or deactivated, a loop stops and any
        /// other sound finishes where it was.
        /// </summary>
        IAudioHandle PlayAttached(string id, SoundCategory category, Transform target, bool loop = false);
        IAudioHandle PlayAttached(Enum id,  SoundCategory category, Transform target, bool loop = false);
    }
}
