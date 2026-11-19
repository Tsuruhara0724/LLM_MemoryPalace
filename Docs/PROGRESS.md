# Progress

### 2026-11-19 — height-only calibration fix

- Live diagnosis found a 0.10144 m Y-only tracking-frame offset after accepted A/B calibration; the enabled Meta FirstPersonLocomotor writes the rig origin to its capsule feet even without stick input.
- Hold the calibrated floor Y before integrity validation and in native tracking/before-render height callbacks. Only valid, unit-scale frames with matching horizontal position/yaw are eligible. Native local HMD height/crouching is unchanged; joystick logic, SDK locomotion components and horizontal/yaw invalidation remain unchanged at the researcher's request.
- Unity compilation and five focused offline groups passed (room/ghost, saved room, learning rounds, BirdView, gaze). Play Mode synthetic repeated height-write/crouch checks passed 31 assertions across Study/Recall/Result, including retained turn invalidation. Console ground truth reported zero errors after Play verification; Editor returned to stopped mode. Script: outer workspace `outputs/check-physical-height-only.cs`. Headset acceptance still pending: record A/B, keep sticks neutral, stand/crouch, and confirm the calibrated state persists.

### 2026-11-18 — Ghost checks limited to entry/recovery

- Virtual floor coverage, furniture colliders and render-bound checks now gate START and explicit recovery only. Active Study/Recall can pass through virtual geometry without triggering Ghost, stopping narration/timers, or offsetting the 1:1 frame. Real-area margin, tracking and calibration-frame protections remain active.
- Unity compilation and five check groups passed (PhysicalRoomChecks, PhysicalRoomPersistenceChecks, VrLearningRoundChecks, BirdViewChecks, FurnitureGazeChecks). A separate Play Mode synthetic scene passed 10 assertions for entry clearance, active Study/Recall virtual overlaps, real-boundary rejection and recovery. Editor returned to stopped mode; auto tick enabled. Test scripts are under the outer workspace `outputs/check-ghost-entry*.cs`. No headset acceptance claimed. Existing `FitFurnitureCollidersToRenderedGeometry` calls to `Destroy` during the built-room Edit Mode fixture emit cleanup errors; those logs were inspected and the unrelated cleanup code was left unchanged.

### 2026-11-18 — collaboration main / PR #7 integration

- Merged JeanLuc's `8db44ec` controller calibration and session retention, preserving the local zero-inset corner markers, measured room dimensions, default room and BirdView comparison work. Pre-update checkpoint: `595ba86`.
- Unity compiled; 15 offline check groups passed outside Play Mode. The existing preparation exposure check still fails with the testing bypass enabled. Headset/Air Link acceptance remains pending. See [integration details](VR_COLLABORATION_INTEGRATION.md).

### 2026-11-18 — measured usable walking area

- Updated Controller defaults and saved `SampleScene` to 10.5 × 5 m at scale 1. Calibration marker inset is zero: A=(0,0), B=(10.5,0), C=(0,5), measured from the usable-area corner rather than the real classroom walls. Existing 0.5 m runtime centre clearance remains separate from calibration spans.
- Builder outline and exported frame retain 10.5 × 5 m; the unchanged one-metre grid fits 10 × 5 complete tiles. Existing larger layouts, including the approximately 5.83 m-wide prepared room, require editing before standing-mode learning; no automatic scaling or cropping.
- Unity compilation passed; PhysicalRoomChecks (77 assertions), PhysicalRoomPersistenceChecks, ExperimentRegressionChecks, VrLearningRoundChecks and BirdViewChecks passed. Saved scene values were read back as 10.5 / 5 / inset 0 / scale 1. No headset tracking or physical-room acceptance claimed.

> This is the collaboration snapshot imported with JL PR #5 on 2026-11-18. For additional local features and integration verification, see [VR_COLLABORATION_INTEGRATION.md](VR_COLLABORATION_INTEGRATION.md).

