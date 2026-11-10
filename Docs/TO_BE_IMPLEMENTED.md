# To be implemented

Recorded and clarified: 2026-10-31. Progress reviewed: **2026-11-10**, against the current source and this session's Unity CLI checks. **VR-01 standing study mode, VR-02 panel placement, and VR-03 left-controller attachment are implemented in source; Quest acceptance remains pending. VR-04 strict physical bounds and VR-05 integrated headset delivery remain incomplete.** Source: the researcher's request in this chat, including their adviser's recommendation to replace joystick navigation with physical walking.

This is the persistent backlog for the requested VR interaction changes. The [setup and study guide](Onboarding/README.md) and [architecture walkthrough](Onboarding/ARCHITECTURE.md) describe the current implementation. Update those guides when the changes ship.

## Requested behavior

| ID | Change | Status |
| --- | --- | --- |
| VR-01 | Replace joystick navigation with physically walking around the room. | Standing study mode implemented: 1:1 physical movement, no joystick translation or snap turns. Room fit and Quest verification pending. |
| VR-02 | Keep the method-of-loci learning panel world-anchored at its furniture/locus; allow billboard rotation toward the user without face attachment. | Implemented, including eye-height placement on opening. Offline checks passed; Quest verification pending. |
| VR-03 | Attach general VR UI to a tracked controller. The furniture learning panel follows VR-02. | Left-controller attachment implemented for Ready, study HUD, word-image, and recall/result panels. Offline checks passed; Quest interaction/recovery verification pending. |
| VR-04 | Constrain Self room Builder width and length to the configured physical room dimensions. | Partial foundation: dimension fields and scaled grid limits exist. Strict measured bounds across editing, loading, export, and headset validation remain incomplete. |
| VR-05 | Deliver an installed Quest build; prepare room/story on PC and send the completed session to the headset for physical-walking learning. | Package export/load/fetch and manual USB/HTTP transfer exist. Integrated send/retry/receipt, media validation, stale-session prevention, and verified build delivery remain pending. |

Checked implementation items below describe source behavior and offline coverage, not completed Quest acceptance. Acceptance checks remain pending until tested on the target headset and study floor.

The existing **Self room / Example room × Self story / LLM story** design and eight screened target words remain the study baseline. This request changes locomotion, Builder bounds, UI presentation, and PC-to-headset handoff. Preserve condition values, screening, story content/order, assignments, and scoring. Extend package/configuration data compatibly where the room limits or handoff require it; do not silently rename existing fields or break older packages.

## VR-01: Physical walking

**Requirement:** participants navigate by physically walking around the room instead of using the joystick to translate through it, particularly during method-of-loci learning.

The preparation UI offers seated/controller and standing/physical study modes. During Study, standing mode returns from `HandleVrLocomotion()` before processing either joystick, forces `ActiveVrPhysicalWalkingGain` to 1, and instructs the participant to walk and turn physically. Seated mode retains joystick translation, 30-degree snap turns, and the configured physical walking gain. The joystick-driven vignette is off in standing Study. This mode-specific implementation does not establish room fit or physical reachability.

Both modes still use the same configured `vrStudyEntryEyeHeight` (default 1.60 m) plus `vrViewHeightOffset`; selecting seated mode does not automatically lower the initial viewpoint. Application placement and movement now move the outer Camera GameObject, preserving TrackingSpace as the local headset/controller coordinate frame.

Implementation work:

- [x] Provide a standing physical-walking study mode that disables joystick translation and snap turns and uses 1:1 tracked movement. Seated/controller mode remains selectable; confirm the intended mode before each study.
- [ ] Map the virtual room and all required furniture targets into the available physical walking area. Review Self room Builder bounds and Example room placement together.
- [x] Keep native head/hand tracking active while a learning panel is open; focus does not disable the tracking drivers. Physical tracking and reachability still need Quest verification.
- [ ] Review snap turning, walking gain, recentering, tracking-loss recovery, and the movement vignette under the physical-walking design.
- [x] Display mode-specific participant/Ready instructions: physical walking/turning for standing mode and joystick controls for seated mode.
- [ ] Verify standing-mode joystick blocking, turning, tracking continuity, and instructions on Quest, including before/during/after furniture focus.

Acceptance checks:

- A participant can reach all eight assigned learning locations and finish the route by physically walking, without joystick translation.
- Moving the joystick does not translate the participant in the physical-walking study mode.
- Head rotation, physical translation, and controller tracking remain correct before, during, and after opening a learning panel.
- Boundary fit and reachability are checked on the actual study floor for both room conditions; a virtual Builder boundary alone does not establish physical clearance.

## VR-02: World-anchored method-of-loci learning panel

**Requirement:** when the participant points at/selects furniture during method-of-loci learning, the panel containing the word and story appears at a stable location in the room associated with that furniture. Its position stays anchored as the participant moves their head or walks. The panel may rotate toward the participant like a billboard so it remains readable; it must not be parented to the face or pinned to screen coordinates. Here, billboard following means orientation following, not moving the panel along with the user's head.

