# Script cleanup specification

Status: Q1–Q12 and implementation approved. Implementation and verification are
in progress. See the [audit](script-cleanup-audit.md) for the approved decisions.

Baseline: scene refactor commit `3d37337`, message `Refactored scene hierachies`.
The [scene ownership contract](scene-ownership.md) continues to apply. This
specification supersedes its script organization details where explicitly stated.

## Purpose and preservation

Make common changes easier to locate, implement and review by clarifying script
ownership, reducing shared mutable state, removing unused machinery and making
Inspector configuration truthful.

Preserve gameplay, visible text, appearance, input behavior, existing tuning,
sound hooks, authored scene objects and prefab overrides. Preserve equation
variants, numeric validation, direction assemblies, continuous simulation,
forgiving goals, teleport wins and camera controls. Existing Core rules remain
authoritative. This is not a gameplay redesign.

Report unrelated behavior bugs separately. Only fix one within this pass if it
prevents the approved migration, with its reason and regression evidence recorded.

## File and assembly organization

Retain the existing Core, Runtime, Editor and test assembly boundaries. Do not
introduce a dependency injection container, generic event bus, plugin framework
or assembly per folder.

Organize Runtime/UI into shallow feature folders:

| Folder | Responsibility |
| --- | --- |
| Workspace | Palette and Active views, block cards, numeric editing, direction attachments and block gestures. |
| EquationEditor | Rearrangement interaction and its symbol/drop handlers. |
| Screens | Title, modal presenters, gameplay layout and toolbar presenters. |
| Shared | Reused templates, math layout, procedural graphics and general UI helpers. |

Keep UIManager discoverable as the scene's modal/focus coordinator. Its exact
folder may follow Screens; its responsibility does not expand.

Each attachable MonoBehaviour gets a matching filename. In particular, separate
the hidden components in BlockDrag.cs, DirectionAttachment.cs, EquationEditor.cs
and EquationMathLayout.cs. Ordinary supporting types can remain together when
they are used and understood together. Preserve existing script GUIDs for moved
components and create valid identities for newly separated components. Verify
serialized references rather than assuming a source-file move is sufficient.

Do not target a file count or line limit. Retain useful small presenters. Merge
fragments that only force readers to navigate elsewhere without clarifying state
or responsibility. OrbCamera remains one cohesive camera owner; partial filenames
must describe their contents accurately, including pan controls.

## Workspace boundaries

Replace BlockWorkspace's shared presentation and gesture responsibilities with
three clear owners. Final names should describe these responsibilities:

| Owner | Owns | Does not own |
| --- | --- | --- |
| Workspace coordinator | Palette/program coordination, per-level variants, requests to edit the program, successful-operation feedback. | Detailed math layout or pointer gesture state. |
| Block presentation | Dynamic card/math construction, numeric-field bindings, shared-mass display synchronization, width/layout updates and view disposal. | Physics, command execution or program-editing policy. |
| Workspace drag/drop | Active gesture, previews, hit targets, insertion position, hover highlights and cancellation. | Formula arithmetic or independent copies of attachment rules. |

Keep ProgramEditing rules in Core. Callers must not reproduce them in new UI
controllers. Delegate numeric parsing/range checks to the existing numeric rules.
Extract helpers as ordinary C# objects when they do not need an independent
Unity object or lifecycle. Use components when ownership or lifecycle warrants it.

Cancel gestures safely during modal opening, layout changes, disable and scene
exit. Release view bindings and temporary objects when cards are rebuilt or
removed. Preserve successful-only sound cues and avoid duplicate subscriptions.

Author fixed palette/program drop handlers on their existing prefab objects.
Dynamic card handlers receive their runtime data at creation through explicit
binding methods. Do not serialize ProgramCommand, NumericInput or gesture state
merely to make these handlers visible in the Inspector.

## Inspector and public API policy

- Authoring settings and required object references use private serialized fields.
- Runtime state is private and unserialized. Expose read-only observations and
  named operations where another owner needs access.
