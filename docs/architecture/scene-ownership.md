# Scene ownership and Inspector authoring

The [script ownership guide](script-ownership.md) describes the subsequent script cleanup.

This contract replaces the root-component and generated fixed UI arrangements described in older foundation documents. The refactor preserves gameplay and visible interface behavior. The [audit and approved decisions](scene-hierarchy-audit.md) explain its scope.

## Gameplay hierarchy

InGame and Sandbox use the same `Assets/Prefabs/Gameplay/Gameplay.prefab`:

```text
Gameplay                         GameplayScene: explicit composition references
  Systems
    Session                      MotionCommotionSession
    Simulation                   SimulationController
    Attempt                      LevelAttempt
    Navigation                   SceneNavigator
  World
    GrayBall                     BallBody, Rigidbody2D, circular collider
      Visuals                    BallAppearance, SortingGroup
        BodyFill / BodyMask / Shine / Outline / Face
    LevelRoot                    Environment instance appears here during Play
    HarnessGeometry              Sandbox mechanics geometry
  Cameras
    BackgroundCamera
    PhysicsCamera                OrbCamera, Camera, AudioListener
  UI
    Canvas                       UIManager, UiTemplateScope
      GameplayContent            BlockWorkspace, GameplayLayout
        BlocksPanel
          Palette/Viewport/Content
        ActivePanel
          Program/Viewport/Content
        WorldHUD                 GameplayWarnings
          Controls               SimulationHUD, CameraToolbar
          VisibilityMenu
        DragLayer
      Modals
        SettingsModal            SettingsPanel
        HintModal                HintPanel
        OutcomeModal             OutcomePanel
        ControlsModal            ControlsReference
        EquationEditorModal      EquationEditor
  Input
    EventSystem
  Audio                          FeedbackAudio, MusicPlayback
    UIAudio                      AudioSource
    ClickVoice2 / 3 / 4           Independent pitched clicks
    GameplayAudio                AudioSource
    OutcomeAudio                 Scheduled Win
    MusicA / MusicB               Music AudioSources
  Diagnostics                    VerificationTelemetry
```

Transform parents describe object ownership, not arbitrary groups of scripts. An attempt controller does not own the level geometry's transform. `LevelAttempt.environmentRoot` names its instantiation destination explicitly.

## Title hierarchy

```text
Title
  Systems
    Navigation                   SceneNavigator
  UI
    Canvas                       TitleScreen
      TitleView
      SelectionView
  Input
    EventSystem
  Audio                          FeedbackAudio, MusicPlayback, AudioListener
    UIAudio
    ClickVoice2 / 3 / 4
    GameplayAudio
    OutcomeAudio
    MusicA / MusicB
  Diagnostics                    VerificationTelemetry
```

TitleScreen only changes title/selection visibility and focus. Existing level-editor navigation is retained. Scene replacement destroys scene-local systems; no persistent global manager is introduced.

## Responsibility boundaries

| Owner | Responsibility |
| --- | --- |
| GameplayScene | Explicit subsystem references; connects pending-edit commits to Run and reset notification to camera reset. |
| MotionCommotionSession | Program, execution, validation, simulation clock, reset and attempt coordination. No UI or camera component lookup. |
| SimulationController / BallBody | Manual physics stepping / ball physics state. Formula arithmetic remains in the Unity-independent Core assembly. |
| UIManager | Modal visibility, focus restoration/trapping, and content interaction gating. |
| GameplayLayout | Sidebar visibility and viewport layout; cancels an active drag before reflow. |
| BlockWorkspace | Coordinates palette/program changes and per-level variants. Its owned BlockPresentation renders views; WorkspaceDragDrop handles gestures. |
| SimulationHUD | Both Run buttons, pause/resume, reset/clear, and the authored timer display. |
| CameraToolbar | Center-camera button state and requests. OrbCamera owns camera behavior. |
| OutcomePanel | Result labels, action ordering, retry/navigation requests and winning camera framing. |
| SettingsPanel / HintPanel | Their own controls, navigation requests and hint content. |
| ControlsReference | Selects authored pages and updates scroll/focus. Does not rebuild reference rows. |
| EquationEditor | Equation-edit interaction and dynamic mathematical content. Its toolbar, operation popup and time-choice controls are serialized. |
| FeedbackAudio | Sound cue subscriptions, optional clips, and Inspector events. No effects on simulation state or time. |
| VerificationTelemetry | Reads explicitly referenced systems and the scene root for development verification. It does not own them. |