The focused learning card uses a world-space Canvas. Its anchor is 0.5 m beyond the participant-facing edge of the furniture bounds at the world-space eye height sampled when the panel opens, and it rotates about the vertical axis toward the participant. A minimum-clearance adjustment keeps the panel plane at least 0.25 m horizontally from the headset when approached; stepping away restores its anchor position.

Implementation work:

- [x] Position the learning card relative to the selected furniture/locus in world space, with a readable offset and size.
- [x] Keep its room position stable after opening; head and controller motion must not drag it around. Allow billboard rotation around that world anchor to face the participant, without camera-relative translation.
- [x] Retain the selected word, meaning, image, story segment, audio controls, and route actions in the prefab view/controller bindings. Actual media playback remains a headset check.
- [x] Retain selection distance, route eligibility, occlusion, narration completion, replay, snapshot handling, and completion requirements, with offline regression coverage. Headset acceptance remains pending.
- [ ] Review the existing overlay-style UI material, physics button hit targets, clipping, and ray selection for a world-space panel.
- [ ] Verify dismissal, revisiting furniture, tracking loss/recovery, room rebuilds, and snapshots that hide learning UI.

Acceptance checks:

- Open a panel, turn the head, move the controller, and take a few physical steps: the panel remains at its furniture/locus.
- Walk to another viewing angle: the panel can rotate to face the participant while its world position stays fixed. Turning the head away does not pull it back into the center of view.
- The panel is legible and its displayed controls can be selected from intended viewing positions.
- Content, narration, route progression, and snapshot requirements still operate on the correct word/furniture assignment.

## VR-03: Controller-attached general UI

**Requirement:** general participant VR UI follows a tracked controller. The word/story panel described in VR-02 remains world-anchored.

The method-of-loci persistent HUD (timer, route/review controls, subtitles, and instructions) and Ready gate instantiate `Resources/UI/VrStudyHud.prefab` and `Resources/UI/VrStudyStartGate.prefab`, using `VrStudyHudView` and `VrStudyStartGateView`. `MountVrGeneralPanel()` attaches Ready, study HUD, word-image, and recall/result panels to `vrLeftControllerAnchor` through `FloatNearHand`; `FaceCamera` handles viewer-facing orientation. The positional offset is expressed using head yaw, so head rotation can change that offset even though the parent is the controller. Fully head-independent placement and handedness behavior still need review. Furniture learning panels remain world-anchored.

Implementation work:

- [ ] Inventory participant VR panels and HUDs across Ready, Study, Recall, and Result, including runtime-created UI and scene-authored templates.
- [x] Attach Ready, study HUD, word-image, and recall/result panels to the left controller, with authored sizes and offsets. Readability and interaction distance remain Quest acceptance checks.
- [ ] Remove conflicting headset parenting and camera-relative pose updates for those panels.
- [ ] Keep the other controller's pointing ray and button interaction usable; check self-intersection, occlusion, and accidental selections.
- [ ] Define behavior when the UI controller is unavailable, tracking is lost, or handedness changes.
- [ ] Verify all relevant stages, including assessment options, replay, capture, Next/Finish, and readiness controls.

Acceptance checks:

- General UI moves with its assigned controller, independently of head rotation.
- The world-anchored furniture learning card remains fixed when that controller moves.
- Required controls remain reachable and legible, and tracking recovery produces no duplicate or stranded panels.

## VR-04: Physical room bounds in Self room Builder

**Requirement:** configure the physical room's usable width and length in meters before building. The participant cannot create a Self room wider or longer than those dimensions.

Current implementation already has `selfRoomPhysicalLengthMeters`, `selfRoomPhysicalWidthMeters`, and `selfRoomVirtualMetersPerPhysicalMeter`. Existing grid limits multiply physical dimensions by a virtual scale, so those fields alone do not prove the requested real-size constraint is enforced. Inspector defaults are not measurements of the study floor.

Implementation work:

- [ ] Provide a clear PC setup for the researcher to enter usable physical width and length, rejecting zero, negative, or invalid input.
- [ ] Enforce virtual room width <= configured physical width and virtual room length <= configured physical length in the physical-walking layout. Grid rounding must round down to fit; a scale multiplier must not enlarge the allowed room beyond the measured space.
- [ ] Apply the same limits to drawing/resizing walls, placement, rotation, loaded layouts, finalization, and session export. Include full furniture footprints, not only their center points, when checking bounds.
- [ ] Show the permitted outline and dimensions in Builder. Reject an oversized edit with an explanation rather than accepting an unusable room.
- [ ] Revalidate existing layouts when limits shrink; keep the source layout available for correction rather than silently clipping/rearranging it.
- [ ] Keep the nine-distinct-furniture requirement and eight learning targets. If they cannot fit, block completion and explain the conflict rather than increasing the room limit.
- [ ] Carry the bounds and room geometry through the PC-to-headset handoff and validate again before headset learning. Confirm the actual usable area/alignment on the headset.
- [ ] Check Example room fit separately under VR-01; this Self room constraint does not establish that a preset room fits.

