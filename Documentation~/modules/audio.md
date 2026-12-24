# Audio

Plays sounds by id in five categories (`Ambient`, `Music`, `SFX`, `UI` and `Voice`) and remembers the player's volumes. Namespace: `ErccDev.Foundation.Audio`.

It is its own assembly, `ErccDev.Foundation.Audio`, and depends only on Unity. If your scripts have their own asmdef, add it to the references.

## Set up

1. Create an **ErccDev > Audio > Sound Group** per category and add its sounds: id, clip, volume and optional random variation of volume and pitch.
2. Optional: create an Audio Mixer and expose these parameters: `AmbientVolume`, `MusicVolume`, `SFXVolume`, `UIVolume` and `VoiceVolume`. Without a mixer, the saved volumes scale the sources directly.
3. Add your subclass of `AudioManagerBase` to its own top-level GameObject. [Getting started](../getting-started.md#3-add-audio-and-notifications) has one with global access.
4. Add one `AudioSource` per category, each routed to its mixer group if you use one. Assign the groups, sources and mixer.

There is one manager per project. It survives scene loads, and a duplicate destroys its whole GameObject.

## Use it

```csharp
IAudioService audio = GameAudio.Instance;

audio.PlayLoop("menu_theme", SoundCategory.Music);
audio.Play("explosion", SoundCategory.SFX);
audio.StopLoop(SoundCategory.Music);

audio.SetVolume(SoundCategory.Music, 0.5f);   // 0 to 1, saved
audio.Toggle(SoundCategory.SFX, false);       // mute, keeps the saved volume
```

Every method that takes an id also accepts an enum, and uses the name of its value.

## Master volume

The manager implements `IAudioMasterService`: one volume and one mute on top of every category, with or without a mixer.

```csharp
IAudioMasterService master = GameAudio.Instance;

master.SetMasterVolume(0.8f);   // saved; the category volumes do not change
master.ToggleMaster(false);     // mutes everything, keeps the saved volume
```

The mixer needs no extra parameter: each category receives its volume multiplied by the master.

## Control a sound while it plays

`Play` is fire and forget. To stop or change a sound later, use `IAudioControlService`. Each sound gets a source of its own, so sounds do not affect each other in any category.

```csharp
IAudioControlService control = GameAudio.Instance;

IAudioHandle engine = control.PlayControlled("engine", SoundCategory.SFX, loop: true);
engine.Volume = 0.6f;    // on top of the entry, category and master volumes
engine.Pitch  = 1.3f;
engine.Stop(0.5f);       // fades out, 0 stops at once

control.PlayControlled("line_1", SoundCategory.Voice).Ended += reason =>
{
    if (reason == AudioEndReason.Completed) control.PlayControlled("line_2", SoundCategory.Voice);
};
```

- `PlayControlled` never returns null. If the sound cannot start, the handle is already ended with `NotPlayed`.
- `Ended` is raised once. If you subscribe after the sound ended, your listener is called at once.
- Calls on an ended handle are ignored.
- Disabling the manager stops its controlled sounds.

## Play a sound at a position

For 3D games, `IAudioPositionService` plays a sound at a point or following a `Transform`. Both calls return the same handle as `PlayControlled`.

```csharp
IAudioPositionService world = GameAudio.Instance;

world.PlayAt("explosion", SoundCategory.SFX, hit.point);
IAudioHandle engine = world.PlayAttached("engine", SoundCategory.SFX, car.transform, loop: true);
```

- **3D settings:** they come from the category's `AudioSource` (rolloff, distances, Doppler, spread). If that source is 2D, positioned sounds use a full 3D blend; other sounds stay 2D.
- **Range per sound:** set `minDistance` and `maxDistance` on an entry to replace the distances of the source. 0 keeps them.
- **Lost target:** when the target is destroyed or deactivated, a loop stops, and any other sound finishes where it was. For a sound that starts as its object disappears, use `PlayAt`.
- `minInterval` counts per id, not per position: two enemies that play the same id share it.

## Pause a category

```csharp
control.PauseCategory(SoundCategory.SFX);    // loops, fades, one-shots and controlled sounds
control.ResumeCategory(SoundCategory.SFX);
```

While a category is paused, `Play` is ignored, and new loops and controlled sounds start paused. A sound paused through its handle stays paused when the category resumes.

## Fade loops

The manager also implements `IAudioFadeService`. A fade of 0 seconds or less is the instant call.

```csharp
IAudioFadeService fades = GameAudio.Instance;

fades.PlayLoop("boss_theme", SoundCategory.Music, 1.5f);   // crossfades from the running loop
fades.StopLoop(SoundCategory.Music, 2f);                    // fades out
```

Fades run on unscaled time, so they finish while `Time.timeScale` is 0. They wait while their category is paused. The outgoing loop moves to a fade voice, a copy of the category's source, so the category is free for the next loop at once. An instant `PlayLoop` or `StopLoop` cuts any fade of that category, and disabling the manager completes them.

## Variations and repeats

- **Variations:** add extra clips to an entry's `variations`. Each play picks one of the clip and its variations at random, never the same one twice in a row.
- **Repeats:** set `minInterval` (seconds) on an entry to skip plays of that id that come sooner, so a burst of hits does not stack.

## Store the settings elsewhere

Volumes are saved in `PlayerPrefs` and written to disk when the app is paused or quits. To keep them with the rest of your settings, implement `IAudioSettingsStore` and pass it to `SetSettingsStore`. If your store buffers writes, implement `IFlushableAudioSettingsStore` too: the manager calls `Flush` at the same moments. To save the master volume too, implement `IMasterAudioSettingsStore`; without it, the master works but is not saved. To build a settings screen, read the current values from `SettingsStore`.

## Limits

- Sound effects can overlap: they rotate through `sfxVoices` sources. When all are busy, the oldest one is reused, and its new volume and pitch also affect the sound that was still playing.
- A category plays one loop at a time. A one-shot played in a category whose loop is running keeps the loop's volume and pitch: its pitch variation is ignored, and it is never louder than the loop.
- Each category has one fade voice: starting a second crossfade before the first one ends cuts the oldest loop.
- Without a mixer, a volume change reaches the running loop and the next one-shots, not one-shots already playing.
- Controlled and positioned sounds have no limit: each one that overlaps adds a source, and free sources are reused. Use `minInterval` to limit bursts.
- If an id does not exist, a warning is logged and nothing plays.
