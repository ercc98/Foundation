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
