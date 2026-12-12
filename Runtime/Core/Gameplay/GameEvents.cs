using System;

namespace ErccDev.Foundation.Core.Gameplay
{
    /// <summary>Typed global events for simple game flow.</summary>
    [Obsolete("Use GameSessionController (SessionStarted/SessionEnded) or your own EventBus event names instead. Will be removed in 2.0.")]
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