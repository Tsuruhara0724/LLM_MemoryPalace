# To be implemented

Recorded and clarified: 2026-10-31. Progress reviewed: **2026-11-17**, against the current source (source review only; no new checks run). **VR-02 is complete in source and offline checks; only Quest acceptance remains. VR-01 standing study mode and VR-03 left-controller attachment are implemented in source; room fit, the hand-locked UI redesign, and Quest acceptance remain pending. VR-04 enforces the build area in the Builder but not the physical-scale, PC setup, or export/headset requirements.** The former VR-05 (headset build and PC-to-headset session handoff) was removed from this backlog on 2026-11-17. Source: the researcher's request in this chat, including their adviser's recommendation to replace joystick navigation with physical walking.

This is the persistent backlog for the requested VR interaction changes. It lists **open work only**: finished items are in [FINISHED_FEATURES.md](FINISHED_FEATURES.md), and status and history are in [PROGRESS.md](PROGRESS.md). The [setup and study guide](Onboarding/README.md) and [architecture walkthrough](Onboarding/ARCHITECTURE.md) describe the current implementation. Update those guides when the changes ship.

## Requested behavior

| ID | Change | Status |
| --- | --- | --- |
| VR-01 | Replace joystick navigation with physically walking around the room. | Standing study mode implemented: 1:1 physical movement, no joystick translation or snap turns, vignette off, tracking-origin jumps cancelled. Room fit and Quest verification pending. |
| VR-02 | Keep the method-of-loci learning panel world-anchored at its furniture/locus; allow billboard rotation toward the user without face attachment. | Finished in source ([details](FINISHED_FEATURES.md#vr-02-world-anchored-method-of-loci-learning-panel)). Only Quest acceptance remains. |
| VR-03 | Redesign general VR UI to stay locked to the tracked hand/controller. The furniture learning panel follows VR-02. | Existing left-controller attachment implemented; hand-locked UI redesign pending. Offline checks passed for existing behavior; Quest interaction/recovery verification pending. |
| VR-04 | Constrain Self room Builder width and length to the configured physical room dimensions. | Partial: the Builder rejects floor tiles and furniture/wall-item footprints outside the area, draws the boundary, and blocks Done for oversized or loaded layouts. Dimensions are Inspector-only, the virtual scale can still enlarge the area, and export/headset validation is missing. |
| VR-06 | Remove room wall collisions for the participant so walking into a wall cannot shift the room calibration. | Implemented in source and offline checks ([details](FINISHED_FEATURES.md#vr-06-no-wall-collisions-for-the-participant)): tracked movement never collides; joystick collision is an Inspector toggle, off by default. Through-wall feedback and Quest acceptance remain. |
| VR-07 | Add a "calibrate room" step that aligns the virtual room with the physical study floor before learning. | Not started. Study entry places the room relative to wherever the participant stands; only eye height is calibrated. |

Items that are implemented in source with offline coverage move to [FINISHED_FEATURES.md](FINISHED_FEATURES.md). Their Quest acceptance checks stay here until tested on the target headset and study floor.

The existing **Self room / Example room × Self story / LLM story** design and eight screened target words remain the study baseline. This request changes locomotion, Builder bounds, and UI presentation. Preserve condition values, screening, story content/order, assignments, and scoring. Extend package/configuration data compatibly where the room limits require it; do not silently rename existing fields or break older packages.

## VR-01: Physical walking

**Requirement:** participants navigate by physically walking around the room instead of using the joystick to translate through it, particularly during method-of-loci learning.

Standing physical-walking mode, tracking during focus, and mode-specific instructions are finished; see [FINISHED_FEATURES.md](FINISHED_FEATURES.md#vr-01-physical-walking). Those do not establish room fit or physical reachability.

Implementation work:

- [ ] Map the virtual room and all required furniture targets into the available physical walking area. Review Self room Builder bounds and Example room placement together.
- [ ] Review snap turning, walking gain, recentering, tracking-loss recovery, and the movement vignette under the physical-walking design. Partly addressed in source: standing Study disables snap turns, forces gain 1, keeps the joystick vignette off, and cancels one-frame tracking-origin jumps after recentering or tracking recovery. Not yet reviewed on Quest.
- [ ] Verify standing-mode joystick blocking, turning, tracking continuity, and instructions on Quest, including before/during/after furniture focus.

Acceptance checks:

- A participant can reach all eight assigned learning locations and finish the route by physically walking, without joystick translation.
- Moving the joystick does not translate the participant in the physical-walking study mode.
- Head rotation, physical translation, and controller tracking remain correct before, during, and after opening a learning panel.
- Boundary fit and reachability are checked on the actual study floor for both room conditions; a virtual Builder boundary alone does not establish physical clearance.

## VR-02: World-anchored method-of-loci learning panel

Finished in source; the requirement, implementation, and completed items are in [FINISHED_FEATURES.md](FINISHED_FEATURES.md#vr-02-world-anchored-method-of-loci-learning-panel).

Implementation work:

- [ ] Run Quest acceptance for the checks below, including revisiting furniture and room rebuilds, which have no dedicated offline check.

Acceptance checks:

- Open a panel, turn the head, move the controller, and take a few physical steps: the panel remains at its furniture/locus.
- Walk to another viewing angle: the panel can rotate to face the participant while its world position stays fixed. Turning the head away does not pull it back into the center of view.
- The panel is legible and its displayed controls can be selected from intended viewing positions.
- Content, narration, route progression, and snapshot requirements still operate on the correct word/furniture assignment.

## VR-03: Controller-attached general UI

**Requirement:** general participant VR UI follows a tracked controller. The word/story panel described in VR-02 remains world-anchored.

**Redesign requested 2026-11-10:** redesign the general UI layout and presentation for use while locked to the tracked hand/controller. Its position and orientation should remain relative to that hand, rather than being repositioned by head yaw or automatically turned toward the camera. The redesign has not been implemented.

The method-of-loci persistent HUD (timer, route/review controls, subtitles, and instructions) and Ready gate instantiate `Resources/UI/VrStudyHud.prefab` and `Resources/UI/VrStudyStartGate.prefab`, using `VrStudyHudView` and `VrStudyStartGateView`. `MountVrGeneralPanel()` attaches Ready, study HUD, word-image, and recall/result panels to `vrLeftControllerAnchor` through `FloatNearHand`; `FaceCamera` handles viewer-facing orientation. The positional offset is expressed using head yaw, so head rotation can change that offset even though the parent is the controller. Fully head-independent placement and handedness behavior still need review. Furniture learning panels remain world-anchored. The existing left-controller attachment is recorded in [FINISHED_FEATURES.md](FINISHED_FEATURES.md#vr-03-controller-attached-general-ui).

Implementation work:

- [ ] Inventory participant VR panels and HUDs across Ready, Study, Recall, and Result, including runtime-created UI and scene-authored templates.
- [ ] Redesign general UI layout, sizing, spacing, and controls for hand-locked use.
- [ ] Lock general UI position and orientation to the hand/controller; replace head-yaw-relative offsets and automatic camera-facing rotation for these panels.
- [ ] Remove conflicting headset parenting and camera-relative pose updates for those panels.
- [ ] Keep the other controller's pointing ray and button interaction usable; check self-intersection, occlusion, and accidental selections.
- [ ] Define behavior when the UI controller is unavailable, tracking is lost, or handedness changes.
- [ ] Verify all relevant stages, including assessment options, replay, capture, Next/Finish, and readiness controls.

Acceptance checks:

- General UI moves with its assigned controller, independently of head rotation.
- Turning the head while holding the hand still does not move or rotate the general UI; moving or rotating the hand carries the UI with it.
- The world-anchored furniture learning card remains fixed when that controller moves.
- Required controls remain reachable and legible, and tracking recovery produces no duplicate or stranded panels.

## VR-04: Physical room bounds in Self room Builder

**Requirement:** configure the physical room's usable width and length in meters before building. The participant cannot create a Self room wider or longer than those dimensions.

Current implementation has `selfRoomPhysicalLengthMeters`, `selfRoomPhysicalWidthMeters`, and `selfRoomVirtualMetersPerPhysicalMeter` on the controller Inspector (0.5–12 m, NaN/infinity normalized; `SampleScene` saves 12 × 6 m at scale 1). `GetSelfRoomBuildAreaCellCounts()` rounds down to whole cells. `PaintGridFloorCell()` and the furniture/wall-item preview reject cells outside the area, using rotated footprints. `TryValidateSelfRoomBuildArea()` blocks **Done** with an explanation, is re-run when the Inspector values change, and applies to loaded layouts, which are re-centered but not clipped. The grid limit multiplies physical dimensions by the virtual scale (1–12), so a scale above 1 still enlarges the area beyond the measured room. Inspector defaults are not measurements of the study floor. The finished Builder outline, revalidation, and nine-furniture gate are in [FINISHED_FEATURES.md](FINISHED_FEATURES.md#vr-04-physical-room-bounds-in-self-room-builder).

Implementation work:

- [ ] Provide a clear PC setup for the researcher to enter usable physical width and length, rejecting zero, negative, or invalid input. Currently Inspector-only, with values clamped to 0.5–12 m rather than rejected.
- [ ] Enforce virtual room width <= configured physical width and virtual room length <= configured physical length in the physical-walking layout. Grid rounding already rounds down; the scale multiplier above 1 still enlarges the allowed room beyond the measured space.
- [ ] Apply the same limits to drawing/resizing walls, placement, rotation, loaded layouts, finalization, and session export. Include full furniture footprints, not only their center points, when checking bounds. Done for floor painting, furniture and wall-item placement with rotated footprints, loaded layouts, and finalization; session export does not check or record the bounds.
- [ ] Record the bounds and room geometry in the session package and validate them again before headset learning. Confirm the actual usable area/alignment on the headset.
- [ ] Check Example room fit separately under VR-01; this Self room constraint does not establish that a preset room fits.

Acceptance checks:

- For a configured width W and length L, attempts to build, load, or export a room exceeding either dimension are blocked.
- A room at the representable grid limit fits within W × L; rounding and rotated furniture do not cross the boundary.
- Changing limits below an existing layout's size blocks completion until corrected.
- The headset receives the same room dimensions/geometry and all required learning locations fit the measured area.

## VR-06: No wall collisions for the participant

**Requested 2026-11-17:** remove wall collisions for rooms, so that the participant colliding with a virtual wall does not break the room calibration (the alignment between the virtual room and the physical floor).

Implemented 2026-11-17; the finished items are in [FINISHED_FEATURES.md](FINISHED_FEATURES.md#vr-06-no-wall-collisions-for-the-participant). Remaining work:

- [ ] Decide what the participant sees when their head passes through a virtual wall (for example fade or warning), if anything. Currently nothing happens; the camera simply passes through.

Acceptance checks:

- In standing mode, walking into and through a virtual wall and returning leaves furniture at the same physical floor positions as before.
- Calibration and eye height stay correct for the rest of the session after any wall contact.
- Furniture selection rays are still blocked by walls where intended.

## VR-07: Room calibration

**Requested 2026-11-17:** add a "calibrate room" step so the virtual room lines up with the physical study floor (position and heading), not just with where the participant happens to stand.

Current behavior: when Study starts, `TryInitializeVrRig()` calls `PlaceVrRigAtEyePose()` to put the participant's current head at the room's spawn point (`vrStudyEntryPosition`) facing `cameraYaw`. The room is therefore anchored to the participant's pose at that moment, not to the physical room. Eye height is calibrated (`vrStudyEntryEyeHeight`, `MaintainVrStudyEyeHeight()`), and tracking-origin jumps are cancelled, but there is no floor-position or heading alignment and no way to redo it. VR-06 now keeps an alignment from drifting; this item creates it.

Implementation work:

- [ ] Decide the calibration method, for example: stand on a marked spot facing a marked direction and confirm; point the controller at two physical corners; or use the Quest boundary/guardian origin.
- [ ] Add a researcher-run **Calibrate room** action before Study (and before the Self room walk-through if needed) that sets `vrRigRoot` so the virtual room's origin and heading match the physical reference.
- [ ] Keep eye-height calibration separate and unchanged unless the chosen method also measures the floor.
- [ ] Allow recalibration mid-session (for example after a Quest recenter or tracking loss) without restarting the session or losing study progress.
- [ ] Show the physical build area outline (VR-04 width × length) in the headset during calibration so the researcher can see that it matches the real room.
- [ ] Record the calibration (method, time, offsets) in the session log/package so analysis can tell whether alignment changed during a session.
- [ ] Add an offline check that calibration places the room origin and heading at the reference pose regardless of the participant's starting pose.

Acceptance checks:

- After calibration, the virtual build-area corners and walls sit on the taped physical corners/walls of the study floor within a stated tolerance.
- Calibration gives the same result whichever position and direction the participant starts from.
- Recalibrating mid-session restores alignment without moving furniture relative to the room or resetting progress.
- Alignment holds for the whole session when walking, including walking through virtual walls (VR-06).

## Details to resolve during implementation

These are open design details, not decisions already made by the researcher:

| Detail | Why it matters |
| --- | --- |
| Measured usable room dimensions, any clearance margin, and initial alignment | Width/length are mandatory Builder limits; actual meter values and study-floor alignment still need to be supplied. |
| Study mode selection and physical-area fit | Standing Study currently uses 1:1 walking with both joystick movement and snap turns disabled. Seated/controller mode remains selectable; confirm the study configuration and measured room fit. |
| Starting eye height by posture | Seated and standing modes share the configured entry eye height; posture-specific calibration or tuning remains to be decided. |
| Point-only/dwell activation versus point-and-trigger selection | The user described pointing at furniture. The current implementation requires a trigger click; this request does not settle changing that trigger. |
| Panel offset, billboard smoothing, dismissal, and number of simultaneous panels | Current placement is 0.5 m beyond furniture, at eye height sampled on opening, with vertical-axis billboard rotation. Tune and verify the interaction on Quest. |
| Controller placement and handedness | Left-controller attachment exists. Wrist/palm tuning, head-yaw-relative offset behavior, handedness switching, and recovery still need review/verification. |
| Which general panels belong on the controller | Confirm the panel inventory, including assessment UI; desktop preparation UI has no controller attachment requirement. |
| Behavior of the joystick-triggered vignette | Current activation follows joystick translation only. Do not automatically apply it to physical walking as part of this request. |

## Implementation entry points and validation

- [Controller](../Assets/Scripts/Runtime/MemoryPalaceExperimentController.cs): `HandleVrLocomotion`, `ApplyVrPhysicalWalkingGain`, `UpdateVrStudyPanelPose`, `vrLeftControllerAnchor`, and `vrRightControllerAnchor`.
- [Study focus partial](../Assets/Scripts/Runtime/MemoryPalaceExperimentController.VrStudyFocus.cs): `TryEnterVrStudyFocus`, `EnsureVrStudyFocusHud`, and `UpdateVrStudyFocusHud`; [panel view](../Assets/Scripts/Runtime/VrStudyPanelView.cs): `PlaceAt` maintains headset clearance.
- [Scene VR UI partial](../Assets/Scripts/Runtime/MemoryPalaceExperimentController.SceneVrUi.cs), [comfort partial](../Assets/Scripts/Runtime/MemoryPalaceExperimentController.VrComfort.cs), and [scene UI notes](../Assets/Scenes/EditableSceneUI_README.md).
- [Package contracts](../Assets/Scripts/Data/ExperimentModels.cs): `VRSessionPackage`; controller export/load methods provide the existing transfer foundation.
- [Entry scene](../Assets/Scenes/SampleScene.unity) and [room models](../Assets/Scripts/Data/RoomSpecModels.cs): saved Inspector tuning, templates, and room geometry.

When implemented, compile in Unity, inspect Console errors, and run **Run Project Checks**, **Check VR Comfort Vignette**, and **Validate Editable Scene UI** outside Play Mode as relevant. Revise interaction checks to match the approved behavior while preserving data and progression contracts. Never invoke `RunBatch` methods in the interactive Editor.

Dated verification records are in [PROGRESS.md](PROGRESS.md#log).

Complete focused Quest checks for physical reachability, head/hand tracking, world/controller anchoring, UI selection, readability, snapshots, and frame time. Offline checks cannot establish these outcomes. Record the tested build/device/settings and move items to [FINISHED_FEATURES.md](FINISHED_FEATURES.md) and log them in [PROGRESS.md](PROGRESS.md) only after the behavior is verified.
