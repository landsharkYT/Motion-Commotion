# Script ownership and authoring

This guide describes the script cleanup specified in the
[approved specification](script-cleanup-spec.md). The
[scene ownership guide](scene-ownership.md) describes object placement.

## Where to make a change

| Change | Owner |
| --- | --- |
| Equation arithmetic, rearrangement forms, units or numeric rules | Assets/Scripts/Core. |
| Direction pairing, unlinking or atomic program edits | Core/ProgramEditing.cs. |
| Simulation clock, Run/Pause/Reset or attempt coordination | Runtime/Session/MotionCommotionSession.cs. |
| Physics effects and body state | Runtime/Physics/SimulationController.cs and BallBody.cs. |
| Goal regions or environment configuration | Runtime/Levels and Runtime/Configuration. |
| Palette/program coordination, variants or successful edit cues | Runtime/UI/Workspace/BlockWorkspace.cs. |
| Dynamic block cards, numeric bindings or equation sizing | Workspace/BlockPresentation.cs and BlockPresentation.Math.cs. |
| Pointer gestures, snap previews, hover or drop targeting | Workspace/WorkspaceDragDrop.cs. |
| Equation rearrangement interaction | Runtime/UI/EquationEditor. |
| Settings, results, title, toolbar or panel visibility | Runtime/UI/Screens and their authored prefabs. |
| Modal transitions, focus or modal input gating | Screens/UIManager.cs. |
| Math layout, template instantiation or procedural graphics | Runtime/UI/Shared. |
| Camera navigation input | Runtime/Physics/OrbCamera.Input.cs. |
| Camera control tuning, map gating and zoom | Runtime/Physics/OrbCamera.Controls.cs. |
| Camera follow, pan movement or recentering | Runtime/Physics/OrbCamera.cs. |
| Sound clips and cue subscriptions | Runtime/Audio/FeedbackAudio.cs and the scene's Audio object. |
| Menu loop and alternating level music | Runtime/Audio/MusicPlayback.cs and authored MusicA/MusicB sources. |
| Saved Master, Music and Sound effects levels | Runtime/Audio/AudioVolumes.cs; SettingsPanel binds the authored sliders. |
| Character sprite layers and expressions | Runtime/Presentation/BallAppearance.cs on GrayBall/Visuals; collider and Rigidbody remain on GrayBall. |

Paths in the table are relative to Assets/Scripts unless otherwise stated.

## Workspace ownership

BlockWorkspace is the scene component. It owns per-level variants and coordinates
changes to the program through the existing Core rules. It creates two ordinary
C# helpers in Awake:

- BlockPresentation owns dynamic card construction, numeric binding collections,
  layout measurements and view feedback. Its Math partial contains the related
  equation layout implementation, not a separate service.
- WorkspaceDragDrop owns one active gesture, its previews, pointer targeting and
  highlights. It requests program mutations through the coordinator.

The coordinator owns these helpers' lifetime. Disabling the workspace or
rebuilding its program cancels its gesture. Destroying the workspace releases
presentation subscriptions and its temporary palette definitions. A presentation
rebuild must not emit a successful user-operation cue.

Fixed ProgramDrop and PaletteDrop components exist on the authored GameplayUI
prefab and reference its workspace. BlockDrag, FormulaDrop, DirectionAttachment
and equation symbol handlers are created for dynamic content and bound explicitly.
Their runtime commands, inputs and pointer state are not Inspector settings.

Core remains independent of Unity. UI rendering and pointer targeting must not
duplicate program-editing rules. No helper discovers its session through a scene
search, and diagnostics do not change application state.

## Editing scripts during Play Mode

Runtime programs, workspace helpers and numeric callbacks are created at scene
startup and do not support continuing across a script-domain reload. The approved
Editor/StopPlayBeforeCompilation.cs hook exits Play Mode when compilation starts.
Press Play again after it finishes. This policy is local to this project and does
not change global Editor preferences or save live attempt edits.

## Inspector configuration

Required object references and authoring settings use private serialized fields.
Public properties expose observations; named methods represent intended changes.
Changing C# visibility does not prevent Inspector authoring. Existing serialized
names migrate through FormerlySerializedAs where necessary.

GameplayScene connects subsystem dependencies and the edit-commit operation.
Session feedback is a read-only observation. Numeric draft validity is reported
explicitly. The existing Core program model remains mutable under its established
editing contract.

Fixed interface content is edited in its prefab. Source widget prefabs provide
default components and behavior for variable-count content. The shared
Assets/Settings/Gameplay/EquationPresentation.asset controls repeated dynamic
equation typography, card padding, input sizing and interaction colors. It is
referenced by UiTemplateScope on GameplayUI's Canvas. WorkspaceSettings retains
the existing font and gameplay configuration.

Dynamic formula rendering intentionally sets the shared styles and
formula-specific geometry. Editing a default Label prefab's font size does not
override a formula's semantic text role. Edit Symbol Size, Input Size, Variable
Size or Editor Symbol Size in EquationPresentation instead. Fixed headings and
menus continue to use their authored Text values. Formula geometry constants
remain in code rather than creating an Inspector field for every coordinate.

Scene-local audio retains optional clips and Inspector events. No sound asset is
assigned or removed by this cleanup.

## File organization

UI has four shallow feature folders: Workspace, EquationEditor, Screens and
Shared. Each attachable component has a matching filename. Related ordinary
types may share a file. File count and line count are not design targets.

The existing five assemblies remain. Small local presenters and cohesive camera
behavior remain separate where their ownership is useful. There is no generic
event bus, dependency injection container or service interface per class.

Historical migration generators have been removed from the live Editor assembly.
Their source remains in commit 3d37337. Edit the current prefabs directly; do not
reconstruct the scene from the retired generators. Build Web proof remains.

## Verification

Run python3 Tools/verify-script-structure.py for component filenames, preserved
script GUIDs, retired-script references and workspace dependency boundaries.
Run python3 Tools/verify-script-preservation.py for baseline authored values and
ordering across serialized objects. Run python3 Tools/verify-layout.py for asset identities, scene/assembly inventory
and documentation links. Runtime reference and authoring checks also run in the
native EditMode suite.

Run python3 Tools/verify-unity.py against an open Unity Pipeline editor for native
tests. Build through Motion Commotion/Build Web proof, then run
python3 Tools/verify-all-web.py for the browser checks. Do not modify source during
native tests or a build, or rebuild Web output during browser verification.

ConfigurationAuthoring is test-only support for setting private authoring fields
in controlled scenarios. It does not introduce production mutation APIs.

Baseline preservation checks apply to this migration. A future approved feature
may intentionally change Core rules or authored values; update or retire the
corresponding snapshot contract rather than restoring obsolete behavior. Keep
the component ownership and reference checks in place.
