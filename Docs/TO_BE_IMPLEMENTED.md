# To be implemented

> 2026-11-18 pilot update: manual room calibration (now two points with the right controller, kept for the whole app session), Ghost entry and fixed 1:1 standing movement are implemented; see physical room calibration (`PHYSICAL_ROOM_CALIBRATION.md`; omitted from this snapshot). Saved Meta anchors are implemented but disabled pending Link hardware acceptance. The Stage-boundary approach below remains an alternative proposal. Researcher size-entry UI and hardware acceptance remain open.

Open VR work only. Finished items are in [FINISHED_FEATURES.md](FINISHED_FEATURES.md); status and dated history are in [PROGRESS.md](PROGRESS.md). Consolidated **2026-11-17**. Source: the researcher's requests, including their adviser's recommendation to replace joystick navigation with physical walking.

The **Self room / Example room × Self story / LLM story** design and eight screened target words remain the study baseline. Preserve condition values, screening, story content/order, assignments, and scoring. Extend package/configuration data compatibly; do not rename existing fields or break older packages.

**Runtime:** the study runs from the PC and is streamed to the Quest over **Meta Horizon Air Link**, using Meta's PC OpenXR runtime. There is no standalone Quest build, so the room limits, the participant's room and the alignment all live in one PC process; nothing is handed off to the headset. Any Meta API used here (boundary, Stage space, scene data) must be confirmed to work over Link.

## Open items

| ID | Feature | What is left |
| --- | --- | --- |
| VR-01 | Physical walking | Fit the room into the measured walking area; Quest review of turning, recentering and tracking recovery |
| VR-03 | Controller-attached general UI | Panels are hand-locked in source (2026-11-22); layout redesign, offset/tilt tuning and Quest checks remain |
| VR-04 | Physical room bounds in Self room Builder | PC setup for dimensions (or read from the play area), scale limit, recheck at Study start |
| VR-07 | Room alignment (calibration) | Not started; planned approach is Stage tracking on the Quest boundary, with a manual fallback |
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

**Redesign requested 2026-11-10:** lay out general UI for use while locked to the hand/controller. Its position and orientation should stay relative to that hand, not be repositioned by head yaw or turned toward the camera. Since 2026-11-22, `MountVrGeneralPanel()` parents panels to `vrLeftControllerAnchor` through `AnchorAtHand`, at `vrGeneralUiHandOffset` and `vrGeneralUiHandRotation` in the controller's space. The old `FloatNearHand` (head-yaw offset) and `FaceCamera` (turn toward the viewer) were removed. The HUD and Ready gate come from `Resources/UI/VrStudyHud.prefab` and `VrStudyStartGate.prefab`.

- [ ] Inventory participant VR panels and HUDs across Ready, Study, Recall, and Result, including runtime-created UI and scene-authored templates.
- [ ] Redesign general UI layout, sizing, spacing, and controls for hand-locked use.
- [x] Lock general UI position and orientation to the hand/controller; replace head-yaw-relative offsets and automatic camera-facing rotation for these panels (`AnchorAtHand`, 2026-11-22).
- [x] Remove conflicting headset parenting and camera-relative pose updates for those panels.
- [x] Tune the hand offset and tilt on the Quest: `vrGeneralUiHandOffset` (0, -0.06, 0.25) and `vrGeneralUiHandRotation` (70, 0, 0), in the controller's space, chosen by the researcher on 2026-11-23 and saved as script defaults and in `SampleScene`. Each `AnchorAtHand` shows and applies its own values live in Play Mode for further tuning.
- [ ] Keep the other controller's pointing ray and button interaction usable; check self-intersection, occlusion, and accidental selections.
- [ ] Define behavior when the UI controller is unavailable, tracking is lost, or handedness changes.
- [ ] Verify all relevant stages, including assessment options, replay, capture, Next/Finish, and readiness controls.

Acceptance checks:

- Turning the head while holding the hand still does not move or rotate the general UI; moving or rotating the hand carries the UI with it.
- The world-anchored furniture learning card remains fixed when that controller moves.
- Required controls remain reachable and legible, and tracking recovery produces no duplicate or stranded panels.

## VR-04: Physical room bounds in Self room Builder

**Requirement:** configure the physical room's usable width and length in meters before building; the participant cannot create a Self room wider or longer than that.

Limits today are Inspector fields on the controller (`selfRoomPhysicalLengthMeters`, `selfRoomPhysicalWidthMeters`, `selfRoomVirtualMetersPerPhysicalMeter`), and the Builder already enforces them while building and on **Done**. Because building and the headset session run in the same PC process over Air Link, the limits do not need to be exported to or revalidated on a separate headset build.

- [ ] Provide a PC setup for the researcher to enter usable width and length, rejecting zero, negative, or invalid input (today values are clamped to 0.5–12 m instead). If VR-07 can read the play-area size over Link, offer it as the default or as a check against the typed values.
- [ ] Stop the virtual scale (above 1) from enlarging the allowed room beyond the measured space.
- [ ] Recheck the room against the limits when Study starts (for example after loading a saved room), and record the limits in the session log/export for analysis.
- [ ] Check Example room fit separately (VR-01); this Self room constraint does not cover a preset room.

