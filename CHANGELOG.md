## [Unreleased]
	- Added the assembly ErccDev.Foundation.UI.UGUI (needs Unity UI): UiTheme, UiPalette, UiStyle, UiThemeProvider, ThemedGraphic and ThemedText, with the Create > ErccDev > UI menus
	- Added UiCanvasScaler (one canvas unit is one density-independent unit) and UiPoseLayout with portrait, compact and landscape poses
	- Added UiMotion (times and sizes of a theme), UiEntrance with eight kinds, and UiMotionSettings.Reduced
## [2.8.1] - 24 December 2026
	- Fixed TouchGamepadInput.IsConnected: the virtual gamepad of the Input System on-screen controls no longer counts as a real one
## [2.8.0] - 24 December 2026
	- Changed packaging (migration note, see MIGRATION.md): Audio is now its own assembly, ErccDev.Foundation.Audio, autoReferenced, always compiled and with no dependencies. The core assembly references it only for FoundationRoot. A consumer asmdef that references ErccDev.Foundation by name and uses any Audio type must also reference ErccDev.Foundation.Audio; Assembly-CSharp needs nothing. Scripts keep their GUIDs and the namespace is unchanged
	- Added IAudioMasterService, implemented by AudioManagerBase: master volume and mute on top of every category, with or without a mixer. PlayerPrefsAudioSettingsStore saves them (keys audio_Master_vol and audio_Master); a custom store saves them by implementing IMasterAudioSettingsStore
	- Added IAudioControlService, implemented by AudioManagerBase: PlayControlled returns an IAudioHandle to pause, resume, stop (with an optional fade) and change the volume and pitch of one sound, with an Ended event (AudioEndReason). PauseCategory and ResumeCategory pause everything in a category
	- Added IAudioPositionService, implemented by AudioManagerBase: PlayAt plays at a world position and PlayAttached follows a Transform, both returning an IAudioHandle. A loop stops when its target is destroyed or deactivated; any other sound finishes in place. SoundEntry.minDistance and maxDistance set the range of one sound (0 keeps the category source's)
	- Added IAudioFadeService, implemented by AudioManagerBase: PlayLoop with a fade (crossfades from the running loop) and StopLoop with a fade, on unscaled time
	- Added SoundEntry.variations (each play picks a random clip, never the same one twice in a row) and SoundEntry.minInterval (skips repeats of an id inside the window); defaults keep the previous behavior
	- Added IFlushableAudioSettingsStore, implemented by PlayerPrefsAudioSettingsStore: the manager flushes the store when the app is paused or quits, so a volume set from a slider is no longer lost when the OS kills the app
	- Added AudioManagerBase.StopLoop(string, SoundCategory); StopLoop by id now also matches a loop started from a variation
	- Fixed SetVolume on a muted category making it audible again; the new volume is saved and applies when the category is turned back on
	- Fixed Play in a category whose loop is running changing the loop's volume and pitch, and PlayLoop keeping the pitch a one-shot left on the source
	- Fixed volumes and mute doing nothing without an Audio Mixer: they now scale the sources. Saved volumes below 1 become audible in projects that had no mixer
	- Fixed an empty Audio Mixer field throwing in the Editor, and saved volumes not reaching the mixer at startup (SetFloat is ignored during Awake; they are applied again in Start)
	- Fixed the SFX voice pool cloning the manager when sfxSource sits on the manager's GameObject (the clones destroyed themselves and Play threw); such sources now get a new voice with a copy of their settings and Unity audio filters
	- Subclass note (CS0108, CS0114): new members on AudioManagerBase: Start, OnDisable, OnApplicationPause, OnApplicationQuit (protected virtual, overrides must call base), CategoryGain, StopLoop(string, SoundCategory), PlayLoop(string|Enum, SoundCategory, float), StopLoop(SoundCategory, float), MasterVolume, MasterEnabled, SetMasterVolume, ToggleMaster, PlayControlled, PlayAt, PlayAttached, PauseCategory, ResumeCategory and IsCategoryPaused
	- Moved the Audio tests to their own test assembly and added PlayMode tests for the above
	- Changed packaging (migration note, see MIGRATION.md): Haptics is now its own assembly, ErccDev.Foundation.Haptics, in Runtime/Haptics, autoReferenced, always compiled and with no dependencies. The core assembly does not reference it. A consumer asmdef that references ErccDev.Foundation by name and uses HapticsService or IHapticsService must also reference it; Assembly-CSharp needs nothing. Scripts keep their GUIDs and the namespace is unchanged
	- Added HapticPreset, IHapticPresetService, HapticsService.Play and the HapticFeedback component, with native feedback on iOS and Android
	- Added HapticsService.Enabled, a saved user setting (on by default) that silences Play and Vibrate
	- Changed behavior (see MIGRATION.md): an input component left without a config now creates default settings and actions and works. An assigned config is used as before
	- Added SwipeEvents, TapEvents, PanEvents, PinchEvents and TwistEvents: each gesture as UnityEvents
	- Added TouchTransform (drag, scale and rotate an object) and CameraPanZoom. PanInputSystem now implements ITouchInput
	- Added ActiveInputDevice (InputDeviceKind) and ITouchButtonInput, and in Input.UGUI TouchButton, TouchGamepadInput and TouchControlsVisibility
	- Added the VirtualJoystick, TouchButton and TouchControls prefabs and the GameObject > ErccDev > Input menu
	- Added the assembly ErccDev.Foundation.UI with SafeAreaFitter
	- Added the assembly ErccDev.Foundation.Input.Haptics with GestureHaptics
	- Added the Touch Controls sample, a touch quick start page and tests for the above
	- Subclass note (CS0108, CS0114): new members CreateDefaultConfig and OnDestroy on InputModule<T>, OnDestroy on VirtualJoystick, and StartTouch, EndTouch, IsTouching, PointerPosition and StartPosition on PanInputSystem. A subclass that replaces Awake without calling the base method gets no defaults
	- Added SaveSlots and SaveSlotInfo: Select gives SaveService and SaveStore a folder per slot, with title, date and play time for a menu. Deselect restores the previous service and store. Without slots nothing changes
	- Added background saves: IAsyncSaveService (SaveObjectAsync, SaveSOAsync, SaveAllSOAsync), implemented by JsonFileSaveService and exposed by SaveService; IAsyncSaveStore.FlushAsync, implemented by FileSaveStore; SaveStore.FlushAsync and SaveFileStorage.WriteAsync. Data is serialized during the call; compression, encryption and disk run on a worker. Pause and quit still leave everything on disk before they return
	- Added SaveService.WriteFailed (raised on the main thread when a background write or an automatic flush of SaveStore fails) and SaveStore.AutoFlushInBackground (off by default)
	- Added the Save Data window (ErccDev/Save/Save Data), in the new Editor-only assembly ErccDev.Foundation.Save.Editor: shows and deletes the save files, also compressed and encrypted ones, and never changes them by reading
	- Added the Save Slots sample, a save quick start page and tests for the above
	- Changed: the hidden SaveStoreFlusher object is now created at startup, not on the first use of SaveStore, so the first save can be a background one made while pausing
	- Subclass note (CS0108): new members SaveObjectAsync, SaveSOAsync and SaveAllSOAsync on JsonFileSaveService. A subclass that replaces the synchronous methods must replace these too, or async calls skip its logic
	- Added a ready tutorial UI in the new assembly ErccDev.Foundation.Tutorial.UGUI (needs com.unity.ugui 2.x): TutorialOverlay (dimmed screen with a hole, frame, hand, text bubble, skip button), TutorialTarget, TargetTappedCondition, TutorialDimmer, TutorialHand, the Tutorial prefab and the GameObject > ErccDev > Tutorial menu (new Editor-only assembly ErccDev.Foundation.Tutorial.Editor)
	- Added TutorialStep.targetId, handMotion (TutorialHandMotion) and textKey, all off by default, and ITutorialTextProvider with TutorialText for localized step texts
	- Added the Guided Tutorial sample, a tutorial quick start page and tests for the above
	- Changed packaging (migration note, see MIGRATION.md): Events and Services are now their own assembly, ErccDev.Foundation.Shared, in Runtime/Shared, autoReferenced, always compiled and with no dependencies. The core and Tutorial reference it, and Tutorial no longer references the core. A consumer asmdef that references ErccDev.Foundation by name and uses EventBus, FoundationEvents, IServiceContext, ServiceContext or GameContext, directly or through achievements, rewards or tutorial signatures, must also reference it; Assembly-CSharp needs nothing. Scripts keep their GUIDs and the namespaces are unchanged
	- Subclass note: new serialized fields on TutorialStep: targetId, handMotion and textKey. A subclass that already serializes a field with one of these names must rename it
	- Added DefaultAudioManager, a concrete audio manager that creates the category sources left empty (routed to the mixer group with the category's name) and has a static Instance. AudioManagerBase stays abstract and creates none
	- Added SoundPlayer: plays a sound from a Button, an animation event or OnEnable without code, through the running manager
	- Added [SoundId], which draws a string field as a searchable list of the ids in every SoundGroup
	- Changed behavior (see MIGRATION.md): loops and controlled sounds come back where they were after an audio device change or an interruption, without raising Ended. What was paused stays paused and can be resumed. AudioManagerBase.OnAudioRecovered is called after a restart
	- Changed behavior: a SoundGroup edited in Play Mode is heard, and its ids are read again when a manager starts (they were kept from the last run with domain reload off). StopLoop by id now compares ids, so it still finds a loop whose group was edited
	- Added SoundGroup.FindDuplicateIds
	- Fixed StopLoop(SoundCategory) leaving the loop alive while AudioListener.pause is on: it played again when the listener resumed
	- Added the Editor-only assembly ErccDev.Foundation.Audio.Editor: a sound group inspector with clip preview and a list of problems, and the menus GameObject > ErccDev > Audio > Audio Manager and ErccDev > Audio > Validate Sound Groups
	- Added the Audio Basics sample, an audio quick start page and tests for the above
	- Subclass note (CS0108, CS0114): new members OnEnable and OnAudioRecovered (protected virtual) on AudioManagerBase, and FindDuplicateIds and OnValidate (protected virtual) on SoundGroup. OnEnable and OnValidate overrides must call base
## [2.3.0] - 12 December 2026
	- Changed packaging (migration note, see MIGRATION.md): Tutorial is now its own assembly, ErccDev.Foundation.Tutorial, autoReferenced and always compiled, in Runtime/Tutorial. The core assembly does not reference it. A consumer asmdef that references ErccDev.Foundation by name and uses any Tutorial type must also reference ErccDev.Foundation.Tutorial; Assembly-CSharp needs nothing. Scripts keep their GUIDs and the namespace is still ErccDev.Foundation.Core.Tutorial
	- Added ITutorialEvents, implemented by TutorialRunnerBase: Started, StepStarted, StepCompleted, StepSkipped and Ended. A listener, ITutorialStepUI.Hide or condition Cleanup that throws is now logged and does not stop the tutorial
	- Added TutorialEndReason and TutorialRunnerBase.LastEndReason: Skipped only when SkipTutorial ended the tutorial
	- Added FoundationEvents.TutorialStarted, TutorialStepStarted, TutorialStepCompleted and TutorialEnded, the payload key PayloadSkipped, and TutorialRunnerBase.tutorialId / TutorialId (falls back to the save key)
	- Added TutorialRunnerBase.cloneConditions (off by default, recommended on) and CurrentCondition: each step runs on a copy of its condition, so runners that share a condition asset do not share its state
	- Added the conditions EventBusCondition, InputActionCondition and TimerCondition (ErccDev/Tutorial/Conditions), and TutorialSignal, a component that raises an EventBus event from a Button
	- Added TutorialRunnerBase.resumeFromSavedStep (off by default), ResetProgress and the overridable ResolveResumeIndex: an unfinished tutorial continues after the last step completed or skipped, found by id if the list was reordered
	- Added TutorialProgressStore (Load, Save, IsCompleted, Reset): reads or resets the progress of a tutorial without a runner. TutorialProgress gained stepIndex and stepId; existing saves still load
	- Fixed calling NextStep or SkipTutorial from a TutorialStepSkipped listener, which skipped the same step again without end
	- Subclass note (CS0108, CS0114): new members on TutorialRunnerBase: Started, StepStarted, StepCompleted, StepSkipped, Ended, LastEndReason, CurrentCondition, TutorialId, ResetProgress, ResolveResumeIndex, cloneConditions, resumeFromSavedStep and tutorialId
	- Moved the Tutorial tests to their own test assembly and added PlayMode tests for the above
## [2.2.0] - 12 December 2026
	- Changed packaging (migration note, see MIGRATION.md): Input is now its own assembly, ErccDev.Foundation.Input, autoReferenced and dependent only on the Input System; the core assembly no longer references Unity.InputSystem. InputModule<T> and IInputModule<T> move to Runtime/Input/Module with the same namespace (ErccDev.Foundation.Core.Input). A consumer asmdef that references ErccDev.Foundation by name and uses any Input type must also reference ErccDev.Foundation.Input; Assembly-CSharp needs nothing. Scripts keep their GUIDs and namespaces are unchanged
	- Added TapInputSystem (ITapInput, ILongPressInput, TapInputConfig): tap, double tap and long press with hold progress
	- Added PanInputSystem (IPanInput, PanInputConfig): one-finger pan with release velocity and flick
	- Added TwistInputSystem (ITwistInput, TwistInputConfig): two-finger rotation, can run together with the pinch
	- Added the optional assembly ErccDev.Foundation.Input.UGUI, compiled only with com.unity.ugui 2.0.0 up to 3.0 (FOUNDATION_UGUI): VirtualJoystick (IVirtualJoystickInput, VirtualJoystickConfig; fixed, floating or dynamic) and EventSystemPointerUIFilter
	- Added ISwipeDataInput.Swiped with SwipeData (positions, duration, speed, direction), implemented by SwipeInputSystem and raised after the directional event
	- Added IPointerUIFilter and the PointerUIFilter facade (SetDefault), and ignorePressOverUI on every touch config: ignores a touch that starts over UI until it is released. The uGUI assembly installs an EventSystem filter when none is set
	- Added mouse simulation of two fingers for pinch and twist (modifier + left button)
	- Added config fields, defaults keep the previous behavior: SwipeInputConfig.maxSwipeTime and minSwipeSpeed, ignorePressOverUI (off), PinchInputConfig.simulationModifier (Left Alt) and mouseSimulation. The last one is EditorOnly by default, so in the Editor the pinch now responds to Alt + left mouse button; builds do not change
	- Fixed SwipeInputSystem reading a stale position on press and release, so the first tap could be read as a swipe
	- Fixed disabling SwipeInputSystem, SteeringTouchInputSystem or PinchInputSystem during a touch: it now ends the touch (EndTouch, PinchEnded) without resolving a gesture
	- Fixed modules that share an InputAction: disabling one no longer disables the action for the others, nor one the game had already enabled. GamepadInputSystem now releases what it held when disabled. Swapping Config at runtime now disconnects the previous actions
	- Fixed PinchInputSystem jumping when a third finger is down and a tracked one lifts: fingers are followed by touch id, and a new pair ends the pinch and starts another. Fixed the IPinchInput.DeltaPixels comment: it is the change since the last PinchedIn/PinchedOut
	- Fixed SaveService.Delete (and SaveFileStorage.Delete) accepting names outside the save folder, with .. or an absolute path: it now throws an ArgumentException. Subfolders still work, and saving and loading do not change
	- Fixed NewtonsoftSaveSerializer throwing on fields that are arrays or generic collections of Unity objects or delegates, such as List<Transform>: they are now skipped, like single references
	- Subclass note (CS0108): new public member Swiped on SwipeInputSystem. No new public members on SteeringTouchInputSystem, PinchInputSystem or GamepadInputSystem
	- Added PlayMode tests for the above in their own test assemblies, and EditMode tests that keep Input standalone
## [2.1.0] - 12 December 2026
	- Changed packaging (migration note, see MIGRATION.md): Save is now its own assembly, ErccDev.Foundation.Save, with no dependency on the rest of Foundation. A consumer asmdef that references ErccDev.Foundation by name and uses any type in ErccDev.Foundation.Core.Save must also reference ErccDev.Foundation.Save; Assembly-CSharp needs nothing. Scripts keep their GUIDs and namespaces are unchanged
	- Added SaveService.Exists and SaveService.Delete through the new ISaveFileOps, implemented by JsonFileSaveService. ISaveService is unchanged: with a custom service that does not implement ISaveFileOps they warn and return false
	- Added SaveFileStorage (atomic writes, backup and recovery) and the events SaveService.FileRecovered and SaveService.FileCorrupt: when a file is unreadable, or missing after an interrupted write, its .bak is loaded and restored
	- Changed: .bak is now the previous good file. The copy of an unreadable file is .corrupt (it was .bak). An empty file now counts as unreadable for LoadSO and LoadAllSO. Games that reset progress with File.Delete must use SaveService.Delete, or the .bak brings the save back
	- Added SaveFileOptions (SchemaVersion, Migrator, Transforms) and ISaveMigrator: optional schema version in a small file header and a hook that upgrades the JSON before it is parsed. With the default options files are byte-identical to 2.0.x
	- Added ISaveTransform with GzipSaveTransform and AesHmacSaveTransform (AES-256 with an HMAC-SHA256 integrity check), and the SaveSecuritySettings asset (ErccDev/Save/Security Settings). Plain files still load after turning encryption on
	- Added ISaveSerializer, JsonUtilitySaveSerializer (default) and JsonFileSaveService(SaveFileStorage, ISaveSerializer). Subclass note: JsonFileSaveService gained the public members Storage, Exists and Delete
	- Changed: SaveObject / TryLoadObject with a primitive, string, enum, array or list now saves the value (it used to write {}). Other System types JsonUtility cannot write (Dictionary, HashSet, DateTime...) still give {}, now with a warning
	- Added the optional assembly ErccDev.Foundation.Save.Newtonsoft, compiled only with com.unity.nuget.newtonsoft-json 3.2.1 up to 4.0 (FOUNDATION_NEWTONSOFT): NewtonsoftSaveSerializer adds dictionaries, sets and polymorphism limited to the known types you list
	- Added SaveStore, ISaveStore and FileSaveStore: key-value data cached in memory and written on Flush, on pause, on quit (SaveStoreFlusher) and optionally every AutoFlushInterval seconds
	- Rewrote the saving guide and added PlayMode tests for the above, in their own test assemblies
## [2.0.1] - 11 December 2026
	- Documentation release: no runtime, editor or API changes since 2.0.0
	- Added package documentation (Documentation~): setup guide, architecture, saving guide, design decisions and one page per module, linked from the README. The Audio, Input, Loader and Pooling pages list the known issues and how to avoid them
	- Fixed MIGRATION.md: moving SettingsData / PlayerProfileData to a game namespace changes their save key, so data saved with 1.5.0 or newer was not loaded. The guide now includes a one-time key conversion, explains how to re-point existing assets instead of recreating them, and how to react to a completed tutorial step without CompleteStep()
	- Fixed README.md: added the gamepad module, removed the mention of prefabs the package does not ship, documented how saved ScriptableObjects are identified and the develop/main branch flow
	- Added documentationUrl and changelogUrl to package.json
## [2.0.0] - 11 December 2026
	- BREAKING (see MIGRATION.md): removed what 1.8.0 deprecated: GameEvents, ICollectible, SettingsData, PlayerProfileData, TutorialManagerBase and TutorialTriggerStepBase (use GameSessionController / EventBus, the "Deprecation Templates" sample and TutorialRunnerBase)
	- BREAKING: IAchievementContext and ITutorialContext are removed; IAchievementCondition/AchievementCondition/AchievementDefinition.Initialize, IReward/Reward.Grant, ITutorialCondition/TutorialCondition/TutorialStep.Initialize and ITutorialManagerConfig.SetContext now take IServiceContext. GameContext is a plain ServiceContext with a fluent Add, and TutorialContext (same body) is now [Obsolete] and removed in 3.0, and the namespace cycle between Core.Services and Achievements/Tutorial is gone
	- BREAKING (namespaces, scripts keep their GUIDs): Reward and IReward move from Core.Achievements to Core.Rewards (Core/Rewards); GameDataServiceBase moves from ErccDev.Foundation.Services to Core.Save (Core/Save); ErccDev.Foundation.Pause becomes ErccDev.Foundation.Core.Pause
	- BREAKING (packaging): package.json no longer declares com.unity.cinemachine or com.unity.addressables. ErccDev.Foundation.Cameras is gated by Cinemachine 3.1.6 up to 4.0 (FOUNDATION_CINEMACHINE) and ErccDev.Foundation.Loader / .Bootstrap by Addressables 2.7.4 up to 3.0 (FOUNDATION_ADDRESSABLES) through versionDefines + defineConstraints: they compile only when the game installs the package. Add the packages to your own manifest if you use camera shake, SceneLoader or the splash
	- Removed the tests of the removed types and added an EditMode test for the assembly gating; the "Deprecation Templates" sample stays as the home of the copy-paste replacements
## [1.8.0] - 11 December 2026
	- Deprecated (warnings only, nothing removed or changed at runtime; all will be removed in 2.0, see MIGRATION.md): GameEvents (use GameSessionController.SessionStarted/SessionEnded, or your own EventBus event names), ICollectible, SettingsData and PlayerProfileData (copy the templates from the new "Deprecation Templates" sample), TutorialManagerBase and TutorialTriggerStepBase (use TutorialRunnerBase)
	- Added to TutorialRunnerBase so it covers TutorialManagerBase, all off by default (today's behavior): stepsWaitForNextStep (StartTutorial starts nothing and each step begins on NextStep(), also after a completed step; SkipTutorial while waiting ends it; IsRunning stays true while waiting), tutorialMover (activated on StartTutorial, deactivated after the end) and disableOnEnd + endDisableDelay (default 6 s). In gated mode NextStep is ignored while a step is active. TutorialRunnerBase gained a protected virtual OnDisable (finishes a pending mover disable); a subclass declaring OnDisable must override it and call base. Subclass note: a subclass declaring a member with one of these names needs new/rename (CS0108)
	- Not deprecated yet because games must name them in overrides, so there is no warning-free path before 2.0: IAchievementContext and ITutorialContext (Initialize/Grant/SetContext). Direct 2.0 change, listed in MIGRATION.md
	- Added the "Deprecation Templates" sample (Samples~/DeprecationTemplates, declared in package.json): ICollectible, SettingsData and PlayerProfileData under ErccDev.Foundation.Samples.Templates
	- Added MIGRATION.md: before/after for each deprecated type and the planned (not yet applied) 2.0 breaking changes
## [1.7.0] - 11 December 2026
	- Changed packaging (migration note): Cinemachine and Addressables are no longer referenced by the core ErccDev.Foundation assembly. New module assemblies, all autoReferenced and in the same folders (scripts, namespaces and GUIDs unchanged): ErccDev.Foundation.Cameras (Cinemachine), ErccDev.Foundation.Loader (Addressables) and ErccDev.Foundation.Bootstrap (Loader). A consumer asmdef that references ErccDev.Foundation by name and uses SceneLoader/ISceneLoader, CameraShakerBase or SplashScreenControllerBase must now also reference ErccDev.Foundation.Loader, .Cameras or .Bootstrap; assemblies relying on auto-referencing (Assembly-CSharp) need nothing. The dependencies stay in package.json until 2.0
	- Added FoundationRoot (Core/Bootstrap): drop-in bootstrap that wires EventBus, Save, Notifications, Audio and Loader in that order, only the slots that are assigned, reusing any service that already exists (never duplicates a scene or lazy singleton). The loader slot is a plain GameObject, so core does not reference the Loader assembly. Optional auto-create from Resources/FoundationRoot, off by default (FoundationRoot.AutoCreate)
	- Added IdValidator (Core/Validation): duplicate-id detection for CollectionCatalog entries and achievement definitions. CollectionCatalog and AchievementManagerBase now warn about duplicates in OnValidate
	- Added the ErccDev.Foundation.Editor assembly (editor-only) with the menu items ErccDev/Foundation/Create Foundation Root and ErccDev/Foundation/Validate Catalogs and Achievements
	- Added the "Quick Start" sample (Samples~/QuickStart, declared in package.json): FoundationRoot, notifications, a collection and input
	- Added PlayMode tests for the above and an EditMode test assembly (Tests/EditMode, ErccDev.Foundation.Editor.Tests) covering the editor menu items
## [1.6.0] - 11 December 2026
	- Added IServiceContext + ServiceContext (Core/Services): shared type-keyed service registry. IAchievementContext and ITutorialContext now inherit IServiceContext (TryGet/Get signatures unchanged) and the new GameContext (Core/Services) implements both, so one context serves Tutorial, Achievements, Collection and Rewards. TutorialContext now derives from ServiceContext (its fluent Add still returns TutorialContext) and does not depend on Achievements; a custom implementer of either context interface keeps compiling
	- Added IPersistentCondition (SaveState/LoadState): optional condition capability. AchievementProgress gained conditionStates (older saves load with it empty) and AchievementManagerBase saves/restores each locked achievement's state by id through SaveService: on unlock, whenever Evaluate() sees a change, and on destroy. EventCountCondition implements it, so counts survive between sessions
	- Added AchievementManagerBase.saveInterval (seconds, default 5): partial-progress saves are debounced so autoEvaluate does not write on every counted event
	- Hardened: debounced achievement progress also flushes on a timer, EventCountCondition persists negative counts, Factory.Recycle skips OnRecycled for an already inactive instance, TutorialRunnerBase skips unassigned step slots
	- Added IProgressNotifier (ProgressChanged) and the opt-in AchievementManagerBase.autoEvaluate flag (default false = today's behavior): when on, a condition that reports progress triggers Evaluate(). EventCountCondition implements it
	- Added ISceneLoadEvents (LoadStarted, Progress(float 0..1), LoadCompleted), implemented by SceneLoader for string and Addressables loads and reloads. LoadCompleted also fires when the load failed; a request ignored because another load runs raises nothing. IsLoading is already false inside LoadCompleted
	- Added IPoolable (OnSpawned/OnRecycled), called by Factory.Spawn (after activation) and Factory.Recycle (before the pool deactivates it) when the instance has one (root component only)
	- Changed ObjectPool<T>: now backed by UnityEngine.Pool.ObjectPool; same public API (prewarm, inactive instances, uncapped, double Release tolerated). Reuse order is now up to UnityEngine.Pool (documented as stack-like, not guaranteed; was FIFO)
	- Added IHapticsService + HapticsService (Core/Haptics): static facade with SetDefault. The default vibrates via Handheld.Vibrate on Android/iOS and does nothing elsewhere. CameraShakerBase now vibrates through it; its vibrateMobile field is now serialized on every platform (it was mobile-only) and only the default service restricts it to mobile
	- Added IAudioSettingsStore + PlayerPrefsAudioSettingsStore (default, same audio_{cat}_vol / audio_{cat} keys, so saves keep loading), AudioManagerBase.SettingsStore and SetSettingsStore(store) (null restores PlayerPrefs; re-applies the values to the mixer)
	- Added TutorialRunnerBase: generic step sequencer (steps + optional ITutorialStepUI), advances on its own, optional autoStart, NextStep/SkipTutorial obey TutorialStep.skippable (CanSkip), optional persistence via saveKey (TutorialProgress; a finished or skipped tutorial does not start again). No mover or arrow. TutorialManagerBase is unchanged apart from the skipped event below
	- Added FoundationEvents.TutorialStepSkipped (payload PayloadId = stepId), raised by TutorialRunnerBase and by TutorialManagerBase when a step is skipped (NextStep past an unfinished step, SkipTutorial)
	- Subclass note (CS0114/CS0108): new protected virtual AchievementManagerBase.RestoreConditionStates(), CaptureConditionStates(), OnApplicationPause(bool) and OnApplicationFocus(bool) on AchievementManagerBase (overrides must call base) plus the protected FlushProgress(); new public AudioManagerBase.SettingsStore and SetSettingsStore, SceneLoader.LoadStarted/Progress/LoadCompleted events. AchievementManagerBase.SaveProgress (already protected virtual) is now also called when persistent progress changed: debounced by saveInterval (default 5 s, 0 = every change) from Evaluate(), and flushed on unlock, pause, focus loss and destroy. TutorialRunnerBase.NextStep means skip-if-skippable (TutorialManagerBase.NextStep does not check skippable). A subclass that already declares a member with one of these names needs override/new (or a rename)
	- Added PlayMode tests for the above
## [1.5.0] - 11 December 2026
	- Added FoundationEvents (Core/Events): constants for the package's EventBus events (AchievementUnlocked, CollectionEntryDiscovered, CollectionCompleted, NotificationShown) and payload keys (PayloadId, PayloadCount, PayloadTitle); Achievements, Collection and Notifications use them (wire values unchanged)
	- Added editor-only OnValidate wiring warnings (protected virtual on the base classes: NotificationViewBase, AchievementManagerBase, TutorialManagerBase, TutorialTriggerStepBase; private on CollectionRewardGranter, AchievementNotificationSource, CollectionNotificationSource) when a MonoBehaviour slot does not implement its interface. A subclass declaring its own OnValidate should call base.OnValidate()
	- Added static-state resets (RuntimeInitializeOnLoadMethod, SubsystemRegistration) for EventBus, SaveService, NotificationService, GameEvents, SceneLoader.Instance, GameDataServiceBase and AudioManagerBase, so Enter Play Mode without domain reload starts clean
	- Changed EventBus: StartListening now creates the DontDestroyOnLoad bus when none exists (listeners registered before any Awake, e.g. EventCountCondition from AchievementManagerBase.Awake, were silently dropped before). A scene bus that wakes later destroys itself and the first one wins; Trigger with no bus is still a no-op
	- Changed EventBus.Trigger: each listener runs in its own try/catch (Debug.LogException) so one failing listener no longer stops the rest; dispatch iterates a snapshot, so unsubscribing during a trigger is safe
	- Changed SaveService: the default JsonFileSaveService is created on first use instead of at type load (no persistentDataPath access or directory creation until needed)
	- Changed JsonFileSaveService.SaveAllSO: entries are now keyed by SO name + type (repeats get a #n suffix), so reordering the list no longer loads data into the wrong object; the legacy index list is still written alongside, so older package versions can read the file. LoadAllSO uses the keys when present and falls back to list order for legacy files
	- Added ISaveKeyProvider (Core/Save): optional stable key for ScriptableObjects in SaveAllSO/LoadAllSO; objects that share name and type without one are matched by list order (with a warning)
	- Fixed JsonFileSaveService: corrupt or unreadable JSON no longer throws: TryLoadObject returns false, LoadSO/LoadAllSO leave the data untouched, all with a warning and a .bak copy of the file
	- Fixed SplashScreenControllerBase.LoadNow to use SceneLoader.Instance (as ISceneLoader) instead of FindAnyObjectByType, keeping the SceneManager.LoadScene fallback
	- Added PlayMode tests for the above
## [1.4.0] - 11 December 2026
	- Added SceneLoader.IsLoading (read-only): true while a load/reload runs; requests made meanwhile are ignored with a warning
	- Added NotificationService.DefaultChanged event and NotificationService.ClearDefault(service) (restores the null object only if the service is the current default)
	- Added AudioManagerBase.ApplyVolume (protected) and OnDestroy (protected virtual, overrides must call base): push a volume to the mixer without persisting it
	- Added protected virtual OnDisable to NotificationManagerBase (overrides must call base.OnDisable() or ClearDefault never runs)
	- Fixed AudioManagerBase: Toggle(cat, false) and the startup restore no longer overwrite the persisted volume with 0 (Toggle(true) restored a muted category forever). Duplicate managers destroy themselves (keep the manager on its own GameObject)
	- Changed AudioManagerBase one-shots: PlayOneShot no longer squares the entry volume (volumeScale 1), so SFX/UI/voice play louder than before; re-tune your entry volumes if you compensated
	- Changed NotificationManagerBase: a disabled manager no longer receives facade notifications (it unregisters; they go to the null object)
	- Renamed Core/Animations/IAnimationEventDisable.cs to IAnimationDisabler.cs to match its type (GUID and type name unchanged)
	- Fixed SceneLoader: reloading the only loaded scene no longer throws (UnloadSceneAsync returns null), every AsyncOperation is null-checked, and Single loads clear stale Addressables handles
	- Fixed Notifications: NotificationViewBase follows the NotificationService default when it changes (a view enabled before the manager no longer stays on the null object); NotificationManagerBase resumes its queue when re-enabled mid-toast and unregisters on disable
	- Fixed TutorialManagerBase: NextStep past the last step is a no-op, ui and tutorialMoverPrefab are null-guarded, and an uncompleted step is cleaned up (and skipped) before the next one starts
	- Fixed Factory.Recycle to re-parent the instance back to the factory (local values kept); CameraShakerBase vibrate attributes no longer attach to the perlin field outside mobile and a profile shake vibrates once; SettingsData.Clamp covers every volume; SwipeInputSystem ignores config changes while disabled; corrected the IPinchInput DeltaPixels doc comment
	- Removed unused cross-module usings from GameSessionController and ITutorialManagerConfig
	- Added PlayMode tests for the above, including the first Tutorial and Data tests
## [1.3.1] - 29 September 2026
	- Fixed SteeringTouchInputSystem anchoring a touch at a stale position (screen origin on the first touch, the previous lift point after that): press/release now read the position from the pointer device that raised the press instead of the position action, which may not have processed the same event yet. Works for any Pointer binding (Touchscreen, Mouse, Pen); mouse behaviour is unchanged
	- Added InputTestFixture-driven PlayMode tests (SteeringTouchPressPositionTests) covering first touch, a second touch at a new point, and mouse press
## [1.3.0] - 12 August 2026
	- Added Gamepad input (Input/Gamepad): controller reader built on the New Input System, a drop-in InputModule<GamepadInputConfig> sibling to the touch/swipe/pinch systems
	- Segregated contracts by concern: IGamepadSticksInput (Move/Look with radial dead zone + IsConnected), IGamepadButtonsInput (position-based face/shoulder buttons, ButtonPressed/Released + IsPressed), IGamepadTriggersInput (analog LeftTrigger/RightTrigger 0..1 + held flags), IGamepadDpadInput (directional events + IsUp/Down/Left/Right)
	- GamepadButton enum names buttons by physical position/role (South/East/West/North, shoulders, plus Start/Select menu buttons) so the API stays controller-agnostic across Xbox/PlayStation
	- GamepadInputConfig authors all InputActionReferences plus stick dead-zone, trigger and D-pad thresholds; D-pad reuses the AxisState edge-trigger idiom from the steering touch system
	- Added matching PlayMode tests (Tests/PlayMode/Input/Gamepad) covering stick dead-zone rescaling, trigger thresholds, D-pad diagonals, and button press/release state + events
## [1.2.0] - 10 June 2026
	- Declared InputSystem (1.18.0) and Cinemachine (3.1.6) as package dependencies so the package compiles in any consumer project (previously referenced by the asmdef but undeclared)
	- Renamed the PlayMode test assembly from "Editor" to "ErccDev.Foundation.Tests" (meta GUID preserved); test asmdef now also references Unity.Cinemachine
	- Aligned the Runtime asmdef rootNamespace to "ErccDev.Foundation" so newly created scripts get the correct default namespace
	- Added PlayMode tests for previously-untested modules: PauseService, InputModule<T> base, CameraShakerBase, AchievementManagerBase, and SwipeInputSystem
	- SwipeInputSystem: extracted the tap/swipe decision into a private ResolveGesture seam (behavior-identical) so the gesture logic is testable without simulating input
## [1.1.0] - 05 June 2026
	- Added CollectionCatalog (Core/Collection): one authored SO holding every CollectionEntryDefinition — the single source of truth shared by the manager and any game-side consumer
	- CollectionCatalog exposes Entries/Count, Get(id)/Get<T>(id)/TryGet, Invalidate(), and an editor-only "Refresh From Project" context menu
	- Moved UnlockCollectionEntryReward into the Collection module (bridges Achievements -> Collection; guid preserved)
	- BREAKING: CollectionManagerBase no longer holds a List<CollectionEntryDefinition> entries; assign a CollectionCatalog instead (Find/TotalCount/completion read the catalog)
	- Added Pinch input (Input/Pinch): two-finger recognizer reporting fingers moving closer/apart
	- IPinchInput + PinchInputSystem expose PinchedIn/PinchedOut events plus Scale/DeltaPixels/Midpoint for zoom mapping
	- PinchInputConfig sets the DPI-scaled jitter threshold and whether extra fingers are ignored
	- Added Notification system (Core/Notifications): generic in-game toast queue for unlocks
	- INotificationService + NotificationManagerBase show one notification at a time honoring per-toast duration
	- Static NotificationService facade pushes any notification (rewards, level-ups...) in one line
	- Abstract NotificationViewBase lets games skin the popup; the Foundation ships no visuals
	- Optional, removable source bridges (AchievementNotificationSource, CollectionNotificationSource) keep the core decoupled from achievements/collections
	- Added Collection system (Core/Collection): persistent compendium/album of unique entries
	- CollectionProgressData ScriptableObject saved through the Foundation save system
	- Engine is reward-agnostic; optional CollectionRewardGranter grants Reward assets via the OnDiscovered event
	- CollectionCompletionCondition bridges to Achievements
## [1.0.3] - 01 June 2026
	- Added BillboardScript
	- Added ITouchInput
	- Added Pause Services
	- Added Tutorial scripts
	- Added Achievements and Rewards system (Core/Achievements)
	- Modified some scripts and directories for a better nomenclature
## [1.0.2] - 11 November 2025
	- Added unit test and audio, input  and loader scripts
## [1.0.1] - 10 November 2025
	- Added Animations, events, factories, gameplays and pooling scripts
## [1.0.0] - 10 November 2025
	- Initial Version
