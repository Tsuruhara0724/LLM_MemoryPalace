# Progress

> 2026-11-18 pilot update: manual room calibration (now two points with the right controller, kept for the whole app session), Ghost entry and fixed 1:1 standing movement are implemented; see [physical room calibration](PHYSICAL_ROOM_CALIBRATION.md). Saved Meta anchors are implemented but disabled pending Link hardware acceptance. The Stage-boundary approach below remains an alternative proposal. Researcher size-entry UI and hardware acceptance remain open.

Current status of the VR interaction work, plus a dated log. Open work: [TO_BE_IMPLEMENTED.md](TO_BE_IMPLEMENTED.md). Finished items: [FINISHED_FEATURES.md](FINISHED_FEATURES.md). Bugs: [BUGS_TO_FIX.md](BUGS_TO_FIX.md).

## Status

Last updated: 2026-11-17. "Done" and "Open" count implementation items in the two docs above. Offline checks do not establish Quest behavior.

| ID | Feature | Done | Open | Next step | Verification |
| --- | --- | --- | --- | --- | --- |
| VR-01 | Physical walking | 3 | 3 | Fit the virtual room and furniture into the measured walking area | Offline checks; Quest pending |
| VR-02 | World-anchored learning panel | 6 | 1 | Quest acceptance, including revisits and room rebuilds | Offline checks; Quest pending |
| VR-03 | Controller-attached general UI | 1 | 7 | Inventory panels, then lock them to the hand | Left-controller attachment and compact HUD: compiled, offline checks passed; Quest pending |
| VR-04 | Physical room bounds in Self room Builder | 3 | 4 | Add a PC setup for room size; stop the virtual scale from enlarging the area | Source review only; Quest pending |
| VR-06 | No wall collisions for the participant | 4 | 1 | Decide through-wall feedback; Quest acceptance | Compiled; Run Project Checks passed (new wall check included); Quest pending |
| VR-07 | Room alignment (calibration) | 0 | 8 | Spike Stage tracking over Air Link | Not started |

VR-05 (headset build and PC-to-headset session handoff) was removed from scope on 2026-11-17.

## Log

Newest first. Record what changed, what was verified, and what was not.

### 2026-11-18 room calibration for the real study room

- Room size set to the measured study room: `selfRoomPhysicalLengthMeters` 10.5, `selfRoomPhysicalWidthMeters` 5 in `SampleScene` (measured 10.5 × 4.96 m; 5.0 keeps whole 1 m Builder tiles, and 4 cm is within the 0.15 m calibration tolerance). The Quest boundary there is 9.43 × 3.97 m, which roughly matches the usable area inside the 0.5 m margin (9.5 × 4.0 m). Meta publishes no maximum boundary size; user reports put it around 7.6–9 m per side, so a single boundary cannot cover the 10.5 m length.
- Example room shrunk from 10 × 6 to 10 × 5 m: the bathtub alcove (three floor tiles, ceilings, side walls and trims) was removed, its back wall now closes the bathroom, and the bathtub moved against that wall (z −2.5 → −1.58). Furniture IDs and model keys are unchanged.
- Calibration is now two points with the right controller: rest it on floor marker A, pull the trigger, then B (C is an optional check that invalidates the calibration if it is off). A point is only accepted with the controller below 0.3 m. Errors report measured and expected distances.
- The calibration is kept for the whole app session, across studies and room rebuilds. Lost headset tracking and long frames pause learning instead of discarding it; a tracking-origin change, a headset recenter, a sudden pose jump between frames or **Recalibrate room** still discard it.
- Verification: Unity compilation passed; **Check Fixed Room and Ghost Entry** passed (65, including new two-point, C-check, session-keep and recenter checks); the other offline check groups passed, except `PreparationExposureChecks`, which already fails on `7d3e1ce` because `SkipExposureForTesting` is on. Not tested on Quest: controller tracking over Air Link, the trigger capture, relocalization after the headset is removed, and the recenter event all still need a headset check.

### 2026-11-17

- Builder and study-room lighting: the code no longer adds a second directional light on top of the scene's (it reuses the scene sun), ambient is now Flat with the new `roomAmbientColor` Inspector field (0.42 gray) instead of the bright default skybox, the scene `Directional Light` went from intensity 2 to 1, and the desktop camera now renders post-processing so the existing Neutral tonemapping applies. Verified in Play Mode (Builder screenshot before/after); not checked in the headset, where the room is also darker now.
- Builder HUD hint: the second line (1-4 step, WASD move, Q/E zoom, middle-mouse rotate, wheel, Esc) was cut off because `Room_HudHint` was 28 px tall with truncation. It now stretches left of Done, wraps, and fits three lines. Validate Editable Scene UI and Run Project Checks pass.
- Recorded BUG-002: controller ray starts at the headset camera center in Study; source review points to the camera fallback in `BuildVrPointerRay()`. Not reproduced on the headset.
- Runtime clarified: the study runs from the PC over Meta Horizon Air Link, with no standalone Quest build. VR-07 rewritten around Stage tracking on the Quest boundary (no per-participant calibration), with manual calibration as a fallback and an Air Link spike first. VR-04 trimmed: no export to or revalidation on a separate headset build; the limits are rechecked at Study start instead.
- Consolidated the backlog: removed the finished VR-02 and VR-06 sections and descriptions of finished work; their Quest checks are now one "Quest acceptance of finished features" section, and the VR-06 through-wall feedback question moved to the open design decisions.
- Added VR-07 (room calibration): a "calibrate room" step to align the virtual room with the physical study floor. Today Study entry anchors the room to the participant's pose at that moment; only eye height is calibrated.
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

### 2026-11-18 pilot integration verification

- Integrated independent per-word stories, preparation exposure records, two required VR learning rounds, head-gaze totals/segments, BirdView round filters, manual room calibration/Ghost entry, optional saved anchors, vignette testing, the updated default room and furniture dimensions onto main at `7d3e1ce`.
- Preserved upstream lighting, Builder hint layout, commercial-asset fallbacks and existing scene/prefab GUIDs. The procedural bathtub and installed-furniture sizing targets match the updated dimensions.
- Unity 6000.3.12f1 compiled in an isolated checkout. Fifteen offline check groups and editable Scene UI validation passed. The physical-room pause fixture now uses fixed positive timestamps so it also works immediately after batch startup.
- Delayed-test Python: 35 passed. Local TTS SSML: 2 passed. Frontend protocol check and staged whitespace check passed.
- `SkipExposureForTesting = true` remains intentionally enabled. Normal-mode PreparationExposureChecks consequently remains a known failure and was excluded from the 15-group integration run; this is not a claim that the full formal-timing suite passes.
- No Quest/Link hardware, native anchor restoration, live speech or formal timed pilot acceptance was performed. Saved room persistence remains disabled by default.
