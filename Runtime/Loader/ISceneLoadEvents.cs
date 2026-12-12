using System;

namespace ErccDev.Foundation.Loader
{
    /// <summary>
    /// Load notifications for loading screens: subscribe, show on <see cref="LoadStarted"/>, fill a bar
    /// from <see cref="Progress"/> (0..1) and hide on <see cref="LoadCompleted"/>. Raised for every
    /// load/reload that actually starts (a request ignored because another load runs raises nothing);
    /// LoadCompleted also fires when the load failed, so a loading screen can never get stuck.
    /// </summary>
    public interface ISceneLoadEvents
    {
        event Action        LoadStarted;
        event Action<float> Progress;
        event Action        LoadCompleted;
    }
}
