using UnityEngine;
using ErccDev.Foundation.Core.Haptics;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.UI.Screens
{
    public enum DeviceSetting { Vibration, ReducedMotion }

    /// <summary>A switch for a saved setting of the device. Reads it every time it opens.</summary>
    [AddComponentMenu("ErccDev/UI/Device Setting Row")]
    public class DeviceSettingRow : MonoBehaviour
    {
        [SerializeField] internal DeviceSetting setting;
        [SerializeField] internal UiSwitch toggle;

        private bool _wired;

        protected virtual void OnEnable()
        {
            if (!toggle) return;
            if (!_wired)
            {
                _wired = true;
                toggle.onValueChanged.AddListener(Set);
            }
            toggle.SetIsOnWithoutNotify(setting == DeviceSetting.Vibration ? HapticsService.Enabled : UiMotionSettings.Reduced);
        }

        private void Set(bool on)
        {
            if (setting == DeviceSetting.Vibration) HapticsService.Enabled = on;
            else UiMotionSettings.Reduced = on;
        }
    }
}
