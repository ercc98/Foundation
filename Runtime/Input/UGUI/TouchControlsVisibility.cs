using ErccDev.Foundation.Input.Devices;
using UnityEngine;

namespace ErccDev.Foundation.Input.UGUI
{
    /// <summary>
    /// Hides the on-screen controls while a gamepad is in use. Put it on a parent of the controls, never on them:
    /// deactivating releases whatever is held.
    /// </summary>
    [AddComponentMenu("ErccDev/Input/Touch Controls Visibility")]
    public class TouchControlsVisibility : MonoBehaviour
    {
        [SerializeField] GameObject controls;
        [SerializeField] bool hideWithGamepad = true;

        protected virtual void OnEnable()
        {
            ActiveInputDevice.Changed += Apply;
            Apply(ActiveInputDevice.Current);
        }

        protected virtual void OnDisable() => ActiveInputDevice.Changed -= Apply;

        void Apply(InputDeviceKind kind)
        {
            if (controls != null && !transform.IsChildOf(controls.transform))   // hiding itself or a parent would be final
                controls.SetActive(!(hideWithGamepad && kind == InputDeviceKind.Gamepad));
        }
    }
}
