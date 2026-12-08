# Sound effects pass

Status: implemented. Focused verification passed: seven audio tests, six existing scene/audio regressions, and one drag-preview regression.

## Requested scope

- Use the authored Audio objects. Title and InGame both need sound effects.
- Music playback and volume controls belong to later passes.
- Classify every clip in this pass as `Sound effects` in code so future volume controls can distinguish it from music.
- `Win.ogg`: once on success, immediately after `GotIt.ogg` finishes.
- `Lose.ogg`: on failure.
- `GotIt.ogg`: immediately on reaching the goal.
- `BlockClick.ogg`: when blocks snap together.
- `MenuClick.ogg`: button presses.
- `Idle1.ogg` and `Idle2.ogg`: alternate, randomly choosing the first clip, with random intervals between 5 and 60 seconds.
- `Hurt1.ogg`, `Hurt2.ogg`, `Hurt3.ogg`: randomly selected collision reactions, played on every qualifying impact. There is no chance roll for Hurt.
- `Eureka.ogg`: 50% chance when pressing Play.
- Apply small random pitch variation to Hurt1–3, BlockClick and MenuClick through one shared playback function.

## Asset inventory

All 11 clips in `Assets/Audio` are covered by the request: Win, Lose, GotIt, BlockClick, MenuClick, Idle1, Idle2, Hurt1, Hurt2, Hurt3, Eureka.

`Assets/Music` contains Menu, Music1 and Music2. These are outside this pass.

## Approved playback rules

- Idle reactions play only in InGame while editing or running. Suppress them during pause, menus and outcomes. No idle reactions on Title. Alternate Idle1 and Idle2, randomly choosing the first. Start each random 5–60 second countdown after the previous voice finishes.
- Every qualifying collision plays a randomly selected Hurt clip. Default minimum impact speed is 1 m/s, with a shared 0.75-second cooldown. Resting contacts do not trigger repeated reactions. Expose the threshold and cooldown in the Inspector. The user explicitly rejected a proposed 50% Hurt probability; 50% applies only to Eureka.
- Success interrupts Idle, Hurt or Eureka. Play GotIt immediately, then Win immediately after GotIt finishes. Play this sequence once per successful attempt. Failure interrupts those voices and plays Lose once. Suppress subsequent collision and idle reactions during outcomes.
- Interface and block clicks use playback independent of character voices and may overlap them. Pitch changes must not retune sounds already playing.
- Retry and scene exit cancel old voices and pending Win playback.
- Apply a fresh random pitch between 0.95 and 1.05 to Hurt1–3, BlockClick and MenuClick through shared playback logic. Expose the range in the Inspector. Other clips retain their recorded pitch.
- BlockClick follows successful connections, including Direction attachment and nested equations. Invalid placements are silent.
- MenuClick follows accepted button presses. Existing pause, resume, reset, clear, removal and equation-confirmed cues do not receive additional dedicated clips in this pass.
- Eureka has a 50% chance only when Play starts a valid attempt. Rejected Play presses and resuming an attempt do not roll Eureka.

## Existing integration points

Title and Gameplay already contain authored Audio objects with FeedbackAudio, UIAudio and GameplayAudio. Clip assignments are empty. Retain these objects and author the sound assignments there.

Button, successful block placement, accepted run and outcome hooks already exist. Add collision reactions and idle scheduling. Goal overlap and valid teleport success share the outcome path, so both must play GotIt followed by Win. GotIt is approximately 0.399 seconds long; sequence playback from clip completion rather than a hardcoded delay.

Modal pause does not always emit the normal Paused event. Idle eligibility must account for actual session and modal state.

## Verification constraint

Use focused sound-effects and existing audio ownership tests for this pass. Do not run a Web build or the full browser suite.

## Authoring and ownership

`FeedbackAudio` on the existing Audio object owns sound policy, clip assignments and playback. It subscribes to session and workspace events. `BallBody.Impact` reports collision relative speed without owning sound decisions. `ButtonFeedback` plays MenuClick for accepted buttons, including buttons whose separate domain cue is suppressed to prevent duplicate session events.

Each Audio object has four independent click sources, GameplayAudio for orb voices and OutcomeAudio for scheduled Win playback. All are authored objects, with no runtime sound-object generation. A fifth simultaneous click reuses the next click voice. New impacts interrupt an existing non-outcome orb voice; they cannot interrupt outcomes. Idle waits for the voice channel to finish. Idle countdowns freeze while ineligible, and resume afterward. An already playing voice may finish while paused or inside a menu. Retry stops the voice sources and clears queued outcomes; brief interface clicks may finish.

The Gameplay prefab supplies effects to InGame and Sandbox. Idle additionally requires a level attempt, so Sandbox has no idle reactions. Title has no idle reactions or session subscriptions and plays interface clicks.

Tune idle interval, minimum impact speed, shared impact cooldown, Eureka chance and pitch range on FeedbackAudio in the Inspector. Each sound entry carries the `AudioCategory.SoundEffects` category, displayed as `Sound effects`, and its own volume. No music playback or master volume behavior is added.

GotIt and Win use the DSP clock and the actual GotIt sample count, with preloaded clips. See [Unity AudioSource.PlayScheduled](https://docs.unity.com/en-us/engine/6000.7/script-reference/unityengine/audiosource/playscheduled). No simulation delay or fixed 0.4-second timer is introduced.

## Reported console messages

The supplied log contained informational URP/Pipeline build messages, deprecated APIs, member-shadowing warnings, and earlier audio import metadata warnings. Audio assets now have matching case-sensitive filenames and metadata, with no Benuclick orphan present. Runtime fields were renamed with serialization aliases, the physics contact filter uses the current API, and test object lookups no longer request obsolete instance ordering. The CLI command-not-found message for `scene list` was an agent command typo, corrected to `scene list_open`.

The reported drag-time telemetry exception came from DirectionArrow's uninitialized private icon reference on cloned drag previews. DirectionArrow now acquires its required local ControlIcon in Awake. Numeric input remains a runtime binding; preview clones retain their graphic angle without sharing domain input bindings. A regression holds a real direction-assembly drag open long enough for telemetry to sample it.

The second focused test run was initially started before Unity had fully left Play Mode. It was cancelled after the Test Framework reported SaveModifiedSceneTask and ExitPlayModeTask errors. Subsequent runs must confirm Edit Mode before starting another PlayMode test run. The editor's ReleaseButton build warning is not attributed to project gameplay code or claimed fixed by this pass.

## Verification results

- [Sound effects: 7 passed](../verification/results/sound-effects-playmode.json).
- [Existing scene and audio regressions: 6 passed](../verification/results/sound-effects-scene-regressions.json).
- [Direction drag preview: 1 passed](../verification/results/direction-ghost-regression.json).
- [Authored references and categories](../verification/results/sound-effects-authoring.json): both Audio owners contain all 11 assigned effects, six independent sources and unique object IDs.

Runtime and PlayMode test assemblies compiled without warnings against the installed Unity libraries; Unity reported successful compilation after importing the changes. No full suite or Web build was run. Hardware listening and browser audio behavior were not checked in this pass.
