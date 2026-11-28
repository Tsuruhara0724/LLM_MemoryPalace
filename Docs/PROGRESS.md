# Progress

### 2026-11-27 — Group B paper placement and throws

- Releasing Grip leaves a paper at its new location. A quick release sends it in the direction of the controller's movement, then it slows to a stop. The paper stays within a 1.5 m horizontal radius of the starting position and can be grabbed again. Grabbing still starts the story, releasing stops the audio, and **Play word** still plays the bundled Spanish pronunciation.
- On `chen/redesigned-study`, Unity compiled and passed focused checks for the formal materials, all 14 furniture prefabs, editable scene UI, preparation timing, session/package compatibility, and VR click-to-learn and standing locomotion. All 25 Python regressions passed. The aggregate Unity checks stopped at the existing bathtub-length assertion. Quest hardware verification remains pending.

### 2026-11-27 — word pronunciation in formal VR Study

- A's furniture card and B's paper cards now have a **Play word** button using the bundled Spanish word clips. In B, Grip still grabs the paper and starts its story. Pressing A on **Play word** switches playback to the word clip.
- Unity compiled. Editor Play Mode checked both groups' clip selection, B's button raycast and grab, and the Initial Study and deadline guards using simulated input. The headset was not used for this check.

### 2026-11-27 — restart from completed Matching

- After all eight assignments, **Save Matching for Later** writes the usual session archive and latest package, then returns to Setup before switching to XR. In a fresh Play session, open **Researcher settings**, click **Load Local Quest Package File**, check the displayed participant and group, and click **Enter Loaded Remote Study**. In the Editor, the package written by Matching takes priority over app-file copies. The restored group follows the standard VR Ready and Initial Study entry.
- Unity compiled. Editor Play Mode checked the latest A package after a restart, a saved B package, and a synthetic C package. Each reached the prepared Ready gate with eight saved mappings and selected Initial Study as the next phase. Headset calibration was not exercised. The Door prefab now measures 0.95 m wide, 2.10 m tall, and 0.18 m deep.

### 2026-11-27 — formal story catalog and narration

- SampleScene loads [formal materials](../Assets/Resources/StudyMaterials/Formal.json), version `formal-haiku-5-5-2026-11-27-v1`. The catalog contains the 32 Spanish pool words, annotated stories, and one bundled Azure Speech WAV per word.
- Unity imported all 32 clips and the formal catalog passed its picture and audio checks. Editor Play Mode started Group C with the formal catalog. With simulated selections, each real learning card displayed its matching story and the local audio source advanced through the corresponding clip. Headset playback was not tested.

### 2026-11-26 — text-based PC Matching

Matching for A/B/C now uses eight bilingual rows with a furniture dropdown in each row. The dropdowns list the current Builder room's anchors in Builder order. If names repeat, the form numbers them and saves each match using the original anchor ID. A piece of furniture can be matched to one word at a time. The three-minute reminder, overtime logging and session save still use the existing flow into VR Ready.

### 2026-11-26 — draggable Group B paper cards

Group B's eight cards now show the Spanish word, English meaning, picture and story directly on each paper. Hold Grip while pointing at a card to grab it and pull it closer. The selected paper draws above the other papers and plays its bundled audio. Releasing Grip restores its original position and stops the audio. The 10-minute deadline and tracking-loss handling release a held card. This change applies to formal VR Study in B.

### 2026-11-26 — formal Study, PC assessment, and Unity Delayed Test