Avoid sibling `GetComponent` dependencies between subsystems and unrestricted scene searches to recover missing wiring. Component lookups on a local button, icon or physics object are appropriate. A manager's location must not determine which unrelated objects it can discover.

## Editing the interface

Shared fixed UI lives in these nested prefabs under `Assets/Prefabs/UI`:

- `GameplayUI.prefab` and `TitleUI.prefab`.
- `WorldHUD.prefab`.
- `SettingsModal.prefab`, `HintModal.prefab`, `OutcomeModal.prefab`, `ControlsModal.prefab`, `EquationEditorModal.prefab`.

Their scene-level system references are bound in the enclosing Gameplay prefab or Title scene. A UI source prefab intentionally cannot reference an arbitrary scene's session or audio component. Open the enclosing asset to inspect those bindings.

Permanent buttons, tabs, reference pages, timer, warnings, operation menu and palette headings exist before Play Mode. Runtime code changes data, layout, visibility or enabled state. It does not construct the fixed interface.

Blocks, mathematical terms, fields and drag previews have variable counts. They instantiate the authored `BlockCard` and widget prefabs. `Assets/Settings/Gameplay/UITemplates.asset` references Container, Label, Button, NumericInput and DirectionTooltip templates. UiTemplateScope supplies those templates and the scene's audio reference to dynamic views. Change source prefabs rather than temporary Play Mode instances.

The old Generate foundation / Upgrade UI commands were retired because they could overwrite manual changes. Build Web proof and verification remain available. The completed Editor migration helpers were removed during script cleanup; their source remains in Git history.

## Adding sound by hand

1. Open the Gameplay prefab for shared gameplay sounds, or Title scene for title sounds.
2. Select `Audio` and inspect FeedbackAudio's Sounds list.
3. Assign a clip and volume to a named cue. Leave other clips empty for silence.
4. Optionally configure that cue's On Triggered UnityEvent to call another component. It fires even when no clip is assigned.
5. UIAudio and ClickVoice2–4 play independent pitched clicks. GameplayAudio plays orb voices, including GotIt and Lose; OutcomeAudio schedules Win immediately after GotIt. MusicPlayback owns MusicA/MusicB. Each scene retains one AudioListener. Clips start through their owners, not Play On Awake.

| Cue | Trigger |
| --- | --- |
| Button | An enabled ordinary button is activated. |
| BlockPlaced | Successful insertion, reorder, nesting or direction attachment. |
| BlockRemoved | Successful removal, return to Blocks, or Direction unlink. |
| Run | A valid program starts. |
| Pause / Resume | Explicit playback pause/resume succeeds. Opening a modal pauses silently. |
| Reset / Clear | Reset is requested / a nonempty editable program is cleared. |
| EquationConfirmed | A new equation variant is added. |
| Won / Lost | A level attempt reaches that outcome. Sandbox expiration has no loss cue. |

Buttons whose actions emit semantic cues suppress their generic Button event but still play a menu click. Rebuilding a view, invalid drops, rejected Run requests and duplicate equation confirmation do not emit success cues. BallBody reports impact speed; FeedbackAudio owns the Hurt threshold, cooldown and voice selection. See the [sound-effects rules](../design/sound-effects.md).

For a new ordinary button, add ButtonFeedback and assign the scene's FeedbackAudio reference and Button cue. Gameplay UI instances can also inherit that audio reference from UiTemplateScope. For a button whose operation already emits a semantic cue, select None to suppress the duplicate generic event while retaining the menu click. Add the component to a reusable button source prefab when the button will be instantiated dynamically.

Audio subscriptions are removed on disable and restored on enable. Sound playback never advances physics or inserts program delays. All eleven sound effects and the three music tracks are assigned in the authored Audio owners. See [music and volume](../design/music-and-volume.md) for playlist and saved volume behavior.

## Verification requirements

Preserve all existing native and browser behavioral checks. Structural tests also verify controller placement, explicit dependencies, authored fixed controls, nested prefab ownership, and a single listener/event system. Play Mode checks cover control identity across repeated openings, silent view construction, successful-only cues, repeat-safe subscriptions, and fresh scene entry.

Existing InGame camera overrides and Sandbox configuration must survive the migration. Do not regenerate either scene to make a hierarchy test pass.
