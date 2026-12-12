# Cameras

Shakes a Cinemachine camera. Needs Cinemachine 3.1.6 up to 4.0. Assembly and namespace: `ErccDev.Foundation.Cameras`.

## Set up

1. Add `CameraShakerBase` to your `CinemachineCamera`. The noise component is added with it.
2. Assign a **noise profile** to that `CinemachineBasicMultiChannelPerlin`. Without one the camera does not move.
3. Create profiles from **ErccDev > Camera > Shake Profile**, with amplitude, frequency and duration.

```csharp
shaker.Shake(explosionProfile);
shaker.Shake(amplitude: 1.5f, frequency: 2f, duration: 0.3f);
shaker.StopShake();
```

Use `IntensityMultiplier` for a "camera shake" accessibility setting. At 0 the camera does not shake.

Turn on `vibrateMobile`, in the profile or the component, to vibrate with each shake. It uses [Haptics](haptics.md).

## Limits

- A new shake replaces the current one.
- The shake stops suddenly at the end, without fading out.
- The duration uses scaled time, so it stops while `Time.timeScale` is 0.
- The component controls the noise gains. A constant handheld noise on the same camera is set to 0.
