# Motion Commotion

Current equation-editor checkpoint and remaining verification: [continuation note](docs/design/equation-rearrangement-continuation.md).


Current numeric editing and speed-cap contract: [input validation](docs/design/input-validation.md). This supersedes earlier numeric draft and kick-budget rules.
Unity 6000.4.0f1 physics teaching game built around editable equation blocks. Teammates own the final five level designs. Level 1 currently opens a replaceable gap-crossing fixture.

See the [project layout guide](docs/architecture/project-layout.md) for contributor destinations and the [standalone equation contract](docs/design/standalone-equation-actions.md) for the latest approved equation behavior. The pass 1 and pass 2 specifications record earlier baselines.

## Current equation contract

All five equations must join Active as standalone commands. Velocity replaces velocity; acceleration sets an ongoing acceleration alongside gravity; position places the orb instantly. Force remains a single kick, and Weight remains a gravity-setting command. Nested formulas supply values without executing these actions.

The runtime implements these approved meanings, and verification passed. Each directed action requires its own immediately preceding Direction. Position uses the captured starting point as its origin and rejects solid destination overlaps. Do not restore the old nested-only restriction. See the [contract and implementation status](docs/design/standalone-equation-actions.md).

## Open and play

Open `Assets/Scenes/Application/Title.unity` and press Play. Select PLAY, then tile 1. The other four tiles are locked placeholders.

Blocks and Active are independently collapsible left sidebars. Their edge chevrons close them; the world's hamburger menu reopens them. The camera follows the orb. Scroll over the map or use a two-finger pinch to zoom. World execution controls remain accessible when both sidebars close.

Drag equations and Wait into Active. Attach Direction to an equation’s Direction dock, or drop a directed equation into an empty Direction cap. The blue cap and equation move, reorder and delete together. Its unlink control removes only Direction. Edit the inline values; the arrow follows the angle, with 0° right and 90° up. Each directed equation needs its own Direction. Compatible equations nest into input sockets. Drag a command back to Blocks to delete it; drag a nested formula back to remove that formula. The Active workspace scrolls vertically; compact cards fit its width.

Physics advances continuously after Run, during Wait and after the command queue ends. Wait delays following instructions. The attempt budget defaults to min(5 seconds + 1 second per top-level block, 60 seconds) plus all effective Wait durations; Workspace settings and optional LevelDefinition overrides expose these values in the Inspector. Force applies a single kick using `impulse = force × 0.1 seconds`. The orb starts at 1 kg; editing an equation's mass input changes the actual physical mass and synchronizes the other mass fields. Standalone W = mg changes gravity without a kick; nested W = mg supplies a force value.

Reach the forgiving goal region above any colored target segment to win. Any part of the ball overlapping the region counts; a valid Position or Displacement teleport destination wins immediately. Teleport paths alone do not count. Falling below the fixture boundary or reaching the simulation deadline without reaching the goal fails. A kick without Wait applies immediately and the ball continues moving. Reaching the goal on the final allowed step wins. Failure shows Try again with Retry and Level Select. Success shows Level complete with Level Select and Replay. Retry and Replay retain the program and edited starting configuration; selection reentry starts fresh. See the [goal-region contract](docs/design/win-zone-forgiveness.md) for bounds, teleport rules and arrival edge cases.

