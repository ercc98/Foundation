# Haptics

Vibrates the device in one line. Namespace: `ErccDev.Foundation.Core.Haptics`.

```csharp
HapticsService.Play(HapticPreset.Success);
HapticsService.Vibrate();               // a plain vibration
```

It works on Android and iOS and does nothing on other platforms.

## Assembly

Haptics is its own assembly, `ErccDev.Foundation.Haptics`, with no dependency on the rest of Foundation. If your scripts have their own asmdef, reference it. See the [migration guide](../../MIGRATION.md). `ErccDev.Foundation.Input.Haptics` connects it to the [input gestures](input.md).

## Presets

`HapticFeedback` plays one preset: choose it in the Inspector and wire `Play` to a `Button.onClick` or any UnityEvent.

| Platform | `Light` | `Medium` | `Heavy` | `Success` | `Error` |
|---|---|---|---|---|---|
| iOS 13+ | impact light | impact medium | impact heavy | notification success | notification error |
| Android 29+ | `EFFECT_TICK` | `EFFECT_CLICK` | `EFFECT_HEAVY_CLICK` | waveform 0,20,80,30 | waveform 0,40,60,40,60,40 |
| Android 26-28 | 10 ms at 80 | 20 ms at 140 | 35 ms at 255 | same waveform | same waveform |
| Android 23-25 | 10 ms | 20 ms | 35 ms | same pattern | same pattern |
| Other | nothing | nothing | nothing | nothing | nothing |

iPads and old iPhones have no haptic engine and do nothing. Without amplitude control, Android ignores the amplitude. Vendors tune their vibrators differently, so try the presets on real devices.

Android presets need the built-in Android JNI module (`com.unity.modules.androidjni`); without it `Play` does nothing on Android, and `Vibrate` still works. If a native call fails, you get one warning and a plain vibration instead, except for `Light`.

## User setting

```csharp
HapticsService.Enabled = false;   // silences Play and Vibrate, including the camera shaker
```

It is saved in PlayerPrefs (`haptics_enabled`) and is `true` until turned off.

## Permission

Android needs `VIBRATE`. Unity adds it because the package calls `Handheld.Vibrate`, so the package ships no manifest. It is a normal permission: the player sees no prompt.

## Replace it

Use your own service for gamepad rumble or a haptics SDK. Implement `IHapticsService`, and `IHapticPresetService` too if you want the presets; without it, `Play` calls `Vibrate()`.

```csharp
using ErccDev.Foundation.Core.Haptics;

public class SdkHaptics : IHapticsService, IHapticPresetService
{
    public void Vibrate() { /* your SDK */ }
    public void Play(HapticPreset preset) { /* your SDK */ }
}
```

```csharp
HapticsService.SetDefault(new SdkHaptics());
```

[Cameras](cameras.md) vibrates through this service.