- Replace public writable feedback collections with read-only access. Replace
  draft-validity and edit-commit assignment with explicit operations.
- Configuration assets expose read access to consumers; intentional authoring
  remains available through Unity serialization.
- Group dependencies and tuning meaningfully in the Inspector. Add tooltips for
  units, bounds or non-obvious effects, without describing obvious fields.
- Preserve serialized data using unchanged backing names or explicit supported
  migrations. Update callers in the same change; delete obsolete compatibility
  APIs rather than retaining two access paths indefinitely.
- Missing required authored references produce actionable Editor verification
  failures. Do not repair wiring through unrestricted scene searches. Local
  component lookups remain appropriate where the relationship is intrinsic.

Diagnostics observe application state and do not acquire ownership of it.
Retain the Core model's existing semantics; do not expand this work into an
immutable domain-model rewrite.

## Presentation ownership

Authored prefabs own fixed UI and widget defaults. Introduce one shared,
Inspector-editable presentation settings asset for repeated dynamic equation
typography, spacing and interaction colors. Initialize it from the current
effective values so the migration does not change the interface.

Document which values are widget defaults and which are deliberately applied
by equation rendering. Runtime code must not silently ignore an advertised
authoring setting. Formula-specific layout calculations and geometry remain
code. Do not turn every constant into a setting or build a general theme system.
Preserve existing live overrides when assigning the shared asset.

## Removal and readability

Remove the completed SceneHierarchyMigration, UIAuthoringMigration,
ScenePrefabExtraction and StaticUIAuthoring tools after checking callers.
Git history preserves them. Retain the Web build entry point and verification
tools. Remove UiFactory authoring fallback paths only after verifying there are
no remaining supported callers, including EditMode tests.

Remove proven unused DirectionTooltip.Font, the unused block-drag label chain,
WorkspaceSettings.CommandColor, and ControlsReference.font/body once historical
callers are retired. Check serialized and reflective references before deletion.
WorkspaceEditingGate is used by GameplayUI.prefab and is not dead code.

Expand compressed state-changing statements. Use descriptive names and comments
for non-obvious rules or lifetime constraints. Keep straightforward code direct;
do not introduce forwarding layers just to shorten files.

## Delivery and verification

1. Capture the baseline's component references, serialized values, prefab overrides
   and current verification results before migration.
2. Retire historical machinery and dead members; verify remaining callers.
3. Reorganize component files with their metadata and update path-based tools.
4. Separate workspace ownership, bind fixed/dynamic handlers and migrate callers.
5. Apply Inspector/API and presentation settings changes, preserving values.
6. Update the ownership guide and complete the verification and review below.

Keep each stage reviewable and verify the affected behavior before broadening
the work. Do not leave parallel legacy APIs or temporary migration helpers in
the delivered architecture.

Acceptance requires:

- All existing meaningful behavior assertions retained. Update obsolete internal
  locators and API access without weakening outcomes.
- At least the existing 206 native tests and 49 browser checks pass. Add targeted
  regressions for new ownership, binding lifetime or serialization risks where
  existing tests do not cover them.
- No missing scripts, broken required references, lost tuning, duplicate GUIDs,
  orphaned overrides, duplicate listeners or duplicate EventSystems.
- Verify both InGame and Sandbox overrides and Title navigation, including the
  existing level-editor entry. Inspect resulting UI screenshots for preservation.
- Repository layout and documentation links pass. Adapt existing identity/path
  inventories to intentional moves without weakening GUID preservation checks.
- Targeted dependency checks prevent the newly separated owners from reclaiming
  one another's state or rebuilding fixed UI at runtime.
- An independent adversarial reviewer rates the result at least 9/10 and states
  that no substantive approved features are missing. Resolve substantive findings
  before declaring completion.

Final documentation includes a concise change-location map, Inspector ownership,
dependency directions, verification evidence and limitations. Audit counts are
descriptive only; fewer files or lines are not acceptance criteria.
