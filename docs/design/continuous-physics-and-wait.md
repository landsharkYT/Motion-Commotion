# Continuous physics and Wait

> Goal update: [Win-zone forgiveness and teleportation](win-zone-forgiveness.md) supersedes strict top-contact, approach-history and teleport-exclusion rules below. Goal overlap or physical passage wins; valid teleport destinations are checked immediately.

Status: Q1–Q15 resolved and approved. Implemented and verified with 88 EditMode tests, 73 PlayMode tests, 34 full browser checks and 4 focused equation-editor groups. Independent adversarial review: 9/10, Pass, with no substantive missing approved features. See [verification](../verification/reports/continuous-physics.md). The final implementation contract below is authoritative. Earlier sections record the interview and the behavior before this change.

## User report

A Force block produces no visible motion unless followed by Wait. Requested behavior: Force activates immediately; Wait only dictates the delay between forces.

## Source audit

Force already changes velocity immediately when Run drains instant commands. The physics adapter applies one impulse using the existing 0.1-second equivalent conversion. A valid Direction → Force program reaches command exhaustion at t = 0. The session immediately completes the attempt, the level marks it Lost, and no physics step moves the ball.

Physics uses manual scripted stepping. Both the runner and session gate steps on an active Wait. Removing the command-exhaustion completion call alone would still leave physics frozen and the runner's step-finishing method would reject a step without Wait.

The same observation problem affects velocity assignment, persistent commanded acceleration, gravity and starting velocity. Position/displacement are already visible instantly because they explicitly change position.

## Existing rules affected

CONTEXT.md, pass2spec.md and FoundationScope.md explicitly describe Wait as the only source of physics time and program exhaustion as a terminal failure/freeze. The proposed behavior supersedes those rules after confirmation. It should distinguish finishing the command sequence from ending the physical attempt.

The GDD's separate proposed Direction/Force/Duration system uses continuous applied force. This report does not automatically authorize that alternative. Retaining the current one-shot kick versus introducing continuous force must be decided explicitly.

## First decision frontier

1. Run advances physics continuously, including during Wait and after the command sequence ends, until the attempt ends or is paused/reset.
2. Force keeps its current single instantaneous kick, without pushing continuously through Wait.
3. Consecutive valid directed Force blocks without Wait execute at the same simulation instant; Wait explicitly separates command times.

These are recommendations awaiting user approval. Existing fresh-Direction and numeric validation requirements are unaffected unless explicitly changed.

## Dependent decisions

After settling continuous physics and force type, decide how unsuccessful attempts end: fall/out-of-bounds, resting without success, a configurable observation timeout, manual reset and Sandbox behavior. Program exhaustion can no longer itself cause failure if physics must continue afterward. Preserve successful-landing checks, pause/reset behavior, and suppression of remaining commands after terminal outcomes.

Also settle whether the observation clock includes all running physics time, the relationship between safety timeout and existing cumulative Wait limits, and whether any new UI wording is necessary. The user requires exact new UI text reviewed before implementation.

## Verification implications

Replace the kick-without-Wait zero-time-failure expectation with immediate velocity change followed by positive-time displacement. Verify Force → Wait → Force timing, same-instant consecutive kicks, zero Wait, post-sequence gravity/acceleration and clock progression, pause, reset, terminal landing/fall precedence and the approved attempt-end policy. Update finite-step test helpers and browser expectations that currently equate command exhaustion with attempt failure. Do not implement a hidden appended Wait as a substitute for the chosen lifecycle.

## Workspace preservation

Work is on Vincent-branch. Existing modifications to InGame.unity, BlockWorkspace.Equations.cs, EquationEditor.cs and RearrangementPhysicsTests.cs were present before this audit and must be preserved.

## First-round decisions

The user approved Q2–Q3:

- Force retains the existing single immediate kick.
- Consecutive valid directed Force commands execute at the same simulation instant unless separated by Wait.

For Q1, the user specified an independent running simulation clock with an implicit maximum duration. Wait is a buffer between forces, not the source of physics stepping. The maximum duration extends according to the number of blocks and the sum of Wait durations. The exact duration formula, what counts as a block, limits, expiry behavior and UI remain open and require discussion.

Candidate model for discussion: attempt duration limit = base observation allowance + per-executable-block allowance × executable-block count + total requested Wait seconds. This is a proposal, not an approved formula. Its elapsed clock measures total unpaused simulated time; Wait consumes part of the same timeline while delaying subsequent commands. Unused Wait budget must not be treated as a separate clock or a mandatory appended Wait.

## Second-round approvals

The user approved Q4–Q8:

4. Maximum simulation duration is an additive budget: base allowance + top-level block count × allowance per block + total Wait duration. Actual allowances are not settled yet.
5. Count every top-level Active command, including Direction and Wait. Exclude nested equations and numeric inputs.
6. One simulation clock governs physics, command delays and deadline consumption. Pause, Settings and equation editing freeze both the deadline and pending Wait delays. Paused wall time consumes no allowance.
7. Success or falling ends the attempt early. Otherwise the attempt continues until the budget expires and shows the existing Try again screen. Becoming stationary is not itself a terminal condition because later forces may be scheduled.
8. Display a small remaining-time indicator. Its exact wording remains subject to approval.

Force remains one immediate kick. Commands without intervening Wait execute at the same simulation instant. Command-sequence exhaustion does not end the attempt. Wait delays following instructions while physics continues.

Next decisions: default base/per-block allowances, any observation-only cap, Inspector/per-level configuration, effective Wait rounding, boundary-step precedence, Sandbox termination and exact timer display.


## Final approvals and implementation contract

Q9–Q15 approved. Default base observation allowance is 5 seconds, plus 1 second per top-level command, capped at 60 seconds for this observation portion. Add all effective scheduled Wait durations in full after this cap. The deadline is measured from Run on the same unpaused simulation timeline as physics and command scheduling.

Budget = ceil_to_step(min(base + count × per_block, observation_cap) + sum(effective_waits)). Effective positive Wait durations round up to whole physics steps, with the runner's existing rounding tolerance; zero Wait contributes zero. Count Direction and Wait commands, excluding nested values. All numeric expressions, including ordered mass changes, are validated before calculation. Capture the resulting deadline at Run; creating palette variants or opening menus does not recalculate it.

Expose base, per-block and observation-cap values as shared Workspace settings, with optional LevelDefinition overrides. Values must be finite; base and cap positive; per-block allowance nonnegative. A valid run must allow at least one physics step. Pause, Settings, Hint and equation editing freeze the clock, pending Wait and budget.

Force remains a single immediate kick using the existing conversion. Instructions without Wait run at the same simulation instant. Physics continues during Wait and after the instruction queue empties. Clear the current-command highlight after queue exhaustion. Wait delays all following instructions and never controls the duration of a kick.

After each physical step, evaluate landing/fall before deadline expiry. A successful landing on the deadline step wins. Any terminal outcome suppresses later commands on that boundary. Otherwise reaching the deadline ends the attempt as Lost with the existing Try again screen. Stationarity alone does not terminate it. Sandbox uses the same budget but ends without a level-failure screen; Reset restores editing.

Show a small clock icon and remaining time formatted exactly like 7.0 s beside gameplay controls. Show only during Running/Paused; hide in Ready and after completion. Use no extra caption or timeout prose. Reset clears budget and restores the pre-run physical snapshot and existing program/template lifetime rules.

Verification must cover force-only motion/landing, consecutive forces at t=0, delayed second force, coast after queue exhaustion, independent gravity/acceleration, fixed-step rounding, count/nesting rules, cap/per-level overrides, paused/menu clock preservation, terminal boundary precedence, sandbox expiry and reset. Older no-Wait-fails-at-zero and Wait-only-step expectations are superseded.

## Inspector configuration

Select `Assets/Settings/Gameplay/Workspace.asset`. Expand Simulation Budget to edit Base Seconds, Seconds Per Block and Maximum Observation Seconds. Defaults are 5, 1 and 60. Maximum Observation Seconds caps only the base-plus-block allowance, never the Wait sum.

Select a LevelDefinition such as `Assets/Data/Levels/PlaceholderLevel.asset`, enable Override Simulation Budget, and expand its Simulation Budget to configure that level. Sandbox always uses Workspace settings. Disabling an override restores shared settings. Changes made after Run affect the next attempt only.

The session calculates its deadline from validated compiled commands before applying any physical action. `SimulationTimeBudget` owns allowance arithmetic; `ProgramRunner` owns instruction delays and elapsed fixed-step time; `MotionCommotionSession` coordinates physics, landing/fall checks and deadline expiry. `SimulationHUD` displays the remaining allowance. Do not add a second physics clock or a hidden trailing Wait.

## Examples

- Direction → Force: both instructions execute at t = 0. Budget is 7 seconds. The ball then moves until landing, falling or the deadline.
- Direction → Force → Wait 2 → Direction → Force: the first kick occurs at t = 0 and the second at t = 2 seconds. Five top-level commands give a 12-second deadline from Run, leaving 10 seconds after the second kick if no outcome occurs first.
- A nested equation returning 2 seconds inside a single Wait counts as one top-level block. Its deadline is 8 seconds with default settings. The nested formula does not add another per-block allowance.
- If the observation allowance reaches its 60-second cap and effective Waits total 20 seconds, the deadline is 80 seconds. Pause time never contributes.
