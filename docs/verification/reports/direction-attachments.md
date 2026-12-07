# Direction attachments verification

Contract: [Direction attachments](../../design/direction-attachments.md).

## Implementation

Direction caps retain each equation's existing content width and colour while replacing the separate Direction row. Explicit ownership metadata preserves old valid pairs but prevents accidental attachment after unrelated reordering. Assemblies remain two instructions for validation, physics and time allowance. ProgramEditing owns attach, replace, unlink, atomic move and delete operations. BlockWorkspace owns caps, docks, arrow controls, highlighting, outer snapping and tooltips.

Palette templates remain separate. Direction shows an arrow, white angle field and degree symbol. Incomplete states show the approved Direction or Equation dock labels and disable Run. The cap's unlink tooltip reads Remove Direction, is clamped within the canvas and disappears when unavailable.

## Native evidence

`python3 Tools/verify-unity.py` passed 106 EditMode and 87 PlayMode tests, 193 total, after the last production change. Five new Core tests cover both assembly orders, budget/timestamp preservation, replacement and nested references, atomic movement/deletion, legacy conversion, rejection of filled slots/assembly donation, and prevention of accidental neighbour attachment. Five new PlayMode tests cover actual docks/events, replacement/unlink, angle arrows, all directed variants, raw instruction budget, pause/reset, atomic return/delete, invalid replacement and collapsed-sidebar tooltip bounds.

Existing block snapping, nesting, numeric validation, equation editor, camera navigation, continuous physics, deadline, teleport and goal-region regressions pass. A direct native screenshot of Position and fraction assemblies was inspected before the final tooltip adjustment; mathematical widths and colours were retained without clipping.

## Baseline integration

The pulled main branch introduced LevelEditorMenu without adding it to the build list. Registering that existing scene at the end preserves all prior scene indices and makes its existing navigation usable. The layout inventory now includes all five scenes. No new level design or menu content was created. The user's pre-existing InGame scene edits and earlier uncommitted mechanics work remain intact.

## Browser verification

The Web build succeeded. `MOTION_DIRECTION_ONLY=1 npm --prefix Tools run verify:web` passed all four focused groups with zero application errors. The browser exercised mouse equation-first assembly, replacement/unlinking, both assembly orders using emulated touch, numeric typing without dragging, raw instruction allowance, pause/reset, collapsed-sidebar tooltip bounds and exact wording, atomic reordering/deletion, cancelled drops and both supported desktop sizes.

The focused screenshots confirm that the completed assembly preserves equation content width and is shorter than the former pair, palette templates remain compact, and the tooltip stays onscreen with Blocks collapsed. Result: [focused browser](../results/direction-web-results.json). Screenshots include [equation-first](../screenshots/direction-equation-first.png), [touch cap-first](../screenshots/direction-touch-cap-first.png), [touch equation-first](../screenshots/direction-touch-equation-first.png), [collapsed tooltip](../screenshots/direction-collapsed-tooltip.png), [atomic reorder](../screenshots/direction-atomic-reorder.png), [1280×720](../screenshots/direction-1280.png) and [1920×1080](../screenshots/direction-1920.png).

`npm --prefix Tools run verify:web` passed all 37 broad regression checks with zero application errors against the same final Web build, job eca0eb70e5ff4b0586578326599d2344. Its first pass exposed a browser-harness race when clicking Replay before the outcome action layout settled. The shared click helper now waits for the outcome, refreshes button coordinates after layout, and confirms Ready before proceeding. No production source change was required. Numeric typing similarly uses the existing frame-aware input helper. Independent final acceptance: [adversarial review](direction-attachments-adversarial-review.md), 9/10, Pass, with no substantive missing features from the approved contract or pass1spec.md as superseded. No production code changed after the final native pass or Web build.
