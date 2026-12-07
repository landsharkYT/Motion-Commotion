# Goal-region adversarial review

Date: 2026-12-07

Rating: **9/10**. Verdict: **Pass**.

No substantive missing features from the approved [goal-region contract](../../design/win-zone-forgiveness.md) or [pass1spec.md](../../design/pass1spec.md), as superseded by later approved contracts, were found. No blocking defects remain from this review.

## Source review

The new success area uses the full target width with the approved 0.25-metre horizontal padding and 1-metre height. It remains separate from solid collision geometry. The fixture serializes the defaults, LevelEnvironment exposes Inspector controls, and its gizmo draws the derived region. Invalid goal configuration rejects Run before actions execute.

GoalArea checks circle overlap and swept-circle passage using side strips and rounded corner distances. This accounts for the ball radius while avoiding the false corner hits caused by expanding a rectangle on both axes. Physical evaluation captures a fresh ball-centre position for each physics step. Teleports check only their accepted destination, so neither the teleport nor its following physics step treats the intervening path as travel.

Run validates the full program and starting state before checking starting overlap. Position and Displacement can win at their current timestamp, including zero. Solid-overlap destinations retain their existing rejection and restoration behavior. ProgramRunner.Stop ends the instant-command drain, suppressing later actions at the same timestamp. Winning preserves velocity and commanded acceleration while freezing further execution and physics.

Goal evaluation excludes editing, Reset, paused execution and Sandbox. Success precedes same-step fall and deadline checks. Reset clears the outcome and retains the existing snapshot, program and template rules. Outcome wording remains unchanged.

## Visual review and resolved finding

The first teleport-win screenshot showed Level complete while the Follow camera still looked at the spawn. I withheld visual acceptance on that artifact. The correction frames a winning ball before displaying the outcome when the camera is following or returning to Follow. It preserves zoom and leaves Free view unchanged.

I inspected the refreshed [teleport-win screenshot](../screenshots/goal-teleport-win.png): the ball and marked target are visible below the unchanged outcome menu. Its snapshot records Won at t = 0, ball x = 8, camera x = 8, nondefault zoom retained, and gravity still 9.81 despite a following Weight command configured to zero. I also inspected [overshoot](../screenshots/goal-teleport-overshoot.png) and [Free-view preservation](../screenshots/goal-free-view.png). The overshoot remains non-winning after physical time advances; the Free-view result retains the manually selected camera position.

## Verification evidence

- [EditMode results](../results/editmode-results.json): 101 passed, including 13 goal-geometry and runner-stop cases.
- [PlayMode results](../results/playmode-results.json): 82 passed after the final production change. These include immediate Position/Displacement wins, invalid following instructions, solid rejection, starting overlap, Reset, Sandbox, adjustable bounds, unchanged solid geometry, high-speed crossing, pause, fall precedence, final-step deadline precedence and outcome-camera Follow/Free behavior.
- [Full browser results](../results/web-results.json): 36 checks passed with zero application errors on the goal implementation before the narrow outcome-camera correction.
- [Final goal browser results](../results/goal-web-results.json): three groups passed with zero application errors on the rebuilt final source. They verify teleport success and action suppression, teleport overshoot, and Free-view preservation. The focused run also changes zoom before success and asserts Follow framing and zoom preservation.

The broad browser suite and final focused suite used different builds. The broad result is not claimed as a rerun of every feature on the final camera build. The final focused run covers the presentation correction, and the full native suite passed after that correction.

## Review limits

Scene-view gizmo behavior was checked in source; I did not manually resize the region using the Unity Inspector. Browser input was automated. No physical touchscreen or trackpad hardware testing is claimed. The reviewer changed no production source.