Acceptance checks:

- For a configured width W and length L, attempts to build, load, or export a room exceeding either dimension are blocked.
- A room at the representable grid limit fits within W × L; rounding and rotated furniture do not cross the boundary.
- Changing limits below an existing layout's size blocks completion until corrected.
- The headset receives the same room dimensions/geometry and all required learning locations fit the measured area.

## VR-05: PC preparation, headset build, and session handoff

**Requirement:** deliver a runnable build installed on the Quest. Room creation and story making stay on the computer. Once preparation is complete, send that prepared session to the headset, where the participant performs physical-walking learning.

Intended flow: **PC: room + screening + story + word/furniture assignment → validate preparation → send session → headset confirms receipt/identity → Ready → physical-walking study and assessment.** A prepared Example room follows the same handoff after its PC preparation steps.

Existing support includes `VRSessionPackage`, `CanBuildVRSessionPackage()`, `TryWriteCurrentVRSessionPackage()`, local package loading, and remote fetching. Manual export plus USB/HTTP transfer is documented in the setup guide. This is a starting point, not evidence that an integrated completion-to-headset send flow or a new build has been delivered.

Implementation work:

- [ ] Build and install the Android/Quest application with the agreed physical-walking, Builder-bound, world-panel, and controller-UI behavior. Record build revision, target headset, and tested settings.
- [ ] Keep PC room/story authoring and existing screening/assignment steps. Completion initiates the session handoff; expose clear transfer progress and success/failure/retry behavior.
- [ ] Include participant/session identity, condition, completed room geometry, physical dimensions, story and original text, ordered target words, and furniture assignments. Audit approved image/audio dependencies: package JSON alone is not a transfer of all media.
- [ ] Choose and implement the PC-to-headset transport (USB/ADB, local-network transfer, or an explicit supported combination). Selecting that transport remains open; the completed session must actually reach the intended headset.
- [ ] Show headset receipt/load confirmation matching the PC session ID/version. Never silently launch the previous participant's cached package when delivery fails or data is incomplete.
- [ ] Validate physical dimensions, content, assignments, media readiness, and package compatibility before allowing Start learning.
- [ ] Preserve completed PC work on disconnect/failure, and allow retry without repeating room/story creation. Define whether a running headset can reload directly or needs a restart.
- [ ] Separate app installation/updates from per-participant content transfer. Install a new APK after code/scene/shader changes; do not require rebuilding the app for every newly authored room/story.

Acceptance checks:

- On the PC, complete a test room/story and all preparation gates; send it to the installed headset build and verify the exact room, story, assignments, IDs, and physical dimensions.
- Repeat with a different session: the headset loads the new content, not a cached prior session, without requiring room/story authoring in VR or a per-session APK rebuild.
- Disconnect during transfer: show failure, retain PC work, prevent starting stale/incomplete study content, and succeed after retry.
- Complete physical-walking learning, world-billboard panel interaction, controller UI, assessment, and result export on the headset. Verify required approved media rather than treating blank/audio fallbacks as formal readiness.

## Details to resolve during implementation

These are open design details, not decisions already made by the researcher:

| Detail | Why it matters |
| --- | --- |
| Measured usable room dimensions, any clearance margin, and initial alignment | Width/length are mandatory Builder limits; actual meter values and study-floor alignment still need to be supplied. |
| Study mode selection and physical-area fit | Standing Study currently uses 1:1 walking with both joystick movement and snap turns disabled. Seated/controller mode remains selectable; confirm the study configuration and measured room fit. |
| Starting eye height by posture | Seated and standing modes share the configured entry eye height; posture-specific calibration or tuning remains to be decided. |
| Point-only/dwell activation versus point-and-trigger selection | The user described pointing at furniture. The current implementation requires a trigger click; this request does not settle changing that trigger. |
| Panel offset, billboard smoothing, dismissal, and number of simultaneous panels | Current placement is 0.5 m beyond furniture, at eye height sampled on opening, with vertical-axis billboard rotation. Tune and verify the interaction on Quest. |
| Headset model/build target, transfer transport, and receipt/reload behavior | Needed to deliver the installed app and reliable completion-to-headset handoff. |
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

Verification recorded on 2026-11-10: Unity compilation and **Run Project Checks** passed through Unity CLI after the Camera-root movement and eye-height panel changes; `git diff --check` passed. The simulated joystick check uses isolated layout names to avoid the OpenXR `DPad` / Input System `Dpad` collision. The additional Camera-root placement fixture was subsequently removed at the user's request; recompilation passed after removal. No new Quest build/install, physical-floor acceptance, live narration/media verification, transfer acceptance, or separate editable-UI validation was established in this session.

Complete focused Quest checks for physical reachability, head/hand tracking, world/controller anchoring, UI selection, readability, snapshots, and frame time. Offline checks cannot establish these outcomes. Record the tested build/device/settings and update this backlog's status only after the behavior is verified.
