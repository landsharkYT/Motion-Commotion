# Win-zone forgiveness and teleportation

> Updated defaults: [Goal contact tolerance](goal-contact-tolerance.md) replaces the oversized region described below. The current band uses 0.02 metres of horizontal grace and matches the visible strip's height. Teleport and swept-crossing behavior remain supported.

Status: Q1–Q7 approved. Interview complete. Implemented and verified: 183 native tests passed, the broad browser suite passed 36 checks before the camera refinement, and 3 focused checks passed on the final rebuilt player. Independent review: 9/10, Pass, with no substantive missing approved features. See [verification](../verification/reports/goal-region.md). The consolidated contract below supersedes earlier strict-landing and teleport-exclusion rules.

## Report

The player finds the win detection too small and strict. They request larger win hitboxes and success when teleporting to the target, especially through the pink Position equation, s = s₀ + v₀t + ½at².

## Current behavior

The Position equation instantly places the ball relative to the attempt's starting point. It preserves velocity and commanded acceleration. Placements overlapping solid geometry are rejected.

LevelAttempt currently requires physical contact with the referenced landing collider, evidence of approaching from above, a contact point near its top, and a sufficiently vertical contact normal. Position changes clear approach history and do not check success immediately. Earlier approved contracts explicitly excluded teleport-only success. The requested behavior would supersede that exclusion.

The current target spans x = 5 to 11 metres. Its top is y = -0.5 metres; the ball radius is 0.5 metres, so a ball resting on it has centre y = 0. A valid teleport onto that surface cannot establish the required earlier above-target history while resting there. The pictured default Position inputs produce 16 metres; at 0 degrees from the default spawn this overshoots the target rather than merely missing a contact tolerance.

The visible target, solid platform and success region need distinct meanings. Enlarging a solid collider would also change collisions; a more forgiving success region can be configured separately.

## Approved first-round decisions

1. Replace strict landing with entry into a goal region above the colored strip, allowing overlap by any part of the ball without requiring a downward approach.
2. Evaluate successful teleport destinations immediately and stop subsequent commands on success.
3. Retain rejection of destinations inside solid geometry, while allowing clear or touching destinations within the goal region to win.
4. Configure a separate success region in Unity Inspector with a Scene-view gizmo, leaving the platform's solid collision shape unchanged.

The user approved all four decisions. A successful arrival now means overlap by any part of the ball with the goal region, regardless of approach direction or settling. A valid Position or Displacement destination within that region should win immediately and suppress following commands. Teleportation still ignores the intervening path and rejects solid-overlap destinations. The success region is configured separately from solid geometry in the Unity Inspector and has a Scene-view outline.

This supersedes the earlier requirement that teleportation alone cannot win. The second round resolves dimensions, checking the starting position and high-speed traversal.

## Approved second-round decisions

5. Default region extends 0.25 metres beyond each horizontal end and 1 metre above the target's top surface, with no extension below the top. These values remain editable in the Inspector. Any ball overlap can therefore win before physical contact.
6. Editing and Reset never award success. Once Run begins, an already overlapping starting ball wins immediately before the first instruction.
7. Detect physical travel through the region between physics steps so fast motion cannot miss a thin region. Teleports check only their destination; jumping across the region to a destination beyond it does not win.

The user approved Q5–Q7. Existing success precedence over same-step fall/deadline remains applicable. Existing outcome UI wording remains unchanged. Whole-program preflight validation still occurs before any run or win check; invalid later instructions cannot be bypassed by an early teleport win.

## Consolidated approved contract

### Goal geometry

Use a success region separate from the platform's solid collision shape. Default bounds cover the full target width, extend 0.25 metres past each horizontal end, and extend 1 metre above the target's top. Do not extend the region below that top. Teammates can adjust the region in Unity Inspector and see its outline in Scene view. Do not enlarge solid geometry or add physical collision response to the success region.

For the current target, the default rectangle is x = 4.75 to 11.25, y = -0.5 to 0.5 metres. These are region bounds, not bounds for the ball centre. Any part of the ball overlapping the region counts, including edge grazing. Approach direction, velocity, physical platform contact and remaining at rest are irrelevant.

### Checking success

Validate the entire program and starting state before beginning an attempt. Once Run begins, check whether the starting ball already overlaps the region; if so, win before executing the first instruction. Editing, resetting or restoring a snapshot alone never awards success. Sandbox continues to have no level outcome.

During physics, check both current overlap and travel between the previous and current ball positions, accounting for the ball's radius. This prevents a fast ball from passing completely through the region between steps without winning. Evaluate success before same-step fall and deadline checks. Reaching the region on the last allowed step wins.

Position and Displacement commands continue to preserve velocity and commanded acceleration. Their destinations still must pass solid-overlap and world-bound validation. After a valid placement, check its destination immediately. Reaching the goal wins at the command's current timestamp, including t = 0, without requiring Wait or another physics step. A rejected placement restores the previous position and produces its existing error, never a win.

Teleportation does not traverse its intervening path. A destination beyond the goal does not win merely because the teleport crosses it. Physical swept detection must therefore never use a pre-teleport position as its segment start.

### Terminal execution

A win stops physics and instruction execution immediately. No following instruction may execute, even if it shares the winning command's timestamp and has no intervening Wait. The command runner must stop its instant-command drain when an action ends the attempt; merely setting Won inside the position handler is insufficient.

Reset clears the outcome and any previous travel history while preserving the existing program, template and snapshot restoration rules. Existing Level complete, Replay, Level Select and failure UI wording remain unchanged. No new gameplay copy is required.

### Scope and verification

Apply the new detection policy to the existing replaceable fixture and shared level mechanics. Do not create authored levels, scoring, new equations or a level editor. The shown default Position output of 16 metres still overshoots this fixture at 0 degrees; expanding the goal does not change equation arithmetic.

Verify default geometry, Inspector-adjusted bounds, edge overlap, near misses, physical crossing at high speed, valid Position/Displacement destination wins, teleport paths that cross but end beyond the region, solid-overlap rejection, ordinary collision behavior, same-instant instruction suppression, full preflight before a starting-overlap win, Ready/Reset exclusions, repeat attempts, Sandbox exclusion, pause behavior and final-step success precedence. Replace tests that require approach-from-above history or prohibit teleport-only success. Re-run the native and browser regression suites against the new implementation.

## Implementation ownership

`GoalArea` in Core performs circle/rectangle overlap and swept-circle checks, including rounded-corner near misses. `LevelEnvironment` derives the region from LandingSurface and its Inspector padding/height, and draws its Scene-view outline. `LevelAttempt` evaluates only running attempts. `MotionCommotionSession` checks validated starts, accepted teleport endpoints and physical steps, and stops `ProgramRunner` when the attempt ends. Physical sweep endpoints are captured per step, after any earlier teleport, so teleport paths cannot leak into physical goal checks.

Select `Assets/Prefabs/Levels/GapFixture.prefab` or an instance of the environment, then edit Goal Horizontal Padding and Goal Height on LevelEnvironment. Defaults are explicitly serialized on the fixture and also supplied by the component for newly authored environments. Invalid, missing or disabled goal configuration prevents Run before actions execute. Platform colliders and visible target art retain their existing dimensions.

### Outcome camera presentation

An instant teleport can finish before the camera's ordinary Running-only follow update. Before showing a winning outcome, frame the ball if the camera is already following or returning to Follow. Preserve its zoom. A manually panned Free view remains unchanged. This keeps the new immediate outcome visible without resetting the player's view controls. Verify both Follow and Free behavior through the real outcome menu.