- After Initial Study, Start Study opens the formal 10-minute window. A and C follow the furniture cues, then can revisit furniture. A shows the Spanish and English words. C plays the bundled story when the full card opens. A/C can still save a view with Grip. B has eight matching paper faces on a plain background and plays bundled audio when a card opens. At 10:00, the learning controls and sounds stop and the handoff asks the participant to remove the headset and press Enter on the PC.
- The immediate assessment uses the Pre-test input layout with no timer. A/C then use the existing three-choice view test. A manually captured view takes priority over its Initial Study backup. Missing questions are marked unavailable. Answers appear after the last block. The existing named session archive in VRSessionPackages now holds the day-one assessment, snapshot paths, and both delayed response sets.
- Delayed Test is available on the saved Setup prefab. Mind Recall is a three-minute oral instruction before the app starts. Enter the Participant ID and choose a session if more than one is eligible. Round 1 gives no feedback. The eight-minute PC review uses the Matching camera and room for A/C and an eight-card overview for B. Story playback is manual for B/C. Review closes automatically into Round 2, which ends with answer feedback. Configure the existing external questionnaire URLs in Post Questionnaire Url and Delayed Questionnaire Url on the experiment controller. With no URL set, the result page names the existing form to complete.
- Unity compilation and the six focused compatibility checks passed. Play Mode exercised formal conditions A/B/C, the 600-second boundary, local audio, manual and backup snapshots, and the immediate test through the existing PC input and spatial controls. A fresh Play session loaded all three archives and verified the delayed rounds, 480-second review and persisted scores. These checks used simulated VR input, a simulated clock and test audio. Quest Air Link and the live guidance provider were not exercised.

### 2026-11-26 — shared VR Initial Study

- A/B/C start from the existing Calibration and Ready flow. The furniture voice route guides one ordered pass. Participants find each target and press A to open the full word, meaning, picture and story card. The card is silent and its controls are hidden. It closes after 30 seconds of presentation and the next cue starts. Travel time is separate. The existing Ready panel displays the transition prompt after the eighth card.
- A/C write clean backup PNGs to the session's InitialStudySpatialSnapshots folder without altering manual captures. B skips capture. The existing guidance speech service is reused and the HUD names the current target if guidance audio is unavailable.
- Unity compiled. Editor Play Mode exercised all eight cards for each group with simulated controller selection, guide clips in the speech cache and a simulated clock. It verified the 30-second boundary, no narration or manual advance, tracking interruption, the transition prompt and PNG counts of 8/0/8. Focus, learning round, HUD, physical room, experiment regression and preparation checks passed. Quest Air Link controls, tracking and live guidance audio still need hardware verification.

### 2026-11-26 — A/B/C preparation and local study materials

- The main setup offers A/B/C, then runs the existing 32-word adaptive Pre-test, Room Builder, Matching, and VR Ready. Builder's 10-minute and Matching's 3-minute reminders and overtime records are preserved. Matching uses the existing session-package archive and records the group, room, assignments and local material version. This batch ends at Ready.
- Development sessions load the marked 32-word manifest in [StudyMaterials/Test.json](../Assets/Resources/StudyMaterials/Test.json) with the existing word pictures and a shared test tone. For a formal session, add `Assets/Resources/StudyMaterials/Formal.json` with a unique version, `developmentOnly` set to false, and one entry per pool word. Each entry retains the `word`, `story`, and `storyAudioResourcePath` fields. Audio paths are Resources-relative and omit the file extension. Install the approved clips and the word pictures, then turn off **Use Test Study Materials** on the experiment controller. Formal startup validates all 32 entries.
- Unity compilation, Preparation Exposure (35), and Experiment Regression (95) passed. Editor Play Mode verified A/B/C through the existing UI actions using the packaged room as a Builder fixture. Each group's session package was read back with its eight furniture assignments. The missing-formal-material case was checked. Air Link tracking and in-headset Ready are pending hardware verification. The full project check stopped at the unchanged furniture metric check with `Desk height is 0.75 m.`.

### 2026-11-24 — standing locomotion stays blocked after SDK reactivation

