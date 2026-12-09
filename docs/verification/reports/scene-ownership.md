# Scene ownership refactor verification

Scope: the approved Q1–Q12 decisions in the [scene audit](../../architecture/scene-hierarchy-audit.md), implemented according to the [ownership and authoring contract](../../architecture/scene-ownership.md).

Baseline: commit `5346169`.

## Changes

- InGame/Sandbox share one Gameplay prefab with explicit composition and meaningful Systems, World, Cameras, UI, Input, Audio and Diagnostics owners.
- Title separates navigation, its view controller, input, audio and diagnostics. Existing editor-menu navigation is retained.
- UIManager coordinates modals/focus/input gating. Layout, toolbar, camera button, warnings, settings, hints and outcomes have local owners.
- Stable controls are serialized in nested prefabs: all Controls pages, equation toolbar, operation menu, time choices, timer, warnings and palette headings.
- Variable-count block/math UI instantiates authored templates under an explicit UiTemplateScope. The Direction tooltip has an authored template too.
- Optional clips and Inspector events observe successful operations. Buttons suppress redundant generic cues, and modal pauses are silent. No clips were assigned.
- Destructive foundation/UI reconstruction menus were removed. Build and verification remain available.
- Existing tests/telemetry use explicit scene ownership rather than assuming every controller lives beside the session.

## Native verification

Passed: **113 EditMode + 93 PlayMode = 206 tests**.

The original behavioral tests remain. Added checks cover meaningful controller placement, complete serialized references, nested prefab ownership, fixed controls before Play, retained live scene overrides and camera payloads, one listener/event system, retained control identity, successful-only cues, nested/whole removal cues, repeat-safe audio subscriptions, fresh scene entry, and keyboard focus restoration after closing a reused popup.

## Browser and layout verification

Passed on final Web build `b2110ff77bc24d26a43b954323f34e29`: **49 browser checks**, with no browser errors. Tools/verify-all-web.py ran the full 37, direction 4, goal 3, rearrangement 4 and controls 1 checks sequentially against that build.

Repository validation passed: 196 unique asset GUIDs, 64 preserved migration identities, 5 scenes and 5 assemblies. Fixed-view controllers are checked against runtime UI construction; destructive reconstruction menus are rejected.

## Preservation checks

- `Assets/Scenes/Application/InGame.unity` retains all original override values and camera additions. UI transform override targets are remapped to the nested prefab objects; verification checks that none are orphaned.
- Sandbox retains all 54 original override values and both camera payloads. Its obsolete duplicate useLevel override is removed; the single original setting targets the relocated LevelAttempt, with no orphaned entries.
- The pure program/formula core and simulation stepping rules are unchanged.
- No levels, sounds, textures, UI wording, scoring or new gameplay were authored.
- Prefab migration excludes Unity's internal prefab ownership fields from reference remapping. Source-prefab internal references and enclosing-scene external references have separate ownership. Prefab identifiers are recorded as strings to preserve their 64-bit precision; migration binds actual Unity objects rather than reconstructing references from JSON numbers.

## Review

The [independent adversarial review](scene-ownership-adversarial-review.md) rated the implementation **9/10**, with no blocking findings and no substantive missing features from Q1–Q12 or pass1spec.md as superseded.
