# Direction attachments

Status: Q1–Q12 approved. Interview complete. Implemented and verified with 193 native tests, 37 broad browser checks and four focused attachment groups. Independent adversarial review: 9/10, Pass, with no substantive missing approved features. See [verification](../verification/reports/direction-attachments.md). The consolidated contract below is authoritative for the implemented attachment design.

## Report

At the time of the report, Direction appeared as an ordinary stack command immediately before the equation it controlled. The user finds this relationship unintuitive and proposes enclosing the equation or attaching Direction to its side. The revised design must fit existing sidebar widths without clipping or horizontal scrolling.

## Baseline audit

Direction belongs to one immediately following directed command. This includes Velocity, Acceleration, Position, Force, Displacement and VelocityChange. Weight, Mass and Gravity do not require Direction. Nested equations supply arithmetic values and do not have directions of their own.

The original command list represented Direction and the directed action separately. The UI moved and deleted them independently, allowing a visually adjacent pair to become invalid when moved. The original model and renderer had no explicit attachment relationship.

Existing verified 1280×720 and 1920×1080 snapshots give each sidebar approximately 297.5 canvas units of viewport width. Card sizing reserves 14 units and the action rail another 27, leaving about 256.5 for an equation surface. A side attachment outside that surface would consume mathematical input width and increase wrapping. The original standalone Direction card had a minimum height of 44 units.

## Alternatives considered

1. A blue cap attached above one equation, with a thin blue enclosing edge within existing padding. Keep the equation body's current width, its original color and mathematical formatting. The compact cap replaces the separate Direction row, reducing the pair's total height. This is the recommended option.
2. An inset blue side socket. Keep the outer width bounded, but reserve part of the equation's content width for the angle. This is compact for short formulas and risks additional wrapping for Position and nested formulas.
3. A C-shaped Direction container with an indented equation cavity. Its ownership is explicit, but extra nesting width and height would work against the user's compactness requirement.

The user selected option 1: a blue cap with a thin enclosing edge and an equation body that retains its current width and color. Side sockets and indented containers are alternatives considered during the interview, not the approved layout.

## Approved first-round decisions

1. Prefer the blue cap/enclosing edge over a side socket or an indented C-shaped container.
2. Keep one Direction attached to exactly one directed equation, rather than introducing a shared-direction group controlling several commands.
3. Retain Direction as a separately draggable piece that attaches to an equation, rather than automatically adding an editable angle to every directed equation.

The user approved all three. Direction remains a separately draggable piece that attaches to exactly one directed equation. The enclosure does not introduce shared-direction groups or automatic angle fields on new equations.

## Approved second-round decisions

4. Support assembly in either order in Active: drop Direction onto an equation's direction dock, or drop a directed equation into an empty Direction cap.
5. Once attached, move, reorder or return the assembly to Blocks as one unit. Returning it to Blocks removes both pieces from Active.
6. A directed equation without Direction displays a compact outlined direction dock; an empty Direction cap displays an equation dock. Both remain invalid for Run until paired. Prefer the visible dock to additional error paragraphs.
7. Form attachments only in Active. Keep equation templates in Blocks at their current compact size, with no extra cap on each palette equation. The Direction template remains separately available and supplies its configured angle when attached.

The user approved Q4–Q7. Attachments form in Active in either order. Completed assemblies move, reorder and return to Blocks atomically; returning or deleting an assembly removes both pieces. An incomplete equation or cap shows its missing-piece dock and prevents Run. Palette templates remain separate and compact.

Preserve existing validation, per-action physics and time allowance: the two attached pieces still contribute Direction plus one equation to top-level block counting. Nested formulas are arithmetic values and never acquire their own Direction.

## Approved third-round decisions

