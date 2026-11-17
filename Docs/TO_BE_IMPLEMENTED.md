# To be implemented

Open VR work only. Finished items are in [FINISHED_FEATURES.md](FINISHED_FEATURES.md); status and dated history are in [PROGRESS.md](PROGRESS.md). Consolidated **2026-11-17**. Source: the researcher's requests, including their adviser's recommendation to replace joystick navigation with physical walking.

The **Self room / Example room × Self story / LLM story** design and eight screened target words remain the study baseline. Preserve condition values, screening, story content/order, assignments, and scoring. Extend package/configuration data compatibly; do not rename existing fields or break older packages.

## Open items

| ID | Feature | What is left |
| --- | --- | --- |
| VR-01 | Physical walking | Fit the room into the measured walking area; Quest review of turning, recentering and tracking recovery |
| VR-03 | Controller-attached general UI | Hand-locked UI redesign and its Quest checks |
| VR-04 | Physical room bounds in Self room Builder | PC setup for dimensions, scale limit, export/headset validation |
| VR-07 | Room calibration | Not started |
| — | Quest acceptance of finished features | VR-02 and VR-06 (and the finished parts of VR-01, VR-03, VR-04) |

## VR-01: Physical walking

**Requirement:** participants navigate by physically walking around the room instead of using the joystick, particularly during method-of-loci learning.

- [ ] Map the virtual room and all required furniture targets into the available physical walking area. Review Self room Builder bounds and Example room placement together.
- [ ] Review snap turning, walking gain, recentering, tracking-loss recovery, and the movement vignette on Quest under the physical-walking design.
- [ ] Verify standing-mode joystick blocking, turning, tracking continuity, and instructions on Quest, before, during and after furniture focus.

Acceptance checks:

- A participant can reach all eight assigned learning locations and finish the route by physically walking, without joystick translation.
- Moving the joystick does not translate the participant in the physical-walking study mode.
- Head rotation, physical translation, and controller tracking remain correct before, during, and after opening a learning panel.
- Boundary fit and reachability are checked on the actual study floor for both room conditions; a virtual Builder boundary alone does not establish physical clearance.

## VR-03: Controller-attached general UI

**Requirement:** general participant VR UI follows a tracked controller. The furniture learning panel stays world-anchored (VR-02).

**Redesign requested 2026-11-10:** lay out general UI for use while locked to the hand/controller. Its position and orientation should stay relative to that hand, not be repositioned by head yaw or turned toward the camera. Today `MountVrGeneralPanel()` parents panels to `vrLeftControllerAnchor` through `FloatNearHand`, but the offset uses head yaw and `FaceCamera` turns them toward the viewer. The HUD and Ready gate come from `Resources/UI/VrStudyHud.prefab` and `VrStudyStartGate.prefab`.

- [ ] Inventory participant VR panels and HUDs across Ready, Study, Recall, and Result, including runtime-created UI and scene-authored templates.
- [ ] Redesign general UI layout, sizing, spacing, and controls for hand-locked use.
- [ ] Lock general UI position and orientation to the hand/controller; replace head-yaw-relative offsets and automatic camera-facing rotation for these panels.
- [ ] Remove conflicting headset parenting and camera-relative pose updates for those panels.
- [ ] Keep the other controller's pointing ray and button interaction usable; check self-intersection, occlusion, and accidental selections.
- [ ] Define behavior when the UI controller is unavailable, tracking is lost, or handedness changes.
- [ ] Verify all relevant stages, including assessment options, replay, capture, Next/Finish, and readiness controls.

Acceptance checks:

- Turning the head while holding the hand still does not move or rotate the general UI; moving or rotating the hand carries the UI with it.
- The world-anchored furniture learning card remains fixed when that controller moves.
- Required controls remain reachable and legible, and tracking recovery produces no duplicate or stranded panels.

## VR-04: Physical room bounds in Self room Builder

**Requirement:** configure the physical room's usable width and length in meters before building; the participant cannot create a Self room wider or longer than that.

Limits today are Inspector fields on the controller (`selfRoomPhysicalLengthMeters`, `selfRoomPhysicalWidthMeters`, `selfRoomVirtualMetersPerPhysicalMeter`), and the Builder already enforces them while building and on **Done**.

- [ ] Provide a PC setup for the researcher to enter usable width and length, rejecting zero, negative, or invalid input (today values are clamped to 0.5–12 m instead).
- [ ] Stop the virtual scale (above 1) from enlarging the allowed room beyond the measured space.
- [ ] Check and record the bounds and room geometry in session export, and validate them again before headset learning.
- [ ] Check Example room fit separately (VR-01); this Self room constraint does not cover a preset room.

Acceptance checks:

- For a configured width W and length L, attempts to build, load, or export a room exceeding either dimension are blocked.
- A room at the representable grid limit fits within W × L; rounding and rotated furniture do not cross the boundary.
- The headset receives the same room dimensions/geometry, and all required learning locations fit the measured area.

## VR-07: Room calibration

**Requested 2026-11-17:** add a "calibrate room" step so the virtual room lines up with the physical study floor (position and heading), not just with where the participant happens to stand.

