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

## Fade loops

The manager also implements `IAudioFadeService`. A fade of 0 seconds or less is the instant call.

```csharp
IAudioFadeService fades = GameAudio.Instance;

fades.PlayLoop("boss_theme", SoundCategory.Music, 1.5f);   // crossfades from the running loop
fades.StopLoop(SoundCategory.Music, 2f);                    // fades out
```

Fades run on unscaled time, so they finish while the game is paused. The outgoing loop moves to a fade voice, a copy of the category's source, so the category is free for the next loop at once. An instant `PlayLoop` or `StopLoop` cuts any fade of that category, and disabling the manager completes them.

## Variations and repeats

- **Variations:** add extra clips to an entry's `variations`. Each play picks one of the clip and its variations at random, never the same one twice in a row.
- **Repeats:** set `minInterval` (seconds) on an entry to skip plays of that id that come sooner, so a burst of hits does not stack.

## Store the settings elsewhere

Volumes are saved in `PlayerPrefs` and written to disk when the app is paused or quits. To keep them with the rest of your settings, implement `IAudioSettingsStore` and pass it to `SetSettingsStore`. If your store buffers writes, implement `IFlushableAudioSettingsStore` too: the manager calls `Flush` at the same moments. To build a settings screen, read the current values from `SettingsStore`.

## Limits

- Sound effects can overlap: they rotate through `sfxVoices` sources. When all are busy, the oldest one is reused, and its new volume and pitch also affect the sound that was still playing.
- A category plays one loop at a time. A one-shot played in a category whose loop is running keeps the loop's volume and pitch: its pitch variation is ignored, and it is never louder than the loop.
- Each category has one fade voice: starting a second crossfade before the first one ends cuts the oldest loop.
- Without a mixer, a volume change reaches the running loop and the next one-shots, not one-shots already playing.
- If an id does not exist, a warning is logged and nothing plays.
