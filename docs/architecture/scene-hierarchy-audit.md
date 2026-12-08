# Scene hierarchy and authoring audit

Status: Q1–Q12 approved. Refactor implemented; all native, browser and layout verification passed. See the [scene ownership contract](scene-ownership.md).

## Scope and constraints

Audit `Title.unity`, `InGame.unity`, the shared `Gameplay.prefab`, and the scripts that construct their runtime UI. Preserve gameplay, visible UI, timing, camera controls, equation editing, input validation, navigation, and all existing verification coverage. Sandbox shares the gameplay prefab and must remain functional. Preserve authored scene overrides and upstream level editor navigation.

The user wants meaningful object ownership, understandable Inspector attachments, and a structure suitable for manually adding sound effects.

## Findings

1. `Gameplay.prefab` places nine controllers on its root: `SimulationController`, `MotionCommotionSession`, `SceneNavigator`, `LevelAttempt`, `OrbCamera`, `BlockWorkspace`, `SimulationHUD`, `GameplayScreen`, and `VerificationTelemetry`. Physics, UI, navigation, and diagnostics share one component bucket.
2. `GameplayScreen` is the effective in-game UI coordinator. There is no `UIManager`. It owns sidebar layout, modal routing/focus, outcome presentation, camera requests, navigation and retry bindings, and warning presentation. Renaming it alone would not separate these responsibilities.
3. Same-object assumptions make hierarchy changes functional changes. Session finds the attempt, workspace, and camera with `GetComponent`; workspace finds `GameplayScreen`; camera queries screen/workspace; telemetry queries root components. These dependencies must be explicitly rewired, not replaced with unrestricted scene searches.
4. `BlockWorkspace` scans its descendants for numeric editors. Moving it to a sibling manager object would silently change validation and edit commits unless explicit view roots replace the assumed subtree.
5. Some fixed UI is constructed in lifecycle methods: HUD timer, speed warning, controls tabs/reference layout, and editor controls. These objects are not fully authorable in Edit mode. Rebuilt dynamic block instances also cannot retain hand-added changes unless those changes live in their source prefab or a binding component.
6. `TitleScreen` has a comparatively focused responsibility: switching title/selection views and their initial focus. `SceneNavigator` is separate. Root grouping and explicit references still need improvement, but Title does not need the same decomposition as GameplayScreen.
7. `GrayBall` correctly groups `BallBody`, Rigidbody2D, collider, and rendering. The Unity-independent formula/program core is a useful existing boundary. Preserve both.
8. There are no runtime `AudioSource`, `AudioClip`, or custom Inspector `UnityEvent` sound hooks in the scripts. Static Button.onClick can accept manually assigned callbacks, but dynamically constructed/rebuilt controls require reusable source-prefab hooks and semantic events for successful actions.
9. Tests and verification telemetry repeat root-component and object-name assumptions. Migrate these consumers alongside production dependencies; preserve behavioral assertions and add structural checks rather than weakening coverage to accommodate moves.
10. Editor asset generators and patchers encode the existing hierarchy and component placement. They must be updated or explicitly retired so regeneration cannot restore the old structure or overwrite manual authoring.

## Proposed ownership boundaries, awaiting answers

The current serialized UI hierarchy is:

```text
Gameplay
  BackgroundCamera / PhysicsCamera / GrayBall / EventSystem / HarnessGeometry
  Canvas
    GameplayContent
      BlocksPanel
      WorldHUD (Controls toolbar, VisibilityMenu)
      ActivePanel
      DragLayer
    SettingsModal / HintModal / OutcomeModal / ControlsModal / EquationEditorModal

Title
  EventSystem
  Canvas
    TitleView (LogoFrame/Logo, Play)
    SelectionView (Heading, OpenLevelEditorMenu, Level1–5, SelectionBack)
```

`ControlsReference` is already attached to ControlsModal and `EquationEditor` to EquationEditorModal. Preserve that local ownership. At runtime `LevelAttempt` disables HarnessGeometry and creates LevelEnvironment under its own transform. Separate environment ownership from the attempt controller when reorganizing.

- Scene composition: explicit serialized references and startup wiring; no simulation or UI presentation logic.
- Simulation/session: program execution, physics clock, reset, attempt state. No UI subtree lookup.
- World: ball, level environment, and camera rigs with components beside the objects they control.
- UI coordination: one scene-local UIManager for modal/focus and interaction gating. Panel controllers own their own presentation and controls.
- Workspace presentation: palette, Active stack, drag layer, block views and editor views with explicit roots.
- Audio presentation: Inspector-configurable clips and callbacks, observing successful presentation/gameplay events without changing simulation timing.
- Diagnostics: explicit references separate from gameplay ownership.

Use names according to actual roles. A Manager coordinates a bounded subsystem; a controller owns a view or behavior; a handler handles a specific interaction. Do not create one manager per object or a global catch-all manager.

## Approved decisions: Q1–Q5

1. Meaningful World, Systems, Cameras, UI, Input and Diagnostics grouping with explicit dependencies rather than root co-location.
2. One scene-local UIManager limited to modal/focus/input coordination, with local panel controllers. Title retains its focused view-switching controller.
3. Fixed UI becomes authored objects/prefabs. Truly dynamic blocks and equation content remain generated from reusable templates.
4. Include a small Inspector-wirable sound presentation layer. Leave actual clips and mixing for manual authoring.
5. Apply shared-prefab migration to Sandbox and update generators, telemetry, tests and documentation. Preserve all behavior and authored scene overrides; require existing checks plus structural checks.

## Approved decisions: Q6–Q10

6. Use one scene-local composition root and independent nested UI prefabs, preserving existing instance overrides and serialized references.
7. Retire destructive foundation/UI reconstruction menus after migration; retain build/verification and targeted non-destructive tools.
8. Offer serialized UnityEvent hooks and optional per-cue clips for button activation, successful block placement/removal, run/pause/reset, equation confirmation and outcomes. No clips means silence; no success audio from invalid actions or rebuilding views.
9. Keep audio scene-local with one active AudioListener, separate UI/gameplay AudioSources, and repeat-safe subscriptions without persistent global managers.
10. Keep the refactor visually identical, with no UI copy, gameplay feature or sound asset changes. Validate direct scene entry, repeat navigation, reset and modal transitions in addition to the existing tests.

The user emphasized that constructing fixed UI at runtime was an architectural mistake. Author permanent controls before Play Mode; do not merely move their construction into another runtime factory.

## Approved decisions: Q11–Q12

11. Author all fixed content, including the three Controls pages and equation operation popup with its four buttons. Reuse these through visibility, enabled states and data binding. Limit runtime UI instantiation to variable-count block/math instances and drag previews from authored templates.
12. Automatically wire one default sound cue per successful interaction: semantic actions take priority over a generic button click. Invalid actions and view refreshes emit no success cue. Preserve the ability to deliberately layer sounds manually via Inspector events. Physical collision sound behavior is outside this refactor; leave the ball authorable for later additions.

All interview decisions are settled. No new gameplay or UI wording is proposed.

## References

- [Unity: architecture as projects scale](https://unity.com/how-to/how-architect-code-your-project-scales)
- [Unity: scaling project workflows](https://unity.com/blog/scaling-workflows-lessons-from-medium-to-large-projects)
- [Unity: Inspector-configurable events](https://docs.unity.com/en-us/engine/6000.5/manual/scripting/managing-update-order/unity-events)

Unity does not prescribe these exact parent names or require a class named UIManager. This proposal applies clear ownership and Inspector authoring to this project's concrete dependencies.
