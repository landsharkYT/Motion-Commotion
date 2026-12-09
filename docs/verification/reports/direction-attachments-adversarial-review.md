# Direction attachments adversarial review

Date: 2026-12-07

Rating: **9/10**. Verdict: **Pass**.

No substantive missing features from the approved [Direction attachment contract](../../design/direction-attachments.md) or [pass1spec.md](../../design/pass1spec.md), as superseded by later approved contracts, were found in the reviewed implementation. No blocking defects remain from this review.

## Source review

Direction and its equation retain two underlying instructions while appearing as one assembly. Explicit ownership metadata prevents unrelated adjacent pieces from becoming attached after reordering. Existing valid legacy pairs are recognized without guessing across Wait or another command. The validator checks ownership, and the default Direction-plus-Force allowance remains seven seconds.

The editing operations preserve the equation and nested inputs during Direction replacement and unlinking. Moving, reordering, deleting or returning an assembly to Blocks acts on both pieces. A whole assembly cannot donate its Direction to another cap. Occupied equation slots reject replacement, and outer stack snapping uses instruction-span boundaries rather than assuming one card per instruction.

Both assembly orders have visible docks. Missing pieces disable Run. Nondirected actions and nested arithmetic do not gain Direction controls. Active structural operations require Ready. The cap and palette tile use the committed angle for their arrows, keep the literal numeric value and degree symbol, and preserve the established physical direction convention.

The cap uses the equation's existing width and padding, preserves its colour and mathematical formatting, and replaces the separate Direction row. Palette equations remain compact and separate. The new controls use the approved wording, and edit pencils remain palette-only.

## Resolved review finding and visual inspection

The initial unlink tooltip was positioned without canvas bounds clamping. With Blocks collapsed, its left edge could move offscreen. The tooltip now clamps within the canvas, hides when the control becomes unavailable, and has a native collapsed-sidebar bounds test.

I inspected [equation-first attachment](../screenshots/direction-equation-first.png), [atomic reordering](../screenshots/direction-atomic-reorder.png), [the collapsed tooltip](../screenshots/direction-collapsed-tooltip.png), and the [1280](../screenshots/direction-1280.png) and [1920](../screenshots/direction-1920.png) layouts. The cap clearly encloses one equation, the equation retains its colour and readable inputs, connectors align, and the controls remain within the sidebar. The tooltip is fully onscreen and reads Remove Direction. The snapshots show zero horizontal scrollers. Palette and attached angle values remain independent.

## Verification evidence

- [EditMode results](../results/editmode-results.json): 106 passed. New Core coverage checks assembly in both orders, ownership, replacement and nested references, atomic editing, legacy conversion, invalid pairing, and unchanged budget/timestamps.
- [PlayMode results](../results/playmode-results.json): 87 passed after the last production change. New tests exercise real docks/events, all directed variants, replacement/unlink, angle arrows, pause/reset, atomic deletion, invalid replacement and collapsed tooltip bounds. Existing gameplay, numeric, camera, equation-editor and goal tests pass.
- [Focused browser results](../results/direction-web-results.json): four groups passed with zero application errors. They cover mouse and touch assembly, replacement/unlink, numeric editing without dragging, shorter height and preserved mathematical width, atomic reorder/delete, invalid drops, pause/reset, budget and desktop layouts.
- [Full browser results](../results/web-results.json): 37 checks passed with zero application errors against the same final Web build, `eca0eb70e5ff4b0586578326599d2344`.
- [Layout results](../results/layout-results.json): passed. The existing incoming LevelEditorMenu scene is registered at the end of the build list, preserving previous indices. No new authored level or menu content was introduced by that integration fix.

The browser harness was corrected to wait for committed input frames and for outcome layout and Ready state after Replay/Retry. Those changes did not alter production behavior. The final native and browser evidence covers the production source reviewed here.

## Review limits

Browser input was automated, and touch gestures were emulated. No physical touchscreen or trackpad testing is claimed. The reviewer changed no production code.
