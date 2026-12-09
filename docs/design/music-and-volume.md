# Music and volume

Status: implemented; all twelve focused audio tests passed.

## Requested behavior

- Loop `Assets/Music/Menu.ogg` on Title and Level Select.
- In a level, pick Music1 or Music2, then play the other when the current track finishes. Continue alternating.
- Make the existing settings volume control functional and split it into `Master`, `Music` and `Sound effects`.
- Retain authored scene objects and UI. Build on the existing Audio objects and the sound-effects category introduced in the previous pass.

## Current facts

The project contains Menu.ogg, Music1.ogg and Music2.ogg. The previous sound-effects pass assigned all 11 effects to the Sound effects category but intentionally deferred music and volume controls. SettingsPanel currently handles close, Controls and Return to title actions; it does not bind functional volume controls.

## Approved playback and volume rules

1. Randomize the initial gameplay track, then alternate without a deliberate gap. Keep Menu running across the local Title/Level Select transition. Switch immediately when entering or leaving gameplay.
2. Continue music during editing, execution, pause, menus and outcomes. Retry preserves playback position; leaving the level stops its music. Outcome effects play over music.
3. Use only the three requested labels. Update live playback immediately. Master scales both categories while preserving their slider values. Zero mutes the corresponding category.
4. Persist volume settings on the device across scenes and restarts. Defaults: Master 100%, Music 50%, Sound effects 100%.
5. Keep settings access where it already exists in gameplay. Title and Level Select respect saved volumes without adding a new Title UI entry in this pass.
6. Muting music does not stop its timeline. Unmuting resumes the current track position. Automatic music is limited to Title/Level Select and InGame; Sandbox remains silent.

## Ownership and authoring

`MusicPlayback` belongs on the existing Audio object. Its Menu mode loops Menu; its Level mode requires a level-enabled LevelAttempt. MusicA and MusicB are authored AudioSource children. No new AudioListener or persistent audio GameObject is introduced. Scene changes stop the departing scene's music. Retry and gameplay pause do not restart or pause these sources.

Two sources alternate using the DSP clock and each clip's actual sample duration. Schedule the next track ahead of the current track's end, with no deliberate silence or crossfade. Both sources use recorded pitch. Music imports use Compressed In Memory with preload enabled to avoid fully decompressed buffers for long tracks.

`AudioVolumes` owns normalized 0–1 preferences. Keys are `MotionCommotion.Audio.Master`, `MotionCommotion.Audio.Music` and `MotionCommotion.Audio.SoundEffects`. Read saved values when needed, clamp them, and use defaults for non-finite data. Save accepted changes immediately through PlayerPrefs. Storage is local to the player/device or browser storage; clearing that storage resets defaults.

The effective gain is Master × category volume. FeedbackAudio additionally multiplies this by the sound entry's individual authoring volume. Apply volume changes to playing and scheduled sources without changing clips, playback positions or random pitch. Category settings remain independent when Master changes. No AudioMixer asset or logarithmic decibel slider is needed for this scope; gain is applied directly to the owned sources, so zero is silence.

SettingsPanel binds its three authored sliders and refreshes them without generating value-change callbacks. It owns view subscriptions, while AudioVolumes owns persistence. The only new visible labels are Master, Music and Sound effects. Existing Controls and Return to title buttons retain their placement and size.

## Verification scope

Use focused playback, volume and persistence checks. Confirm Unity has left Play Mode before starting a new PlayMode run. Do not expand this pass into a Web build or full browser suite unless needed to resolve a specific issue.

## Verification results

- [Twelve focused PlayMode tests](../verification/results/music-volume-playmode.json): five music/volume tests and seven existing sound-effects tests passed, with no failures or skips.
- Short synthetic clips verified the actual DSP-scheduled alternation through both transitions without waiting through full-length music. Muted tracks continued advancing and resumed at their current positions when unmuted.
- Tests exercised the authored sliders, live category gains, preservation of individual clip volumes, saved preferences across scene changes, menu continuity, pause/Retry continuity, Sandbox silence and one AudioListener per scene. Tests restore the player's prior saved values afterward.
- [Authoring checks](../verification/results/music-volume-authoring.json): both music owners have assigned tracks and distinct sources; the settings prefab has three enabled sliders and exactly the approved labels.
- Unity reported successful compilation. JavaScript syntax and changed-file whitespace checks passed. The browser verification script's obsolete disabled-Volume expectation was updated, but no Web build or browser run was performed.
- Physical speaker listening was not performed. PlayerPrefs persistence uses Unity's normal local storage; a complete application restart was not automated.
