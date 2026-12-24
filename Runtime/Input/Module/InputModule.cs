using ErccDev.Foundation.Input.Shared;
using UnityEngine;

namespace ErccDev.Foundation.Core.Input
{
    public abstract class InputModule<T> : MonoBehaviour, IInputModule<T> where T : ScriptableObject
    {
        [Header("Config (ScriptableObject)")]
        [SerializeField] protected T config;

        public virtual T Config
        {
            get => config;
            set
            {
                if (config == value) return;
                OnBeforeConfigChange(config, value);
                config = value;
                OnAfterConfigChange();
            }
        }

        protected float DpiScale { get; private set; } = 1f;

        T _generated;   // the default config, ours to destroy

        protected virtual void Awake()
        {
            DpiScale = ScreenDpi.Scale;

            if (config == null)
                config = _generated = CreateDefaultConfig();

            ValidateOrWarn();
        }

        protected virtual void OnDestroy()
        {
            if (_generated != null)
                Destroy(_generated);
        }

        /// <summary>The config of a component left without one. Null (the base) leaves the module off.</summary>
        protected virtual T CreateDefaultConfig() => null;

        protected virtual void OnEnable()  => EnableModule();
        protected virtual void OnDisable() => DisableModule();

        public abstract void EnableModule();
        public abstract void DisableModule();

        protected virtual void ValidateOrWarn() { }
        protected virtual void OnBeforeConfigChange(T oldConfig, T newConfig) { }
        protected virtual void OnAfterConfigChange() { }

    }
}