- Diagnosed the Play Mode / Air Link report against development revision `17a08d4`: Meta's `ScrollLocomotionGate` uses `ActiveStateTracker` (execution order +1) to reactivate the controller locomotion GameObjects after the experiment's Update. The old cached `metaStickLocomotionBlocked` flag then returned early forever. An isolated reproduction with the real SDK tracker confirmed this mechanism; no APK workflow is involved.
- Standing mode now disables each named controller/microgesture locomotion group's `InteractorGroup` and `LocomotionEventsConnection`, as well as hiding the group. Even during SDK GameObject reactivation, the disabled connection rejects both translation and rotation events. Subsequent Updates reassert suppression without replacing the saved original states. Ray/scroll gates, buttons, input references, native tracking and `FirstPersonLocomotor` are not disabled.
- Leaving standing mode, disabling/destroying the experiment, or replacing its rig restores the captured GameObject/component states. No SDK package source, scene, prefab, serialized field, calibration threshold, or seated input binding was changed.
- Unity compilation passed. VR Click-to-Learn: **119** assertions, including real SDK reactivation, blocked movement/turn forwarding during that interval, preserved ray/button fixture behavior, restored seated forwarding, originally disabled components, controller disable and rig replacement. Physical Room (100), Saved Room Profile (34), General VR Study UI (36), VR Learning Rounds (35), Comfort Vignette (25), Vignette Test (156), and Experiment Regression (95) also passed.
- The existing PhysicalRoomChecks built-room fixture still emits Edit Mode `Destroy` cleanup errors from the unchanged `FitFurnitureCollidersToRenderedGeometry`; its assertions pass. The final focused locomotion/UI run emitted no new errors. Editor remains stopped with a clean scene. Actual Air Link stick input, controller rays/buttons and head/hand tracking still require headset acceptance; no device test is claimed.

### 2026-11-23 — learning card on top when close; pointer drawn over the on-top card

- Learning card: it also draws on top while the viewer is within 0.5 m (`VrStudyPanelView.ViewerDistance` < `FadeStartMeters`). The existing fade (hidden by 0.35 m) is unchanged, and the switch is logged with the reason "viewer within 0.5 m".
- Pointer: the on-top card ignores depth and painted over the pointer's blue sphere and the end of its line. While the card draws on top, the line and sphere switch to on-top copies of the built-in UI material (`unity_GUIZTestMode` Always, Overlay queue), drawn after the card. They switch back to their normal depth-tested materials afterwards.
- Verification: Unity compilation passed. **Check VR Click-to-Learn** passed 109 (3 new for within 0.5 m, 3 new for the pointer); General VR Study UI (36), Furniture Gaze (72) and Experiment Regression (95) passed. Not yet checked on the Quest.

### 2026-11-23 — Builder instructions visible again

- Builder instructions: `Room_HudHint` showed the room timer instead of the controls whenever `roomExposureTiming` was set. Since the 10-minute building limit (`e9e53c0`) that timer runs for the whole Builder stage, so the instructions never appeared. The hint now always shows the controls. The timer moved to the title line in compact form (`CompactExposureTimerText`: "Remaining 08:22" / "Overtime +01:23"), because the full timer plus instructions need 61.7 px in the 60 px hint. Checked live in Play Mode: the title fits on one line and the hint uses 3 lines (46 of 60 px). The full timer text elsewhere is unchanged.
- Verification: Unity compilation passed; Preparation Exposure (35), Builder Delete Shortcut (19), Experiment Regression (95) and Validate Editable Scene UI passed.

### 2026-11-23 — Meta stick locomotion off in standing mode; hand UI and lighting accepted on the Quest

