# Ball character sprites

Status: implemented. Fifteen combined character/goal tests and the live-compilation smoke check passed. The single adversarial reviewer rated the pass 9/10 with no substantive missing features. See the [review](../verification/reports/character-goals-adversarial-review.md).

## Requested behavior

- Use the six supplied images in Assets/Sprites for the main ball character.
- Neutral while waiting to run a level.
- Happy in the air and immediately upon winning.
- Hurt briefly after impacts, and on level loss even when the ball is outside the camera.
- Retain a circular collision boundary inside the artwork, with pointed edges visibly extending beyond it.

## Asset roles and audit

| Asset | Role |
| --- | --- |
| ball_base_fill.png | Body color and silhouette |
| ball_base_line.png | Body outline |
| ball_shine_overlay.png | Diagonal highlights |
| ball_neutral_face.png | Neutral expression |
| ball_happy_face.png | Happy expression |
| ball_hurt_face.png | Hurt expression |

All six images are transparent 400×400 canvases. Existing Unity imports use Multiple mode and independently cropped slices. Faces are currently split into separate eyes and mouth; shine has two slices. Preserve full-canvas layer alignment instead of aligning the centers of the existing cropped sprites.

The body center is approximately (201,208) measured from the top-left corner of the PNG. Fill radius varies approximately 134–167 pixels; outline tips reach about 176 pixels. The shine extends past the body and must be clipped or omitted according to the user's decision. Original PNG artwork remains untouched.

GrayBall currently inherits a mesh-rendered generic Shapes/Circle prefab, which also serves obstacles. Its collider has radius 0.5, offset zero and scale one. Rigidbody rotation is unconstrained. Change the character's presentation separately from the shared obstacle shape and preserve its existing physical behavior.

Existing hooks include BallBody.Impact, session start/reset/outcome events and session state. Immediate teleport success shares the normal outcome path. No grounded flag currently exists.

## Approved expression and sizing rules

1. Use original colors; stack fill, masked shine, outline and exactly one face. Preserve shared full-canvas coordinates.
2. Ready/Retry: Neutral. Running airborne, including descent: Happy. Supported by ground/platform: Neutral. Won: Happy immediately. Lost: Hurt until Retry.
3. Hurt flash lasts 200 milliseconds after impacts at least 1 m/s. Further qualifying impacts restart the flash. Visual reactions are independent of audio cooldown; Win takes priority over a flash.
4. Rotate all artwork, including the face, with the Rigidbody. The user's later pivot supersedes the initial upright-artwork proposal. Preserve physical rotation behavior.
5. Retain the one-unit circular hitbox, centered within the body. Target a visual silhouette roughly 25% wider than the collider, with Inspector-adjustable artwork scale and offset.
6. Freeze expression and Hurt-flash countdown during pause and menus. Add no squash, stretch or other animation in this pass.

The user initially requested the artwork stay at the old ball size, then explicitly chose to retain the existing one-unit collider and allow roughly 1.25-unit artwork after reviewing the sizing conflict. Do not shrink the collider to fit the new appearance.

## Implemented structure

The existing GrayBall retains its Rigidbody2D, CircleCollider2D and inherited Circle prefab identity. Only this character instance disables its old MeshRenderer; the shared Circle obstacle prefab is unchanged.

GrayBall/Visuals owns BallAppearance and a SortingGroup. Its children are BodyFill, BodyMask, Shine, Outline and Face. Render order is fill, masked shine, outline, face. Only Shine uses VisibleInsideMask. The mask is local to the character's sorting group. Sprite renderers use the URP unlit sprite material and white tint to retain the artist's colors.

All six imports use Single mode, full rectangles, 280 pixels per unit and the shared custom pivot (0.5025, 0.48), corresponding to the body center at pixel (201,192) in Unity's bottom-left coordinates. Original PNG files are unchanged. The 354-pixel outline spans approximately 1.264 world units; transparent canvas bounds are larger and do not define the physical or visible body diameter.

BallAppearance reads session state, outcomes and BallBody.Impact. It reads actual contact normals to detect upward support; walls and ceilings do not count as standing. Contact points far from the current ball position are rejected after a teleport, and separating motion is airborne. It does not change physical velocity, rotation, mass, forces, collider size or simulation timing. All character layers rotate with the Rigidbody.

Tune Visual Scale, Visual Offset, Hurt Seconds, Minimum Impact Speed and Minimum Support Normal on BallAppearance. The default support normal is 0.5, allowing surfaces up to 60 degrees from horizontal. Visual offsets use the ball's local X/Y coordinates and rotate with it. Impact flashes are independent of sound playback and its cooldown. Win overrides Hurt immediately; loss holds Hurt even when the renderer is outside the camera. Retry clears transient state and selects Neutral.

An open visibility menu freezes the face and flash countdown even if physics continues behind it. Impacts arriving while expressions are frozen do not start a new flash. Outcomes and Retry still take priority. The shared Gameplay prefab also supplies these visuals in Sandbox; completed Sandbox attempts retain their last expression until Reset because they have no win/loss outcome.

## Verification scope

Use focused checks for layer alignment, preserved collider settings, airborne and grounded transitions, impact flashes, outcome priority, pause and Retry. Confirm Edit Mode before each PlayMode run. Avoid unrelated full-suite or browser-build verification.

## Editor compilation behavior

The user reported null-reference exceptions from BlockWorkspace's presentation helper and NumericEditor's runtime bindings after scripts recompiled during Play Mode. These bindings and program state are created at scene startup; preserving a live attempt through script-domain reload is outside the current scope.

The user approved StopPlayBeforeCompilation, an Editor-only project-local hook. It exits Play Mode when Unity's compilationStarted event fires. It changes no global Unity preferences. Press Play again after compilation to start a clean scene; live runtime edits are not saved by this hook. Do not replace this policy with null checks that leave an unbound workspace running.

## Verification

- [Combined character and goal regressions](../verification/results/character-goals-playmode.json): 15 passed, zero failed or skipped. Includes rotating layers, grounded/airborne expressions, real collision reactions, retriggering, pause/menu freeze, off-camera loss, immediate teleport success and Retry.
- The render check verifies visible shine pixels inside the character, rather than only checking SpriteMask configuration. The initial custom sorting range hid Shine; using the mask's local SortingGroup range fixed the actual render. See the [neutral character screenshot](../verification/screenshots/ball-character-neutral.png).
- [Authoring checks](../verification/results/ball-character-authoring.json) confirmed the serialized Rigidbody and generic Circle prefab are unchanged.
- A live InGame workspace with [two commands and five variants](../verification/results/compile-play-before.json) was recompiled using a temporary Editor script. [Observed result](../verification/results/compile-play-after.json): Play Mode exited before assembly reload, with zero captured errors. The temporary probe is removed after verification.
- No full suite or browser build was run in this pass. The single adversarial reviewer covers these changes and [goal contact tolerance](goal-contact-tolerance.md) together.
