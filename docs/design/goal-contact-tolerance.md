# Goal contact tolerance

Status: correction implemented; fifteen combined character/goal tests passed. The single adversarial reviewer rated the pass 9/10 with no substantive missing features. See the [review](../verification/reports/character-goals-adversarial-review.md).

This update supersedes the oversized defaults in [win-zone forgiveness](win-zone-forgiveness.md). The user reported wins while the ball still had a clear visible gap from the goal.

## Corrected geometry

The previous goal region extended 0.25 metres past each side of the platform and 1 metre above it. Circle overlap then also included the ball's 0.5-metre radius. This allowed success before the ball reached the visible colored strip.

New defaults are 0.02 metres of horizontal tolerance per side and 0.1 metres above the platform top. The existing target markers extend from y = -0.52 to -0.4; the platform top is y = -0.5. The success band now matches the visible strip's upper boundary rather than extending into open air. It does not extend below the platform top.

For the current fixture, the band is x = 4.98 through 11.02, y = -0.5 through -0.4. These remain Inspector settings on LevelEnvironment, with the same Scene-view gizmo. The physical platform collider and visible marker shapes are unchanged.

Use the ball's physical circle for success. The decorative points extending outside that circle do not award a win. A near side-edge pass may use the two-centimetre tolerance; clearly separated side, diagonal and overhead approaches do not win.

## Preserved rules

- Valid teleport destinations touching the band win immediately. Teleport paths ending beyond it do not win.
- Keep swept-circle checks for fast physical movement through the thinner band.
- Retain rounded-corner distance checks, whole-program validation and solid-overlap rejection.
- Reset and editing do not award wins. Sandbox has no goal outcome.
- Win stops subsequent commands and physics, retains same-step success precedence, and triggers Happy plus GotIt followed by Win.
- No new UI wording or creative level content is introduced.

## Verification scope

Check the pictured side-gap case, a body whose decorative outline alone reaches the goal, clear diagonal/overhead gaps, actual strip contact, teleport wins and overshoots, fast crossings, unchanged collider bounds, pause and failure precedence. The single adversarial reviewer covers this correction together with the sprite and Editor compilation work.

[Combined verification results](../verification/results/character-goals-playmode.json): 15 passed with zero failures or skips. Existing goal assertions were updated only where they explicitly required the superseded oversized bounds; teleport, sweep, validation and outcome assertions remain in place.
