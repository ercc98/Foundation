using System;

namespace ErccDev.Foundation.Core.Gameplay
{
    /// <summary>Typed global events for simple game flow.</summary>
    public static class GameEvents
    {
        public static event Action GameStarted;
        public static event Action GameOver;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { GameStarted = null; GameOver = null; }

        public static void RaiseGameStarted() => GameStarted?.Invoke();
        public static void RaiseGameOver()    => GameOver?.Invoke();
    }
}