Current status of the VR interaction work, plus a dated log. Open work: [TO_BE_IMPLEMENTED.md](TO_BE_IMPLEMENTED.md). Finished items: [FINISHED_FEATURES.md](FINISHED_FEATURES.md). Bugs: [BUGS_TO_FIX.md](BUGS_TO_FIX.md).

## Status

Last updated: 2026-11-17. "Done" and "Open" count implementation items in the two docs above. Offline checks do not establish Quest behavior.

| ID | Feature | Done | Open | Next step | Verification |
| --- | --- | --- | --- | --- | --- |
| VR-01 | Physical walking | 3 | 3 | Fit the virtual room and furniture into the measured walking area | Offline checks; Quest pending |
| VR-02 | World-anchored learning panel | 6 | 1 | Quest acceptance, including revisits and room rebuilds | Offline checks; Quest pending |
| VR-03 | Controller-attached general UI | 1 | 7 | Finish and verify the compact hand HUD (in progress, uncommitted), then lock panels to the hand | Existing attachment: offline checks. Compact HUD: not yet compiled or checked |
| VR-04 | Physical room bounds in Self room Builder | 3 | 5 | Stop the virtual scale from enlarging the area; add a PC setup for room size | Source review only; Quest pending |
| VR-06 | No wall collisions for the participant | 4 | 1 | Decide through-wall feedback; Quest acceptance | Compiled; Run Project Checks passed (new wall check included); Quest pending |

VR-05 (headset build and PC-to-headset session handoff) was removed from scope on 2026-11-17.

## Log

Newest first. Record what changed, what was verified, and what was not.

### 2026-11-19 — VR-08: standing movement by default

- The VR movement choice on the furniture-assignment screen now starts on **Physical Walking (Standing)**; the researcher can still switch to seated. Enum values and the session-package field are unchanged.
- Three offline checks relied on the old seated default and now set seated explicitly (Study focus, General VR study UI, BirdView). With the Editor ticking, all offline checks pass except the existing preparation-exposure failure. Not tested on Quest.

### 2026-11-19 — desktop UI fixes and stage prefabs

