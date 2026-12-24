# Audio quick start

One page to hear a sound from a button and start your music. The details are in the [audio page](modules/audio.md).

The **Audio Basics** sample (Package Manager > ErccDev Foundation > Samples) shows the result with music, three effects and a settings screen.

## Five steps

1. **GameObject > ErccDev > Audio > Audio Manager.** Adds the manager. It creates its own `AudioSource`s when the game starts.
2. **Create > ErccDev > Audio > Sound Group.** Add an entry: write its id (`click`) and drop a clip.
3. Press **Play** in the group's Preview list to hear it. A red box tells you about duplicate ids and missing clips.
4. Assign the group to the manager's `uiGroup`. Use `musicGroup` for music and `sfxGroup` for effects.
5. Add a **Sound Player** to your Button, pick the id from the list, and call `SoundPlayer.Play` from the Button's **On Click**. Press Play.

Tick `playOnEnable` on a Sound Player to play when its object appears, for example on a popup.

## From code

```csharp
using ErccDev.Foundation.Audio;

DefaultAudioManager.Instance.PlayLoop("menu_theme", SoundCategory.Music, 1f);   // 1 s fade in
DefaultAudioManager.Instance.Play("explosion", SoundCategory.SFX);
DefaultAudioManager.Instance.SetVolume(SoundCategory.Music, 0.5f);              // saved
DefaultAudioManager.Instance.ToggleMaster(false);                               // mute everything
```

To pick an id from the list in your own components, add `[SoundId]` to a string field:

```csharp
[SoundId] [SerializeField] private string winSound;
```

## Import settings for phones

They matter more than code:

- **Music:** Load Type `Streaming`.
- **Short effects:** Load Type `Decompress On Load`, or compression `ADPCM` if you have many.
- **Everything that is not stereo on purpose:** turn on `Force To Mono`.

## Before a build

Run **ErccDev > Audio > Validate Sound Groups**. It reports duplicate ids, empty ids and missing clips in every group.