8. Dropping a new standalone Direction onto an occupied Direction cap replaces its angle, keeping the equation, its inputs and its stack position. The previous Direction is discarded; the infinite palette supply is unchanged.
9. A small unlink control inside the blue cap removes only Direction, leaving the equation with its missing-direction dock. The assembly's existing outer delete control still removes the whole assembly.
10. Reject dropping another equation into an already occupied equation slot. Do not silently replace configured formulas. The assembly's outer stack connectors still allow another action before or after it.
11. Display an arrow that rotates with the committed angle, a white numeric field and the word `degrees`. Keep 0 degrees right and 90 degrees up. Use this compact angle presentation in the cap and Direction palette template.
12. Exact additional copy: missing-direction dock "Direction"; empty equation dock "Equation"; unlink tooltip "Remove Direction". Keep existing "Invalid placement" feedback for incompatible drops. No explanatory paragraphs, new headings or new modal menus.

The user approved Q8–Q12. Direction replacement accepts standalone Direction pieces, never the Direction extracted implicitly from a whole assembly. Assembly drags remain atomic. Nondirected actions and nested formulas remain incompatible with Direction attachment. Numeric validation, Ready-only Active editing, pause/reset behavior and existing-program compatibility retain their established semantics.

## Consolidated approved contract

### Appearance and sizing

In Active, one Direction and one directed equation form a single visible assembly. A compact blue cap contains the angle controls, with a thin blue enclosing edge around the equation. The equation retains its original color, white right-hand numeric inputs, mathematical notation and available content width. Only the assembly's outer boundary provides program-stack connectors; the equation does not appear to be a second independent stack row inside it.

Use existing internal padding for the enclosing edge. Do not introduce an indented cavity, protruding sidecar, extra action rail or horizontal scrollbar. The cap replaces the separate Direction card, so a completed assembly must be shorter than its former Direction-plus-equation pair at the same viewport width. Preserve the existing equation text and input sizes. The cap's numeric field and unlink control must have distinct hit targets and fit inside the current card width.

Blocks retains separate Direction and equation templates. Do not add a cap to every palette equation or increase palette-template height for this feature. Palette pencils remain palette-only. Existing equation wrapping and nested-value layout continue to work at 1280×720 and 1920×1080, with both sidebars open, independently collapsed, and after reflow.

### Assembly and incomplete states

Support either order in Active: attach a standalone Direction to a directed equation's direction dock, or attach a directed equation to an empty Direction cap. One cap owns exactly one equation. A missing Direction is an attachment socket, not an automatically supplied angle. An empty Direction cap awaits its equation. Either incomplete state prevents Run.

The Direction piece supplies its configured angle, initially 0 degrees unless its template was edited. Attachments copy palette values using existing template-copy rules. Editing an attached angle changes that assembly only. Existing shared mass behavior remains unchanged.

Support all currently directed actions: Force, Velocity, Acceleration, Position, Displacement and VelocityChange, including rearranged variants that produce these actions. Weight, Gravity, Mass and pure-value variants do not accept a Direction attachment. A nested formula supplies arithmetic input only and never acquires a Direction of its own, even if the same formula variant can execute as a directed action when standalone.

### Dragging, replacement and removal

Dragging an assembly by either piece's drag handle moves the complete assembly. Reordering preserves its Direction-equation ownership. Its outer delete control or an actual drop back onto Blocks removes both pieces. Clicking or editing a numeric field must not start an assembly drag.

Dropping a standalone Direction onto an occupied cap replaces the old Direction and its angle. Keep the equation, its nested inputs and its stack position. Discard the old Direction without creating a floating block. Infinite palette supply is unchanged. A whole assembly cannot donate its Direction implicitly or nest inside another cap.

The cap's unlink control removes only Direction. Keep the equation and all its inputs, display its missing-direction dock, and disable Run until another Direction is attached. The outer delete control remains distinct and deletes the complete assembly.

Reject dropping a second equation into an occupied equation slot; do not silently replace configured formula content. Another action can still snap before or after the assembly using its outer stack connectors. Failed or cancelled drops preserve the original program, values and attachments. Hover previews must not commit changes. Drops onto incompatible actions or nested formulas retain existing invalid-placement feedback.