- Fixed the desktop scene UI layout bugs listed in [FINISHED_FEATURES.md](FINISHED_FEATURES.md#ui-audit-2026-11-19-desktop-scene-ui-layout-bugs): unnecessary scrollbars (Setup, explore room, assignment, study), cut-off titles, overlapping context overlay text, the word-image label box, the header badge, and questionnaire slider handles.
- Saved the other 10 desktop stages and all 5 overlays as connected prefabs in `Assets/Prefabs/UI/` (Room Builder already was one). Control names are unchanged. `Story_SentenceTemplate` was rebuilt without its broken component: a `MemoryPalaceSentenceAssignmentRow` stored with an in-scene script that no longer loads and that no code uses. Unity refuses to save it in a prefab.
- Brought branch `jeyshel/legacy-ui-review` (BUG-001 fix) into this repository without merging it.
- Verification: **Validate Editable Scene UI** passed. 13 of 14 offline check groups passed, run one by one. Preparation exposure fails as before (`SkipExposureForTesting`), and the furniture metric-scale check fails because `Assets/Furniture Mega Pack` is absent from this checkout ("bed has geometry"). Desktop Play Mode screenshots of every stage, with no Console errors. Not tested on Quest or at other window sizes.

### 2026-11-18 (personal project)

- Integrated JL PR #5 after pushing the pre-integration checkpoint `bec42af` to the personal repository. Preserved the local default room, furniture sizes, eye height, research features and physical-room calibration/persistence.
- Unity compiled; 15 offline check groups and Editable Scene UI validation passed. The connected Builder prefab and compact hand HUD passed an asset smoke check. Python checks passed: delayed test 25, local TTS 2.
- The existing exposure-timing test fails with the local `SkipExposureForTesting = true` switch, as it did before integration. Preserved this testing choice. Quest/Air Link and live speech remain untested. See [integration details](VR_COLLABORATION_INTEGRATION.md).

### 2026-11-17

- VR-06 implemented: tracked head movement and walking gain no longer collide with walls or the room footprint; joystick collision is the new off-by-default `vrJoystickWallCollision` Inspector toggle. Added the standing/seated through-wall check to **Check VR Click-to-Learn** (now 86 checks).
- Room Builder desktop UI (`EditableSceneUI/StageRoot/Stage_RoomBuilder`, 109 objects) saved as the connected prefab `Assets/Prefabs/UI/Stage_RoomBuilder.prefab`. Control names are unchanged, so name binding still works. Edit the prefab to change the Builder UI. **Bake Legacy UI Into SampleScene** would still replace the instance with plain objects.
- Verification: Unity compilation passed; **Validate Editable Scene UI** passed; **Run Project Checks** passed twice, including **General VR Study UI** (28), which now also covers the uncommitted compact HUD. The first run failed one assertion in Click-to-Learn ("Configured walking gain remains active…"); it passed when run alone and in both later full runs. That assertion classes the sample as head rotation when the previous Editor frame was long (just after the recompile), so it is timing-sensitive. Not tested on Quest.
- Play Mode smoke test of the prefab Builder UI (desktop, no headset), driving the real buttons: Setup → Self room / Self story → Start opened the Builder; Fill area, Furnish and nine furniture buttons placed nine types (10 landmarks, 9/9 gate met); Save wrote the room JSON with the participant ID; after Remove, Load restored an identical layout; Done saved again and advanced to the pre-test. Placement used the controller's preview/place methods at chosen cells rather than mouse clicks in the viewport. Test JSON files were deleted afterward.
- Split the backlog: finished items moved to [FINISHED_FEATURES.md](FINISHED_FEATURES.md); this progress doc added. The backlog now lists open work only.
- Removed VR-05 from the backlog and from `AGENTS.md`.
- Added VR-06: walking into a virtual wall moves the VR rig (`ResolveVrHeadMovement()` clamps the head to the room footprint and collides with walls even at 1:1 walking), which offsets the room from the physical floor.
- Source review of VR-01, VR-02 and VR-04: VR-02 is finished in source; VR-01 also cancels one-frame tracking-origin jumps after recentering; VR-04 enforces the build area in the Builder but not the scale limit, a PC setup, or export. Review only; no checks were run.
- VR-03, in progress and uncommitted: compact hand HUD. `VrStudyHud.prefab` relaid out on a 600 × 348 canvas with matching button colliders; new `vrStudyHudWidthMeters` field (0.26 m, half the previous 0.52 m) keeps the original text size. Not yet compiled or checked in Unity, and not tested on Quest.

### 2026-11-13

- Builder size limits widened to 0.5–12 m with virtual scale 1 by default (`SampleScene` saves 12 × 6 m), and furniture metric sizes adjusted (commit `4a59b1d`).
- Study vignette set to 85/20; other Meta tunneling vignettes are suppressed while the study vignette is active (commit `b65daab`).

### 2026-11-10

- Camera rig placement moved to the outer Camera GameObject, and furniture learning panels anchored at the eye height sampled on opening (commit `9c3a1a8`). VR study controls and eye-height calibration integrated (commit `3c97a89`).
- Verification: Unity compilation and **Run Project Checks** passed through Unity CLI after the Camera-root movement and eye-height panel changes; `git diff --check` passed. The simulated joystick check uses isolated layout names to avoid the OpenXR `DPad` / Input System `Dpad` collision. The additional Camera-root placement fixture was later removed at the user's request, and recompilation passed after removal. No new Quest build/install, physical-floor acceptance, live narration/media verification, or separate editable-UI validation was established.

### 2026-10-31

- Backlog recorded from the researcher's request, including the adviser's recommendation to replace joystick navigation with physical walking.