Today `TryInitializeVrRig()` calls `PlaceVrRigAtEyePose()` to put the participant's current head at the room's spawn point (`vrStudyEntryPosition`) facing `cameraYaw`, so the room is anchored to their pose at that moment. Eye height is calibrated (`vrStudyEntryEyeHeight`, `MaintainVrStudyEyeHeight()`) and tracking-origin jumps are cancelled, but there is no floor-position or heading alignment and no way to redo it. VR-06 keeps an alignment from drifting; this item creates it.

- [ ] Decide the calibration method, for example: stand on a marked spot facing a marked direction and confirm; point the controller at two physical corners; or use the Quest boundary/guardian origin.
- [ ] Add a researcher-run **Calibrate room** action before Study (and before the Self room walk-through if needed) that sets `vrRigRoot` so the room's origin and heading match the physical reference.
- [ ] Keep eye-height calibration separate unless the chosen method also measures the floor.
- [ ] Allow recalibration mid-session (for example after a Quest recenter or tracking loss) without restarting the session or losing progress.
- [ ] Show the physical build-area outline (VR-04 width × length) in the headset during calibration.
- [ ] Record the calibration (method, time, offsets) in the session log/package.
- [ ] Add an offline check that calibration places the room origin and heading at the reference pose regardless of the participant's starting pose.

Acceptance checks:

- After calibration, the virtual build-area corners and walls sit on the taped physical corners/walls within a stated tolerance.
- Calibration gives the same result whichever position and direction the participant starts from.
- Recalibrating mid-session restores alignment without moving furniture relative to the room or resetting progress.
- Alignment holds for the whole session, including when walking through virtual walls.

## Quest acceptance of finished features

These features are finished in source and offline checks ([FINISHED_FEATURES.md](FINISHED_FEATURES.md)) but have not been tested on the headset or study floor.

- [ ] **VR-02 world-anchored learning panel:** open a panel, turn the head, move the controller and take a few steps; it stays at its furniture. From another angle it rotates to face the participant without moving. It is legible, its controls can be selected, and content, narration, route progression and snapshots use the correct word/furniture. Include revisiting furniture and room rebuilds, which have no offline check. Tune panel offset (0.5 m beyond furniture, eye height sampled on opening) and billboard smoothing here.
- [ ] **VR-06 no wall collisions:** in standing mode, walk into and through a virtual wall and back; furniture stays at the same physical floor positions, and calibration and eye height stay correct for the rest of the session. Furniture selection rays are still blocked by walls.
- [ ] **Finished parts of VR-01, VR-03, VR-04:** standing mode (no joystick translation or snap turns), left-controller attachment of general panels, and the Builder outline and Done gate behave the same on Quest.

## Design decisions still open

| Decision | Why it matters |
| --- | --- |
| Measured usable room dimensions, clearance margin, and alignment | Width/length are Builder limits; real meter values and floor alignment (VR-07) still need to be supplied. |
| Study mode for the study | Standing 1:1 walking and seated/controller mode are both selectable; confirm which the study uses and that the room fits. |
| Starting eye height by posture | Seated and standing share one entry eye height; posture-specific calibration is undecided. |
| What the participant sees when their head passes through a wall | Walls no longer block walking (VR-06); a fade or warning, or nothing, is undecided. Today nothing happens. |
| Point-only/dwell versus point-and-trigger selection | Selection currently requires a trigger click. |
| Controller placement and handedness | Wrist/palm tuning, handedness switching, and recovery still need review (VR-03). |
| Which general panels belong on the controller | Confirm the panel inventory, including assessment UI; desktop preparation UI has no controller requirement. |
| Joystick-triggered vignette | It follows joystick translation only; do not apply it to physical walking automatically. |

## Entry points and validation

- [Controller](../Assets/Scripts/Runtime/MemoryPalaceExperimentController.cs): `HandleVrLocomotion`, `ApplyVrPhysicalWalkingGain`, `TryInitializeVrRig`, `PlaceVrRigAtEyePose`, `vrLeftControllerAnchor`, `vrRightControllerAnchor`.
- [Study focus partial](../Assets/Scripts/Runtime/MemoryPalaceExperimentController.VrStudyFocus.cs) and [panel view](../Assets/Scripts/Runtime/VrStudyPanelView.cs); [tracking partial](../Assets/Scripts/Runtime/MemoryPalaceExperimentController.VrTracking.cs) for eye height.
- [Scene VR UI partial](../Assets/Scripts/Runtime/MemoryPalaceExperimentController.SceneVrUi.cs), [comfort partial](../Assets/Scripts/Runtime/MemoryPalaceExperimentController.VrComfort.cs), and [scene UI notes](../Assets/Scenes/EditableSceneUI_README.md).
- [Package contracts](../Assets/Scripts/Data/ExperimentModels.cs) (`VRSessionPackage`), [entry scene](../Assets/Scenes/SampleScene.unity), and [room models](../Assets/Scripts/Data/RoomSpecModels.cs).

After changes, compile in Unity, check the Console, and run **Run Project Checks** and **Validate Editable Scene UI** outside Play Mode. Never invoke `RunBatch` methods in the interactive Editor. Offline checks cannot establish physical reachability, tracking, anchoring, readability, or frame time; test those on Quest, record the build/device/settings in [PROGRESS.md](PROGRESS.md#log), and only then move items to [FINISHED_FEATURES.md](FINISHED_FEATURES.md).