- Quest check by the researcher: the hand-locked general UI (offset 0, -0.06, 0.25; tilt 70°) and the restored headset room lighting look good.
- Bug found on the Quest: in standing mode the right stick still snap-turned the view and broke the room calibration. The game's own stick code was already off there (`HandleVrLocomotion` returns under `UsesFixedPhysicalFrame`), but the scene's `[BuildingBlock] OVRComprehensiveInteractionRig` runs Meta's own locomotion through its `FirstPersonLocomotor`. That covers right-stick snap turn (`ControllerTurnerInteractor`), left-stick slide (`ControllerSlideInteractor`) and hand micro-gesture turning.
- Fix: `UpdateMetaStickLocomotionGate()` (controller's `.VrComfort.cs` partial, called every frame from `Update`) switches off the rig's `LocomotionControllerInteractorGroup` and `MicroGesturesLocomotionHandInteractorGroup` objects while `UsesFixedPhysicalRoom` is true (standing VR, not the vignette test). Leaving standing mode restores each object's original active state. Seated mode is unchanged. The left-stick slide is blocked too, since it would break the calibration the same way.
- Verification: Unity compilation passed. **Check VR Click-to-Learn** passed 104 (4 new: standing uses the fixed room, the groups are switched off without touching other interactors, original states are restored, seated keeps them). Comfort Vignette (no errors), Vignette Test (156), Fixed Room and Ghost Entry (100, known edit-mode `Destroy` errors), General VR Study UI (36) and Experiment Regression (95) passed. The stick block itself is not yet re-tested on the Quest.

### 2026-11-23 — headset room lighting restored; darker lighting kept for the PC views

- Correction to the pilot notes: "Room too bright" (2:08) was the 3D room seen on the PC before room building, not the headset study room. The 2026-11-17 lighting fix (re-applied in `876ab83`) darkened both. Now `ApplyRoomLighting()` picks the lighting by view. The PC views (Setup, Builder, exploration, desktop study) keep the darker values: scene sun 1 and flat `roomAmbientColor`. While the participant is in the headset (`IsVrParticipantViewActive()`: Study, Recall and Result with `enableVrStudyMode`), it restores the earlier lighting: scene sun at 2, the old 1.1 directional fill light (now a separate "Headset Fill Light", only on in the headset) and the scene's own skybox ambient.
- New Inspector fields under **Headset Room Lighting**: `useBrightHeadsetRoomLighting` (on), `headsetRoomSunIntensity` (2), `headsetRoomFillLightIntensity` (1.1). Intensities apply every frame, so they can be tuned live in Play Mode. The Desktop Camera's post-processing (tonemapping) is unchanged and doesn't affect the headset camera.
- Verification: Unity compilation passed. **Check General VR Study UI** passed 36 (4 new lighting checks: PC Setup dark, headset bright, live tuning, return to PC). VR Click-to-Learn (100), VR Learning Rounds (35) and Experiment Regression (95) passed. Not checked visually in Play Mode or on the Quest.

### 2026-11-23 — hand panel offset and tilt tuned on the Quest (VR-03)

- `AnchorAtHand` now shows its offset and rotation in the Inspector and applies them every frame, so they can be tuned live in Play Mode. The researcher tuned them on the Quest: offset (0, -0.06, 0.25) m and tilt (70, 0, 0), in the left controller's space. These are now the script defaults and the saved `SampleScene` values (set through the live Editor and saved). The panels that add extra height above the HUD (word picture +0.19 m, two other hand panels +0.20 m) keep it on top of the new offset.
- Verification: Unity compilation passed; **Check General VR Study UI** passed 32 (it now asserts the new defaults); **Validate Editable Scene UI** passed. The angle is the researcher's own Quest judgement; other participants' hand postures were not checked.

### 2026-11-22 — general VR panels locked to the left controller (VR-03)

- New `Assets/Scripts/Runtime/AnchorAtHand.cs` replaces `FloatNearHand` and `FaceCamera` (both deleted; no scene or prefab referenced them). `MountVrGeneralPanel()` now parents each general panel (Ready gate, study HUD, recall/result panel, legacy word image and the other hand panels) to `vrLeftControllerAnchor` with a fixed local position (`vrGeneralUiHandOffset`) and a new fixed local rotation (`vrGeneralUiHandRotation`, default 35° X tilt). Turning the head no longer moves or turns the panels; moving or turning the hand carries them. The world-anchored learning card is unchanged.
- The offset keeps its field name and saved scene value (0, 0.18, 0.16), but it is now read in the controller's space (x right, y up, z forward) instead of head yaw, so the panels will sit somewhat differently on the Quest. Offset and tilt need tuning there.
- The compact hand HUD noted below as uncommitted was committed in `9d575ce`.
- Verification: Unity compilation passed with no errors. **Check General VR Study UI** passed 32 (the head-facing assertions were replaced: no camera-facing components, head motion and rotation do not move or turn the panel, the offset and tilt follow controller rotation). **Validate Editable Scene UI** passed. **Run Project Checks** still stops at "bed has geometry": `Resources/FurniturePrefabs/bed.prefab` references 5 assets that are not in the project, and there is no `Assets/Furniture Mega Pack` folder yet. The other groups passed one by one: VR Click-to-Learn (100), VR Learning Rounds (35), Fixed Room and Ghost Entry (100, with the known edit-mode `Destroy` errors), Saved Room Profile (34), Comfort Vignette (no errors), Vignette Test (156), Furniture Gaze (72), BirdView (80), Experiment Regression (95). Not checked in Play Mode or on the Quest.

### 2026-11-22 — learning card draws on top when other furniture hides it (BUG-003)

- From the pilot: an AC behind a bookshelf put the learning card inside the shelf. The card now draws over the room only while a piece of furniture other than the clicked one overlaps it (`Physics.OverlapBox` on the card) or blocks the line from the head to its centre or corners (five raycasts). Each frame is checked while the card is open, so it follows head movement. Its buttons stay clickable through that furniture. Walls, the clicked furniture and the other study cards keep depth testing. Changes are in `VrStudyPanelView.cs`, the controller's `.VrStudyFocus.cs` partial and `FindVrPanelButton`.
- Verification: Unity compilation passed with no console errors. **Check VR Click-to-Learn** passed 100 (8 new: clear room, overlap, click through, clicked furniture ignored, hidden behind, non-furniture ignored and still blocks clicks, restore). **Run Project Checks** stops at the existing "bed has geometry" furniture failure, so related groups were run one by one and passed: General VR Study UI (30), VR Learning Rounds (35), Furniture Gaze (72), BirdView (80), Comfort Vignette (no errors), Experiment Regression (95). Not checked in Play Mode or on the Quest; on-top rendering on the device and reading comfort are unverified.

### 2026-11-22 — restored lighting fix and Builder HUD hint from MemoryPalace

- JeanLuc's `7d0dbd2` (lighting) and `b612fe0` (Builder HUD hint) are in this repository's history, but the 2026-11-18 integration merges kept the older copies of the files, so both changes were lost. Re-applied them:
  - `EnsureSceneScaffold()` reuses the scene's directional light (`FindSceneDirectionalLight()`) instead of adding a second sun, and sets Flat ambient from the new `roomAmbientColor` Inspector field (0.42 gray). The scene `Directional Light` intensity is 1 (was 2), and the `Desktop Camera` renders post-processing, so the existing Neutral tonemapping applies.
  - `Room_HudHint` in `Stage_RoomBuilder.prefab` stretches left of Done, is 60 px tall and top-aligned, so the second line (1-4 step, WASD, Q/E zoom, rotate, wheel, Esc) shows.
  - Saving the scene also serialized `skipRoomExploration` at its script default (`true`); no behavior change.
- BUG-002 and the dropped 2026-11-17 and 2026-11-18 log entries were restored at the same time (see below).
- Verification: Unity compilation passed with no console errors; **Validate Editable Scene UI** passed. **Run Project Checks** stops at the existing furniture meter-scale failure ("bed has geometry", `Assets/Furniture Mega Pack` absent), so the other groups were run one by one and all passed: Fixed Room and Ghost Entry (100; the known edit-mode `Destroy` errors appear), Saved Room Profile (34), General VR Study UI (30), VR Click-to-Learn (86), Comfort Vignette (25), Learning Rounds (35), BirdView (80), Furniture Gaze (72), Builder Delete Shortcut (19), Participant Story English (113), Story Prompt Compatibility (38), Vignette Test (156), Experiment Regression (95), Preparation Exposure (35, story/VR minimums skipped by the testing bypass). Room brightness was not checked visually in Play Mode or on the Quest.

### 2026-11-20 — shorter story targets and focused repair

- Writer and repair prompts now target one sentence of 12–14 English words, leaving margin below the unchanged 20-word acceptance maximum. Participant instructions and shared 10–20-word / 1–2-sentence validation remain unchanged.
- The existing single repair request now focuses on invalid/missing/duplicate targets and supplies actual word counts, exact required English targets and validation diagnostics. Valid original stories are excluded from the repair story payload and merged back verbatim. Malformed/unknown-extra structure can still use full-target repair. No extra retry, local sentence truncation, fallback prose or model switch was added.
- Compilation and offline story prompt/repair and participant-English checks passed. Checks include partial repair merging, 21-word diagnostics, preservation of valid originals, malformed-JSON fallback, and unchanged 20-word validation. The new prompt was confirmed loaded after Play Mode ended. No live generation/API requests were issued; real model compliance remains to be tested on the next explicit generation attempt.

### 2026-11-20 — matching overtime reminder and recording

- Matching now uses a 180-second soft limit. If incomplete at the deadline, the shared preparation popup appears once. Acknowledgement permits further manual matching; previous choices are preserved, no choices are auto-filled, and incomplete mappings still block VR. Early valid submission is allowed.
- Reused `ExposureTimingData`, exposure logging/CSV helpers and the building-reminder overlay; renamed the shared modal's private fields accordingly. `furnitureAssignmentExposureTiming` is added to JSON/Quest packages and six `matching_*` CSV columns. Actual/overtime freezes at valid submission, before voice preparation. Session reset clears timing and the modal; story/VR testing bypass does not suppress matching reminders.
- Unity compilation passed. Preparation exposure, experiment regression and general VR UI checks passed. Matching checks cover the 179/180-second boundary, partial mapping preservation, modal guards, one-time acknowledgement, 37 seconds of overtime, timing freeze, package/CSV retention, complete-at-deadline behavior and session reset. Console reported zero errors. No Play Mode/headset test was run for this revision.

### 2026-11-20 — temporarily skip PC room exploration

- Added Inspector toggle `Skip Room Exploration` (`skipRoomExploration`), enabled by default. Self room proceeds from completed building to vocabulary screening; Example room proceeds from loading directly to screening. Building limit, overtime and saved-room behavior are retained.
- The existing two-minute exploration implementation remains intact. Uncheck the toggle on the experiment controller to restore it for subsequent entries. Skips log `room_exploration_skipped`; no exploration timing is fabricated, and total room time retains actual building time only. Setup/Finish labels follow the toggle.
- Compilation and preparation timing/export checks passed, including both skip paths. The loaded scene controller reports the toggle enabled; Console reported zero errors. No scene/prefab save was required.

### 2026-11-20 — exploration shortened to two minutes

- Per the revised protocol, Self-room exploration after building and Example-room exploration both use a fixed 120 seconds instead of 180. Early exit remains blocked and screening starts automatically at the deadline. The ten-minute building soft limit, overtime reminder and recording are unchanged.
- Updated participant UI text, timing/package checks and the current protocol documentation. Furniture matching retains its separate three-minute guidance.
- Console status reported no compilation failure. Offline timing checks could not run because the user's Editor was in Play Mode. A subsequent read-only constant query lost its Editor connection without an answer, so runtime verification was not completed. No command was issued to stop or restart the user's session.

### 2026-11-20 — room building plus fixed PC exploration

- Self room: 600-second soft building limit, with a one-time overtime modal and continued overtime recording until explicit completion. Valid building may finish early. Saved rooms then enter the existing PC first-person `RoomFamiliarization` stage for 180 seconds. Example room goes directly to the same 180-second exploration. Early Finish is hidden and rejected; the first deadline update automatically starts screening.
- Reused the existing exploration, timer, desktop movement and overlay canvas/text/button helpers. No scene/prefab rebuild or new stage IDs. Room timing is independent of the existing story/VR testing bypass, which remains unchanged.
- New additive `roomBuildingExposureTiming` retains building duration/overtime in JSON, Quest packages and six CSV columns. New-session `roomExposureTiming` identifies self/prepared exploration. Total `roomPhaseDurationSeconds` includes both Self-room phases. Legacy missing records remain optional.
- Unity compilation passed. Fourteen other offline check groups passed individually, including the updated room timing, CSV alignment, package round-trip, experiment, Builder and VR UI checks. The full aggregate stops at the unchanged `FurnitureMetricScaleChecks` Desk-height assertion (reported height 0.75 m); no furniture assets/checks were changed. Story/VR minimum-time assertions remain explicitly skipped while their existing testing bypass is enabled.
- Synthetic Play Mode flow passed 15 assertions: real Builder save → self exploration, early-exit rejection, deadline transition, visible/clickable overtime modal, continued overtime, export fields, reset and default exploration. A real Update advanced default exploration at 180.003 s; remaining milliseconds are recorded frame scheduling delay. Synthetic room files were removed, the popup was visually inspected, and the Editor returned to stopped mode with no dirty scene or Console errors. No headset test was needed for this PC-only flow change. Verification script: outer workspace `outputs/check-room-preparation-flow.cs`.
- During the final verification the Editor crashed and reopened. The previous log contains Meta/Oculus interaction exceptions, OpenXR action-set errors and a native Mono crash; the cause was not established. After reconnecting, compilation and the room timing/export checks passed, Play Mode was stopped, the scene was clean and Console reported zero errors. XR/SDK code was not changed as part of this task.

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

### 2026-11-18 — controller calibration kept for the session (JeanLuc, `4e3b2eb` and `8db44ec`)

Restored on 2026-11-22 from the MemoryPalace repository; the integration merge above kept this repository's docs and dropped it. The room measurements from that entry are left out: the zero-inset usable area below replaces them.

- Example room shrunk from 10 × 6 to 10 × 5 m: the bathtub alcove (three floor tiles, ceilings, side walls and trims) was removed, its back wall now closes the bathroom, and the bathtub moved against that wall (z −2.5 → −1.58). Furniture IDs and model keys are unchanged.
- Calibration is now two points with the right controller: rest it on floor marker A, pull the trigger, then B (C is an optional check that invalidates the calibration if it is off). A point is only accepted with the controller below 0.3 m. Errors report measured and expected distances.
- The calibration is kept for the whole app session, across studies and room rebuilds. Lost headset tracking and long frames pause learning instead of discarding it; a tracking-origin change, a headset recenter, a sudden pose jump between frames or **Recalibrate room** still discard it.
- Verification (in MemoryPalace): Unity compilation passed; **Check Fixed Room and Ghost Entry** passed (65, including new two-point, C-check, session-keep and recenter checks); the other offline check groups passed, except `PreparationExposureChecks`, which already failed because `SkipExposureForTesting` is on. Not tested on Quest: controller tracking over Air Link, the trigger capture, relocalization after the headset is removed, and the recenter event all still need a headset check.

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
| VR-03 | Controller-attached general UI | 3 | 6 | Tune hand offset and tilt on the Quest; redesign the layout for hand-locked use | Hand lock: offline checks (2026-11-22). Compact HUD committed in `9d575ce`. Quest pending |
| VR-04 | Physical room bounds in Self room Builder | 3 | 5 | Stop the virtual scale from enlarging the area; add a PC setup for room size | Source review only; Quest pending |
| VR-06 | No wall collisions for the participant | 4 | 1 | Decide through-wall feedback; Quest acceptance | Compiled; Run Project Checks passed (new wall check included); Quest pending |
| VR-07 | Room alignment (calibration) | 0 | 8 | Spike Stage tracking over Air Link | Not started |

VR-05 (headset build and PC-to-headset session handoff) was removed from scope on 2026-11-17.

## Log

Newest first. Record what changed, what was verified, and what was not.

### 2026-11-19 — learning card distance and fade

- The click-to-learn card no longer opens 0.5 m in front of the furniture (which could put it 0.25 m from the eyes). It opens 0.5–1 m from the participant's head, on the line toward the furniture and never past its near face, at the eye height sampled on opening. It stays world-anchored and still turns to face the participant.
- Closer than 0.5 m the card fades; by 0.35 m it is hidden and its buttons are disabled. It fades back in when the participant steps away.
- Verification: Unity compiled; with the Editor ticking, all offline check groups passed except the existing preparation-exposure failure. The Study focus check was updated for the new placement and now covers the fade. Not tested on Quest: comfort, readability at 1 m, and whether the card clips into tall furniture still need a headset check.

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

- Builder and study-room lighting: the code no longer adds a second directional light on top of the scene's (it reuses the scene sun), ambient is now Flat with the new `roomAmbientColor` Inspector field (0.42 gray) instead of the bright default skybox, the scene `Directional Light` went from intensity 2 to 1, and the desktop camera now renders post-processing so the existing Neutral tonemapping applies. Verified in Play Mode (Builder screenshot before/after); not checked in the headset, where the room is also darker now. **Not in this repository (checked 2026-11-22):** `roomAmbientColor` and the Flat-ambient code exist only in MemoryPalace; the integration kept this repository's lighting.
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
