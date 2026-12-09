# Continuous physics adversarial review

Date: 2026-12-07

Rating: **9/10**. Verdict: **Pass**.

No substantive missing features from the approved [continuous physics contract](../../design/continuous-physics-and-wait.md) or [pass1spec.md](../../design/pass1spec.md), as superseded by later approved contracts, were found in the reviewed implementation. No blocking defects remain from this review.

## Review findings

The runner still emits each Force as one immediate impulse. Consecutive instant commands share a timestamp, while Wait delays every following instruction. The session now advances physics after the command queue ends, using the same clock for physics, Wait and deadline consumption. Queue exhaustion clears the execution highlight without completing the attempt.

The budget uses validated, compiled top-level commands and rounded effective Wait durations. It counts Direction and Wait, excludes nested expressions, caps only the observation allowance, and captures the result at Run. Shared settings and per-level overrides are exposed in the Inspector. Invalid settings reject execution before physical effects.

Landing and fall evaluation precede deadline expiry and subsequent instruction dispatch. The final permitted step can win, and a terminal step suppresses later commands. Stationary attempts expire normally. Sandbox completion has no level-failure outcome. Pause and menu behavior preserve the clock and remaining allowance; Reset clears the budget and restores the physical snapshot.

The timer uses the approved clock icon and concise numeric wording. I inspected [force-only motion](../screenshots/continuous-force-only.png): the ball is airborne with only Direction and Force in Active, and the countdown is visible beside the world controls. I inspected [deadline failure](../screenshots/pass2-lost.png): the existing Try again dialog appears and the timer is hidden. The [nested time equation](../screenshots/rearrange-nested-time.png) fits within its Wait card without horizontal scrolling.

## Verification evidence

- [EditMode results](../results/editmode-results.json): 88 passed, zero failures.
- [PlayMode results](../results/playmode-results.json): 73 passed, zero failures. Confirmed the result includes the newly compiled per-level override and final-deadline landing test.
- [Full browser results](../results/web-results.json): 34 checks passed, zero browser errors. Includes force-only travel and landing, countdown formatting, frozen menu allowance, deadline failure, input validation, camera navigation, snapping and responsive layout.
- [Focused rearrangement results](../results/rearrangement-web-results.json): four groups passed, zero browser errors. Covers nested time driving Wait, mass execution, mouse/touch editing and template lifetime.
- [Layout results](../results/layout-results.json): passed, with 157 unique asset GUIDs, four build scenes, five assemblies and valid documentation links.

The review initially withheld acceptance because the saved test bundle omitted a newly added test and browser evidence was stale. The verification script now refreshes Unity assets and waits for compilation before test discovery. Fresh native results include that test, and both browser suites were rerun against the new Web build.

## Verification limits

Browser touch and trackpad gestures were automated or emulated. This review does not claim testing on physical touchscreen or trackpad hardware. No production source changes were made by the reviewer.