### Angle presentation and exact copy

The cap and Direction palette tile show an arrow, a white numeric input and the word `degrees`. The arrow reflects the committed angle using the existing convention: 0 degrees right, 90 degrees up. Invalid or incomplete numeric drafts follow existing validation and do not become an invalid arrow rotation. Keep current numeric ranges and literal values; use the angle's circular equivalent only to orient the arrow.

Approved additional visible copy is limited to:

- Missing-direction socket: `Direction`.
- Empty equation socket: `Equation`.
- Unlink tooltip: `Remove Direction`.
- Incompatible drop feedback: existing `Invalid placement`.

Show `degrees` after the numeric angle input in both the palette and attached cap so children do not need to recognize the degree symbol. Retain existing palette section headings and existing numeric validation messages. Do not add tutorial paragraphs, replacement dialogs or new modal menus. Missing-piece sockets replace redundant missing-direction prose; invalid numeric inputs must still receive their existing feedback.

### Execution and compatibility

This feature changes assembly and presentation, not physical effects or instruction timing. Each Direction still belongs to exactly one action. No shared-direction group or inheritance is introduced. Consecutive instantaneous actions retain their existing timestamp semantics. Direction plus equation still contribute two top-level pieces to the simulation-time allowance, preserving the default 7-second budget for a Direction-plus-Force program. Nested values still do not contribute to top-level counting.

Preserve existing valid programs and angle values when representing them as attachments. Never guess ownership across a Wait, another Direction or an unrelated command. Existing invalid programs remain incomplete rather than silently changing order or meaning. Runtime highlighting must identify the appropriate assembly without changing its content or causing layout jumps.

Only Ready permits Active structural edits. Preserve pause, menu, numeric-draft, reset, replay, palette-template and level-local variant rules. Reset and replay retain program attachments. Scene reentry retains the existing fresh-draft behavior.

### Verification requirements

Verify assembly in both orders with mouse and emulated touch, standalone and palette value copying, all directed variants, rejection on nondirected actions and nested formulas, replacement, unlinking, incomplete-state Run blocking, atomic dragging/reordering/deletion, cancelled and invalid drops, input typing without dragging, and preservation of nested formula content.

Check outer connector alignment and snap indices when an assembly represents two executable pieces. Confirm nested formulas remain individually editable/removable using existing behavior and never drag out an attached Direction by accident. Check highlighting, same-instant execution, fresh-direction validation, simulation budget, pause/reset/replay, and existing-program compatibility.

At 1280×720 and 1920×1080, verify no horizontal scrolling or clipped controls, unchanged equation content width, palette-template height, appropriate wrapping of Position and deeply nested formulas, and a lower combined height than the prior two-card layout. Inspect actual screenshots and verify the angle input and unlink targets do not overlap. Run relevant native and browser regressions and the standing independent adversarial review before declaring the implementation complete.

## Implementation notes

The command list retains Direction and equation as separate instructions for compilation and budget counting. ProgramEditing tracks explicit Direction ownership and exposes atomic assembly operations. Existing adjacent legacy pairs are initialized once; later adjacency alone cannot bind unrelated pieces. BlockWorkspace renders one card per assembly, maps both instruction IDs to it for highlighting, and uses command-span boundaries for snapping. Palette templates keep their original height and width.

### Pulled-main baseline

The upstream level-editor menu added a fifth scene without registering it in EditorBuildSettings. The asset-layout check therefore failed before this feature. Register that existing scene at the end of the build list, preserving existing scene indices, and update the layout inventory. This is separate from Direction layout and introduces no new level design or menu content.

### Tooltip bounds

The unlink tooltip is positioned in the full canvas layer and clamped to that layer, so it stays visible when Blocks is collapsed and Active begins at the screen edge. It disappears when the button becomes unavailable. The tooltip is informational and does not intercept dragging or input.
