# Vignette Test

On the main page, enter the participant ID and select **Vignette Test**:

- **Narrowing**: wide view to a small central opening.
- **Widening**: the same levels in reverse order.

Each direction runs ten levels for 15 seconds each, repeated twice without a break (about five minutes, excluding pauses). Level 1 is always the widest opening; level 10 is the smallest. A brief frame stall never skips whole levels.

## Controls

- Left stick: move; right stick: turn, exactly as in the formal seated-controller study.
- Either trigger: mark the current level as comfortable **and** sufficiently wide. Mark every acceptable level. Each press briefly flashes the screen; it does not take a screenshot or advance the test.
- A: start only. Pressing it again does not pause, restart or advance the test. B has no test action.
- PC operator: Space starts; Esc returns to the main page (or exits early if needed).

After both rounds, results are saved and a centered **Vignette Test complete** message is shown in the same VR room. The full view is restored, joystick movement and response recording stop, and head tracking continues normally. There is no automatic switch back to the desktop camera. Participants can remove the headset; the researcher then presses Esc to return to the main page. A remains start-only, and B remains unused.

Every marked level is retained separately for each round. Repeated presses at the same level in the same round produce feedback but not duplicate result entries. There is no ranking, replacement or automatic best-level selection. Removing/disconnecting the headset pauses timing; timing resumes automatically when valid tracking and headset presence return. Stop immediately if uncomfortable; the PC operator can end the test with Esc.

## Results

In Unity Play mode, results go to `VignetteTestResults/vignette_<unique-run-id>.csv` under the project folder. Builds use `Application.persistentDataPath/VignetteTestResults` instead. Each run creates its own file, saved at the start, on each mark and on exit/completion. No files are created before the test is started.

There are two result rows, one per round:

```csv
participant,direction,round,selected_levels,user_fov_degrees
"P001",Narrowing,1,3;4;6,106.67;93.33;66.67
"P001",Narrowing,2,4;5,93.33;80.00
```

The numbers above are illustrative. Empty fields mean no levels were marked in that round; an early exit leaves unattempted rounds empty. No reaction-time, movement, exposure or raw press log is stored. Results are Git-ignored.

## Shared implementation

The resource `Assets/Resources/VignetteTest/test_room.json` contains only the geometry from TEST01 session `20261022_170712`: 12 furniture anchors and 324 environment primitives. It has no stories, words, audio or participant identity. This mode does not open the learning UI or modify existing study answers.

Movement, collision, eye-height calibration and rendering reuse the formal study code. The mask is the assigned **Meta Comfort Vignette / TunnelingEffect**, not the legacy blurred-border mode. As in the formal study, it appears during joystick translation and clears when movement stops. Participants should evaluate each level while moving normally.

The widest FOV is calculated from the headset's visible image corners plus feathering, rather than interpolating from 360 degrees (which would waste levels outside the visible image). The smallest opening defaults to 20 degrees, adjustable via **Vignette Test / Vignette Test Minimum Fov** on the controller. Levels are evenly spaced in angular FOV. The result's FOV values are the same `User FOV` values used by the formal study; use the same headset and feathering when transferring a result. The original FOV is restored on exit.

While the study owns the mask, extra SDK locomotion/wall-penetration mask renderers and their mask writers under the Meta rig are temporarily disabled. Their previous enabled states are restored on exit; locomotion and input components are not disabled. This addresses the suspected overlapping-mask cause of the reported FOV plateau, but that diagnosis still needs confirmation on the headset.

## Checks

`Tools > Memory Palace > Check Vignette Test` runs synthetic offline checks outside Play mode, without saving scenes or participant results. It is also included in `Run Project Checks`. Automated checks do not replace a headset test of visibility, flash feedback and controls.
