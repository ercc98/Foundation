using UnityEngine;
using UnityEngine.InputSystem;
using ErccDev.Foundation.Core.Services;

namespace ErccDev.Foundation.Core.Tutorial.Conditions
{
    /// <summary>
    /// Completes after an Input Action is performed a number of times while the step is active.
    /// The game enables the action; with enableIfDisabled the condition does it for the duration of the step.
    /// </summary>
    [CreateAssetMenu(menuName = "ErccDev/Tutorial/Conditions/Input Action")]
    public class InputActionCondition : TutorialCondition
    {
        public InputActionReference action;
        [Min(1)] public int count = 1;

        [Tooltip("Enable the action when the step starts if nobody has, and disable it again when the step ends. Only for actions nothing else uses: an input component that starts using it during the step stops responding.")]
        public bool enableIfDisabled = false;

        private InputAction _action;   // the one we subscribed to, even if the reference changes mid-step
        private bool _enabledHere;
        private int  _count;

        public override void Initialize(IServiceContext context)
        {
            Cleanup();   // never subscribe twice, whatever the asset was left like
            _count  = 0;
            _action = action != null ? action.action : null;
            if (_action == null) return;

            _action.performed += OnPerformed;
            if (_action.enabled) return;
            if (!enableIfDisabled)
            {
                Debug.LogWarning($"[{GetType().Name}] '{name}': the action '{_action.name}' is disabled, so the step won't complete until something enables it.", this);
                return;
            }
            _action.Enable();
            _enabledHere = true;
        }

        public override bool IsCompleted() => _count >= count;

        public override void Cleanup()
        {
            if (_action != null)
            {
                _action.performed -= OnPerformed;
                if (_enabledHere) _action.Disable();
            }
            _action      = null;
            _enabledHere = false;
        }

        private void OnPerformed(InputAction.CallbackContext _) => _count++;
    }
}
