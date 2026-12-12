# Haptics

Vibrates the device in one line. Namespace: `ErccDev.Foundation.Core.Haptics`.

```csharp
HapticsService.Vibrate();
```

By default it vibrates on Android and iOS and does nothing on other platforms.

## Replace it

Use your own service for gamepad rumble, a haptics SDK or a player setting:

```csharp
using ErccDev.Foundation.Core.Haptics;

public class OptionalHaptics : IHapticsService
{
    private readonly IHapticsService _device;
    public bool Enabled = true;

    public OptionalHaptics(IHapticsService device) => _device = device;
    public void Vibrate() { if (Enabled) _device.Vibrate(); }
}
```

```csharp
HapticsService.SetDefault(new OptionalHaptics(HapticsService.Default));
```

[Cameras](cameras.md) vibrates through this service.