Settings and Hint pause a running attempt. Settings > Controls opens a scrollable reference with Mouse & Keyboard, Trackpad, and Touch tabs. Back or Escape returns to Settings. See the [menu contract](docs/design/outcome-and-controls-menus.md#exact-ui-copy-proposal). Closing either leaves it paused until Resume. The volume slider remains disabled. Equation pencils appear only in Blocks and open the symbolic equation editor. Rearrange using supported variable/term drags, choose an inverse operation, and use Swap to isolate the output on the left. Confirm adds a reusable level-local variant; Undo and Reset affect only the editor draft. Textures, audio, scoring, progression, and the level editor remain deferred. See the [rearrangement contract](docs/design/equation-rearrangement.md#consolidated-approved-contract) for all 18 forms, new output effects, mass sequencing and time-branch edge cases.

`Assets/Scenes/Testing/Sandbox.unity` exercises the shared interface and mechanics with its primitive test chamber and the same simulation deadline, without a level-failure screen.

The grid tile on Level Select opens the Level Editor menu (`LevelEditorMenu.unity`). It lists every level file in `Assets/Scenes/Application/Resources/LevelFiles`, shows the selected level's description, preview and creator, and offers Edit selected level and New level. Files that fail validation are listed with their errors. Edit the menu in `Assets/Prefabs/UI/LevelEditorMenuUI.prefab` and each list row in `LevelListRow.prefab`.

Both buttons open the level editor (`LevelEditor.unity`). The side panel edits the level's name, creator, description, notes and preview art key, and the selected object's position, size, colour (hex) and art key. Add object places a 2 × 1 rectangle in the middle of the view. Drag an object with the left mouse button to move it; it snaps to 0.25 units. Drag empty space, or drag with another button, to pan; scroll to zoom; Fit view frames every object. Save writes `Assets/Scenes/Application/Resources/LevelFiles/<name>.json`, checked with the same reader the menu uses; the file name comes from the level name on the first save and stays the same afterwards. Back asks again before discarding unsaved changes. Saving works in the Unity Editor only, because level files are part of the project. See the [level JSON format](docs/design/level-json-format.md). Edit the editor's interface in `Assets/Prefabs/UI/LevelEditorUI.prefab`, each object-list row in `LevelObjectRow.prefab`, and how objects are drawn in `Assets/Prefabs/LevelEditor/LevelObject.prefab`.

## Change configuration and content

- `Assets/Settings/Gameplay/Workspace.asset` controls physical defaults, maximum actual speed, simulation step, simulation budget, font, and palette definitions.
- `Assets/Data/Levels/PlaceholderLevel.asset` references the replaceable environment, spawn, camera settings, fall boundary, optional simulation-budget override, and conceptual hint.
- `Assets/Prefabs/Levels/GapFixture.prefab` contains the platforms and landing surface reference. Its LevelEnvironment component exposes Goal Horizontal Padding and Goal Height, with defaults of 0.25 m and 1 m. The green Scene-view outline shows the success region without changing solid collisions.
- `Assets/Prefabs/Gameplay/Gameplay.prefab` supplies shared mechanics and the player interface.
- `Assets/Prefabs/UI/BlockCard.prefab` supplies compact block presentation.
- `Assets/Data/Blocks` contains named command/formula definitions. The player palette shows Direction, the five equations, and Wait.

The supplied title reference is copied into `Assets/Textures/TitleReference.png` for the temporary logo. The title crops out the baked button and places its own functional PLAY control.

The [numeric validation contract](docs/design/input-validation.md#approved-implementation-contract) defines decimal editing, per-quantity constraints, and motion clamping. Large valid inputs remain unchanged; reaching the actual-speed cap shows a red warning and play continues. Historical pass 1 kick budgets no longer apply.

## Edit the scenes and UI

The interface is authored in nested prefabs under `Assets/Prefabs/UI`. Controllers live beside their owned views and systems. The [scene ownership guide](docs/architecture/scene-ownership.md) shows both hierarchies, prefab boundaries, and how to assign sound clips and Inspector events.

Fixed UI exists before Play Mode. Changing block stacks and mathematical content instantiate authored templates. Edit source assets rather than temporary runtime instances. Destructive foundation/UI reconstruction commands have been retired so they cannot erase manual authoring.

## Verify

With the project open in Unity:

```sh
python3 Tools/verify-layout.py
python3 Tools/verify-unity.py
```

To build and check the actual browser player:

```sh
unity command --detach 'editor invoke_menu' --path 'Motion Commotion/Build Web proof'
# Wait for the returned job to finish:
unity job wait JOB_ID
npm --prefix Tools ci
npx --prefix Tools playwright install chromium
python3 Tools/verify-all-web.py
```

The browser checker starts its own localhost server if none is running. To serve manually, run `python3 Tools/serve-web.py`. Output is `Builds/Web`; checks and screenshots are written under `docs/verification`. The checker uses real mouse/keyboard input and read-only telemetry.

See the [pass 2 implementation report](docs/verification/reports/pass2-implementation.md) for checks and reference-comparison captures.

## Project documents

- [Level JSON format](docs/design/level-json-format.md)
- [Standalone equation behavior contract](docs/design/standalone-equation-actions.md)
- [Equation action and block-return verification](docs/verification/reports/standalone-equation-actions.md)
- [Compact block layout specification](docs/design/compact-block-layout.md)
- [Compact block layout verification](docs/verification/reports/compact-block-layout.md)
- [Block presentation and snapping specification](docs/design/block-presentation-and-snapping.md)
- [Block presentation verification](docs/verification/reports/block-presentation-and-snapping.md)
- [Pass 2 specification](docs/design/pass2spec.md)
- [Reference-image audit](docs/design/pass2-ui-audit.md)
- [Pass 1 specification](docs/design/pass1spec.md)
- [Architecture](docs/architecture/FoundationArchitecture.md)
- [Domain terms](CONTEXT.md)
- [Layout migration evidence](docs/verification/reports/layout-migration.md)
- [Historical pass 1 review](docs/verification/reports/adversarial-review.md)

Historical reviews describe their reviewed versions; their ratings are not claims about a later implementation.

The initial pass 2 implementation passed [independent review](docs/verification/reports/pass2-adversarial-review.md) at **9.2/10**, with no substantive missing features. The subsequent [per-equation pencil correction](docs/verification/reports/equation-edit-affordance.md) passed 26 EditMode tests, 20 PlayMode tests, the WebGL build, 14 browser interaction groups, and layout checks.

The [block presentation and snapping pass](docs/verification/reports/block-presentation-and-snapping.md) adds editable white equation fields, mathematical notation, linked time inputs, and connector placement. It passed 26 EditMode tests, 24 PlayMode tests, 18 browser interaction groups, the WebGL build, and layout checks. Its independent review rated it 9.1/10 with no substantive missing features.

The [compact layout pass](docs/verification/reports/compact-block-layout.md) removes horizontal sidebar scrolling, wraps long equations, and displays nested formulas in bounded linked rows. It passed 52 native tests, 21 browser interaction groups, the WebGL build, layout checks, and independent review at 9.1/10 with no substantive missing features.

The [equation actions and block-return pass](docs/verification/reports/standalone-equation-actions.md) implements all five standalone equations and return-to-Blocks deletion. It passed 74 native tests, 27 browser groups, the WebGL build, layout checks, and independent review at 9.2/10 with no substantive missing features.

Camera zoom settings are on the `OrbCamera` component of `Assets/Prefabs/Gameplay/Gameplay.prefab`, under **Player zoom**. Adjust **Allow Zoom**, **Minimum Size**, **Maximum Size**, **Wheel Sensitivity**, and **Pinch Sensitivity**. See the [map zoom contract](docs/design/map-camera-zoom.md).

Camera panning uses middle-button drag or Space plus left-button drag over the map. Touch uses one-finger pan and combined two-finger pan/pinch. The target icon after the trash returns to ball following without changing zoom. Manual panning stays in Free view until Center or Reset. Configure **Player pan and recenter** on the same `OrbCamera` component. See the [navigation contract](docs/design/camera-pan-and-recenter.md#final-approvals-and-implementation-contract).
