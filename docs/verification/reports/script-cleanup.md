# Script cleanup verification

Scope: the twelve approved decisions in the
[cleanup specification](../../architecture/script-cleanup-spec.md), based on
commit 3d37337. The [script ownership guide](../../architecture/script-ownership.md)
describes the resulting authoring and change locations.

Status: implementation finished; final browser verification and formal review
acceptance deferred after the user reported an IDE crash and questioned further
verification before additional changes. No further tests are being started.

## Implementation

- BlockWorkspace coordinates program edits and level-local variants. Its ordinary
  BlockPresentation helper owns rendering, numeric bindings and layout state;
  WorkspaceDragDrop owns gestures, previews and targeting.
- Fixed drop handlers are authored in GameplayUI. Dynamic block/symbol handlers
  receive explicit bindings with private runtime data.
- UI scripts live in Workspace, EquationEditor, Screens and Shared. Each
  attachable component has a matching filename. Cohesive camera behavior and
  local screen presenters remain intact, with five assemblies retained.
- Configuration/dependency fields are private serialized values with read-only
  observations. Session feedback is read-only to callers, with named draft and
  edit-commit operations. Configuration tooltips explain units, mode-dependent
  fields, input order and observation-time settings.
- EquationPresentation owns repeated dynamic styles and five named editor family
  colors. Fixed controls retain authored content. Speed warning fading preserves
  its authored color.
- Completed migration generators, unused labels/fonts/color settings, the unused
  drag-label chain, dead editor fallback construction and the unused Anchor
  helper were removed. Git history retains the completed generators.
- Compressed source was formatted consistently. All eleven Core files preserve
  their exact non-comment token sequences.

## Native verification

Passed: 116 EditMode and 95 PlayMode tests, totaling 211. Existing behavior
assertions were retained while APIs, component locators and configuration test
authoring were updated. Five new tests cover fixed handler bindings, private
authoring references, runtime-only dynamic handler data, drag cleanup on disable
and shared presentation settings without fixed-text changes.

The last subsequent source changes were Inspector tooltips only; Unity reported
successful compilation. Palette label removal and named color fields were
included in the passing native run.

## Serialized preservation and structure

Tools/verify-script-preservation.py checked all fifty baseline authored assets.
Thirty-five remain byte-identical; 312 objects in migrated assets retain their
original serialized values and ordering after supported field-name migrations.
Only unused CommandColor, BlockCard.BaseColor and PaletteDefinition.Label are
allowed to disappear. Added components and fields do not replace baseline values.

Title, InGame and Sandbox scene files are byte-identical to the baseline. Native
checks confirm 61 live InGame overrides and 54 live Sandbox overrides, with no
orphaned targets and both authored camera payloads retained in each gameplay scene.

Tools/verify-script-structure.py verifies 77 preserved script GUIDs, eight retired
script GUIDs with no asset references, matching component filenames and the
workspace dependency boundaries. Tools/verify-layout.py checks the retained five
scenes, five assemblies, asset identities and documentation links.

## Web verification

Build 3b0bcb298bc643cbbbdde7d3afb1c172 passed all 49 browser checks. Final build
436696b6bbc3405890e92e99e1e64438 completed successfully, but its browser run was
interrupted and is incomplete. Do not treat the previous aggregate as final-build
acceptance. The cause of the reported IDE crash has not been established.

## Independent review

Source review reported no remaining substantive blocker after the unused palette
label, unused color entries and missing configuration tooltips were addressed.
The reviewer did not issue a final numerical rating or formal acceptance before
verification stopped. The required 9/10 acceptance gate remains unfulfilled.

## Scope limits

No gameplay, UI wording, levels, textures, scoring or assigned sound clips were
added. The user's new Audio and Music asset folders were left untouched. Temporary
test resources and build-only preloaded-asset settings are removed after the final
build. File and line counts are not success criteria; separation and discoverability
can require more source files.
