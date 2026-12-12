# Audio

Plays sounds by id in five categories (`Ambient`, `Music`, `SFX`, `UI` and `Voice`) and remembers the player's volumes. Namespace: `ErccDev.Foundation.Audio`.

## Set up

1. Create an **ErccDev > Audio > Sound Group** per category and add its sounds: id, clip, volume and optional random variation of volume and pitch.
2. Create an Audio Mixer and expose these parameters: `AmbientVolume`, `MusicVolume`, `SFXVolume`, `UIVolume` and `VoiceVolume`.
3. Add your subclass of `AudioManagerBase` to its own top-level GameObject. [Getting started](../getting-started.md#3-add-audio-and-notifications) has one with global access.
4. Add one `AudioSource` per category, each routed to its mixer group. Assign the groups, sources and mixer.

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

## Store the settings elsewhere

Volumes are saved in `PlayerPrefs`. To keep them with the rest of your settings, implement `IAudioSettingsStore` and pass it to `SetSettingsStore`. To build a settings screen, read the current values from `SettingsStore`.

## Limits

- Sound effects can overlap: they rotate through `sfxVoices` sources. When all are busy, the oldest one is reused, and its new volume and pitch also affect the sound that was still playing.
- A category plays one loop at a time, and there are no fades.
- If an id does not exist, a warning is logged and nothing plays.

## Known issues in 2.0.1

- **Always assign the mixer.** The field is labelled optional, but leaving it empty throws an exception in the Editor. Volumes and mute also need it.
- **Do not mix loops and single sounds** in the Music, Ambient, UI or Voice categories. They share one source, so `Play` changes the volume and pitch of the loop. Play single sounds as `SFX`.
