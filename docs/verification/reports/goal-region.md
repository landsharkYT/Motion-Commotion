# Goal-region verification

Contract: [Win-zone forgiveness and teleportation](../../design/win-zone-forgiveness.md).

## Implementation

The success region is independent of solid collision geometry. LevelEnvironment exposes horizontal padding and height, with defaults of 0.25 metres and 1 metre, and draws a green Scene-view outline. The fixture explicitly serializes those defaults. GoalArea checks true circle overlap and swept-circle passage against the rectangle, preserving rounded-corner near misses.

The session validates the complete program before checking starting overlap. Position and Displacement check only accepted destinations and can win at zero elapsed time. ProgramRunner.Stop suppresses every following instruction, including actions sharing the winning timestamp. Physics checks use fresh per-step ball-centre positions, preventing a teleport path from becoming a later physical sweep. Goal evaluation runs only during Running and is disabled in Sandbox. Existing outcome text and solid-destination errors are retained.

## Verification

`python3 Tools/verify-unity.py` passed 101 EditMode and 82 PlayMode tests, 183 total, after the last production change. New tests cover rounded corners and near misses, radius-aware physical crossings, teleport endpoint wins and overshoots, same-instant action suppression, preserved motion settings, solid-destination rejection, whole-program preflight, starting overlap, Ready/Reset exclusions, adjustable bounds, unchanged solid geometry, invalid Inspector settings, paused evaluation, same-step fall priority, Sandbox exclusion and actual outcome-menu camera behavior. Existing deadline-step priority, camera, menu and input-validation tests passed.

An existing final-Wait test was updated to format its generated duration with the supported three decimal places instead of G17. Earlier goal arrival exposed that test-only formatting problem. Old teleport-exclusion and strict-landing expectations were replaced with the approved behavior.

`npm --prefix Tools run verify:web` passed all 36 checks with zero application errors on the goal-region build before the final outcome-camera refinement. This includes both teleport cases and the broader camera, touch, menu, block, input, physics and deadline regressions.

The final Web build, job `8a7740d618094ad286efcaeb169aad65`, succeeded. `MOTION_GOAL_ONLY=1 npm --prefix Tools run verify:web` passed all 3 focused checks with zero application errors against that final build. These checks share the same `verifyGoals` helper as the full suite. They verify a t = 0 teleport win, suppression of the next Weight block, nondefault zoom preservation and Follow framing, Retry restoration, a teleport that crosses but ends beyond the goal remaining unwon through later physics, and preservation of manually panned Free camera position and zoom.

The broad Web suite was not repeated after the narrow camera correction; the full native suite and focused browser checks were repeated. Results are [native EditMode](../results/editmode-results.json), [native PlayMode](../results/playmode-results.json), [full browser](../results/web-results.json), [final focused browser](../results/goal-web-results.json) and [Web build](../results/web-build-result.json).

Direct inspection of [the corrected teleport win](../screenshots/goal-teleport-win.png) confirms that the ball and target are visible beneath the unchanged outcome menu. The [overshoot](../screenshots/goal-teleport-overshoot.png) and [Free view](../screenshots/goal-free-view.png) screenshots accompany telemetry snapshots. Native asset-layout and documentation-link checks pass. Browser mouse and touch checks use automation/emulation, not physical hardware.

## Visual refinement

The first browser run passed both new teleport cases. Inspecting its screenshot found that an immediate win could show the result menu while the Follow camera remained at the spawn. GameplayScreen now frames a winning ball before opening the outcome, using OrbCamera.FrameGoal. Zoom is retained, and Free view is left unchanged. The browser teleport check now asserts camera framing as well as the win. A new native outcome-menu test covers Follow framing and Free-view preservation. The final native suite, Web build and focused browser proof were refreshed after this source change; the corrected screenshot was inspected directly.

## Independent acceptance

[Adversarial review](goal-region-adversarial-review.md): 9/10, Pass. No substantive missing features from the approved goal-region contract or pass1spec.md as superseded. The reviewer checked source, fresh native results, broad/focused browser evidence and the corrected screenshots. The report records the distinction between the broad pre-camera build and the final focused build.
