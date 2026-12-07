# Continuous physics verification

Contract: [Continuous physics and Wait](../../design/continuous-physics-and-wait.md).

## Native tests

`python3 Tools/verify-unity.py`: 88 EditMode and 73 PlayMode tests passed. The script now refreshes assets and waits for compilation before discovery, so recently added tests cannot be silently omitted from an older assembly.

New coverage checks immediate force velocity, travel without Wait, two forces separated by Wait, consecutive kicks at the same instant, continued motion after queue exhaustion, paused clock and budget, Sandbox expiry, reset, count and nested-value rules, effective Wait rounding, observation cap, invalid configuration, per-level overrides, Run-time budget snapshot and successful landing on the final deadline step. Existing tests cover gravity, commanded acceleration, menu pauses, input validation, landing/fall policy and command suppression after terminal outcomes.

The camera outcome test now advances to the actual deadline rather than assuming a zero-duration Wait ends the attempt instantly. The native asset layout and documentation-link check passes.

## Browser verification

The new Unity Web build succeeded. `npm --prefix Tools run verify:web` passed all 34 checks with zero application errors. The browser drove a two-command Direction/Force program that moved and won without Wait, verified countdown formatting, froze remaining allowance in menus, and observed a stationary attempt fail at its deadline. Existing camera, block drag/snap/delete, numeric bounds, sidebar reflow, nested equations, controls reference and outcome behavior passed.

The force-only screenshot was inspected directly: the clock and remaining time are legible beside the world controls, only Direction and Force appear in Active, and the ball is airborne. The completed-attempt screenshot shows Try again with the countdown hidden. Results: `../results/web-results.json`. Screenshots: `../screenshots/continuous-force-only.png` and `../screenshots/pass2-lost.png`.

`MOTION_REARRANGEMENT_ONLY=1 npm --prefix Tools run verify:web` passed all 4 focused groups with zero application errors against the same build. It verifies symbolic inverse operations, Swap/Undo/confirmation, quadratic branch selection, time nested in Wait through deadline, template lifetime, calculated mass and touch rearrangement. The browser harness now waits for outcome layout and confirmed Ready state after Retry instead of clicking Clear during the transition.

## Scope preservation

The pre-existing InGame scene edits and equation-editor notation/touch changes remain intact. Nested equations in Wait now use the available card width instead of the literal-only 128-pixel width cap. No GDD content or team-authored geometry was regenerated.

## Independent review

[Adversarial review](continuous-physics-adversarial-review.md): 9/10, Pass. The reviewer confirmed no substantive missing features from the approved timing contract or pass1spec.md as superseded. The review includes source inspection, native/browser result inspection and direct screenshot checks.
