# Script cleanup and modularity audit

Status: all twelve decisions approved. Consolidated specification written;
implementation approved and in progress. See [cleanup specification](script-cleanup-spec.md).

## Purpose

Review script ownership, file organization, dependency boundaries, dead code,
Inspector configuration and readability after the scene-ownership refactor.
Preserve the current authored interface and gameplay behavior.

The [scene ownership contract](scene-ownership.md) remains the current baseline.
The previous verified baseline is 206 native tests and 49 browser checks. These
have not been rerun for this audit.

## Preliminary observations

- BlockWorkspace combines palette and program rendering, numeric draft handling,
  dragging, nesting, direction attachment and feedback across partial files.
  Splitting a class into partial files does not separate its shared state.
- ControlsReference retains serialized font and body fields used by historical
  authoring helpers rather than its current runtime behavior.
- GameplayScene and UiTemplates expose mutable public references, while other
  components use private serialized dependencies.
- Some methods pack multiple state changes onto one line, obscuring execution
  order and making diffs harder to assess.
- Historical scene/UI migration helpers remain in the Editor assembly after
  completing their migration. Their remaining references need review before
  removal.

File counts and responsibility findings are recorded below. No file-count
target is proposed.

## Round 1: approved decisions

The user approved decisions 1–4 in full.

1. Behavior scope: cleanup preserves gameplay, UI wording, appearance, authored
   tuning, serialized references and scene/prefab overrides. Newly discovered
   behavior bugs are reported separately unless they prevent the migration.
2. Modularity target: organize around cohesive features and ownership rather
   than a target number of files or a fixed line limit. A new component needs an
   independent object/lifecycle responsibility; ordinary helpers need not be
   MonoBehaviours. Merge fragments that only add navigation cost.
3. Inspector policy: authoring settings and required object references use
   private serialized fields; transient state stays private and unserialized.
   Expose read-only properties and intentional operations to callers. Preserve
   serialized data when changing names or moving ownership.
4. Verification scope: preserve meaningful behavior assertions, update tests
   that rely on obsolete internals, run the complete native/browser checks and
   serialized-reference checks, and obtain an independent final review.

## Decision tree

- Scope and preservation policy -> deletion and migration boundaries.
- Modularity target + factual audit -> concrete file/folder/class boundaries.
- Inspector policy + factual audit -> configuration and dependency interfaces.
- Verification policy + concrete boundaries -> acceptance and delivery steps.

The user approved the consolidated specification and explicitly requested
implementation. The scene refactor was committed and pushed to main first.

## Factual audit

Read-only review found 85 C# files and 6,417 lines: Core 11/890, Runtime
47/2,888, Editor 5/477, Tests 22/2,162. Runtime/UI accounts for 32 files and
1,869 lines. These counts describe the current code, not desired limits.

BlockWorkspace has 733 lines across five partial files. Presentation, numeric
bindings, model edits and drag state share the same instance. OrbCamera has
290 lines across three partial files; its navigation responsibilities remain
cohesive, although its Zoom file also includes pan settings.

BlockDrag.cs, DirectionAttachment.cs, EquationEditor.cs and EquationMathLayout.cs
each contain additional MonoBehaviour classes whose filenames do not match.
Existing small screen presenters and Core rule modules have useful boundaries.

Verified unused candidates: DirectionTooltip.Font, the unused drag label argument
chain, WorkspaceSettings.CommandColor, and ControlsReference.font/body after
retiring their historical authoring helper. WorkspaceEditingGate is referenced
by GameplayUI.prefab and must not be treated as dead code.

Four historical migration files occupy 460 of the Editor assembly's 477 lines.
They have no current menu or automatic entry point. UiFactory retains authoring
fallbacks whose callers must be checked when those tools are retired.

Fixed palette/program drop handlers are attached in BlockWorkspace.Start rather
than authored on their existing prefab objects. Some dynamic helper public fields
hold runtime domain objects and need explicit binding, not Inspector exposure.

## Round 2: approved decisions

The user approved decisions 5–9 in full.

5. Organize UI by feature with shallow folders: Workspace, EquationEditor,
   Screens and Shared. Put each attachable MonoBehaviour in its matching file;
   keep ordinary supporting types together when this aids reading.
6. Extract workspace presentation and its layout/input bindings, and drag/drop
   interaction state, from the workspace coordinator. Retain program-editing
   rules in Core.ProgramEditing. Retain cohesive camera behavior and local
   screen presenters without forced component proliferation.
7. Remove completed migration tools from the live project after verifying their
   callers. Git history preserves the tools; document the resulting authored
   assets instead of retaining obsolete generators and compatibility fields.
8. Author fixed drop handlers in prefabs. Bind dynamic block handlers explicitly
   at creation, keeping their domain objects private and unserialized. Validate
   required authored references in Editor verification rather than recovering
   wiring through global searches.
9. Expand compressed logic and use descriptive names throughout this cleanup;
   keep simple helpers together, avoid needless interfaces, preserve serialized
   identity, and provide a concise ownership map for future changes.

## Round 3: approved decisions

The user approved decisions 10–12 in full and requested the completed scene
refactor be committed and a push to main attempted before implementation.

10. Make presentation ownership explicit: authored prefabs own fixed controls
    and widget defaults; a shared Inspector-editable presentation settings asset
    owns repeated dynamic equation typography, spacing and interaction colors.
    Formula-specific layout calculations remain code. Preserve current effective
    appearance when initializing settings. Avoid a general theming framework or
    exposing every geometry constant. Remove unused style fields.
11. Restrict cross-system mutation: session feedback becomes read-only to callers;
    draft validity and edit-commit binding use named operations. Diagnostic code
    reads state and never owns gameplay. Runtime domain objects stay outside
    Inspector serialization. Preserve existing Core model semantics, without a
    new immutable-model rewrite or generic event bus.
12. Retain the existing assembly boundaries. Apply only necessary serialized
    identity migrations when moving components, keeping GUIDs and overrides.
    Add targeted dependency/reference checks for the boundaries chosen here.
    Do not add a package framework, dependency-injection container, or one
    assembly per folder. Final acceptance requires all checks and independent
    review rated at least 9/10 with no substantive missing approved features.