Acceptance checks:

- For a configured width W and length L, attempts to build or load a room exceeding either dimension are blocked, and Study cannot start with one.
- A room at the representable grid limit fits within W × L; rounding and rotated furniture do not cross the boundary.
- All required learning locations fit the measured area (the taped area and the Quest play area).

## VR-07: Room alignment (calibration)

**Requested 2026-11-17:** line the virtual room up with the physical study floor (position and heading), not just with where the participant happens to stand, preferably without a calibration step for each participant.

**Study flow:** the researcher sets up the space once (taped area, Quest boundary, room limits) → the participant builds the room on the PC → the participant puts on the headset → the room appears aligned → the researcher confirms with an outline check.

Today the camera rig's tracking origin is **Eye Level** (`OVRManager` `_trackingOriginType: 0` in `SampleScene`). When Study starts, `TryInitializeVrRig()` calls `PlaceVrRigAtEyePose()` to put the participant's current head at the room's spawn point (`vrStudyEntryPosition`) facing `cameraYaw`, so the room is anchored to their pose at that moment. Eye height is calibrated (`vrStudyEntryEyeHeight`, `MaintainVrStudyEyeHeight()`) and tracking-origin jumps are cancelled, but nothing ties the room to the physical floor. VR-06 keeps an alignment from drifting; this item creates it.

**Planned approach: Stage tracking on the Quest boundary.** In Stage mode the tracking origin is the center of the boundary play area with a fixed heading; recentering does not move it, and it stays the same across sessions while the boundary is unchanged. Placing the room relative to that origin removes the per-participant calibration. The boundary is drawn and stored on the headset, so this should also work over Air Link, but that has not been tested. **Manual calibration** (stand on a marked spot facing a marked direction and confirm) is the fallback. Meta's Space Setup room scan (MR Utility Kit) can align to real walls but needs extra setup to reach the PC over Link; treat it as a stretch option only.

- [ ] **Spike over Air Link first:** switch `OVRManager` to Stage tracking and confirm the origin and heading stay put across headset sleep, recentering, Link reconnects, and app restarts. Check whether the play-area size and corners can be read through this project's OpenXR setup (`OVRBoundary` or the OpenXR stage bounds).
- [ ] Place the virtual room relative to the Stage origin instead of the participant's head at Study entry (`TryInitializeVrRig()` / `PlaceVrRigAtEyePose()`). Decide which virtual axis maps to which physical wall, and center the build area on the play area.
- [ ] Review eye height under Stage tracking, which is floor-based: keep or simplify `vrStudyEntryEyeHeight` and `MaintainVrStudyEyeHeight()` so the participant's real height is used.
- [ ] Add a researcher **check alignment** view before Study: the build-area outline (VR-04) and the play-area outline shown in the headset, to compare with the tape.
- [ ] Add the manual fallback calibration for when the boundary or Stage space is unavailable, with a way to redo it mid-session without losing progress.
- [ ] Record the tracking origin mode, play-area size, and any manual calibration in the session log.
- [ ] Write the researcher setup procedure in the onboarding guide: draw the boundary on the headset to match the tape before connecting Air Link, and do not redraw it between participants (that moves the origin).
- [ ] Add an offline check that room placement does not depend on the participant's starting position or heading.

Acceptance checks:

- The virtual build-area corners and walls sit on the taped physical corners/walls within a stated tolerance, for every participant, without a per-participant calibration step.
- Placement is the same whichever position and direction the participant starts from, and survives recentering and an Air Link reconnect.
- If the manual fallback is used, recalibrating mid-session restores alignment without moving furniture relative to the room or resetting progress.
- Alignment holds for the whole session, including when walking through virtual walls.

## Quest acceptance of finished features

These features are finished in source and offline checks ([FINISHED_FEATURES.md](FINISHED_FEATURES.md)) but have not been tested on the headset or study floor.

- [ ] **VR-02 world-anchored learning panel:** open a panel, turn the head, move the controller and take a few steps; it stays at its furniture. From another angle it rotates to face the participant without moving. It is legible, its controls can be selected, and content, narration, route progression and snapshots use the correct word/furniture. Include revisiting furniture and room rebuilds, which have no offline check. Tune panel offset (0.5 m beyond furniture, eye height sampled on opening) and billboard smoothing here.
- [ ] **VR-06 no wall collisions:** in standing mode, walk into and through a virtual wall and back; furniture stays at the same physical floor positions, and calibration and eye height stay correct for the rest of the session. Furniture selection rays are still blocked by walls.
- [ ] **Finished parts of VR-01, VR-03, VR-04:** standing mode (no joystick translation or snap turns), left-controller attachment of general panels, and the Builder outline and Done gate behave the same on Quest.

## Design decisions still open

| Decision | Why it matters |
| --- | --- |
| Measured usable room dimensions and clearance margin | Width/length are Builder limits; real meter values still need to be supplied. VR-07 may read them from the Quest play area instead. |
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
