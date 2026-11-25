# Finished features

2026-11-24 standing locomotion: controller/microgesture interactor processing and event forwarding remain disabled even if Meta's ScrollLocomotionGate reactivates their GameObjects. Original states are restored for seated mode, controller teardown and rig replacement; ray/button input and native tracking are left enabled. Eight focused offline check groups passed; Air Link headset acceptance remains pending. See [verification details](PROGRESS.md).

2026-11-19 height-only fix: keep calibrated tracking-space floor Y when Meta capsule synchronization changes the rig height. Native crouching and tracking-origin loss detection remain; artificial-turn behavior is unchanged. Five focused offline check groups and 31 synthetic Play Mode assertions passed; headset confirmation pending.

2026-11-18 Ghost behavior update: virtual furniture, walls and floor coverage gate entry/recovery; they do not interrupt active physical learning or recall. Real-boundary and tracking/reference-loss interruptions remain. See [operating and acceptance steps](PHYSICAL_ROOM_CALIBRATION.md).

2026-11-18 measured-area update: the Controller defaults and `SampleScene` now use a 10.5 × 5 m usable area, unit build scale, and zero marker inset (A/B/C at three usable-area corners). Calibration accepts zero inset without fitting scale; saved profiles reject different dimensions/insets. The Builder outline/export retain the exact dimensions while the existing 1 m grid admits 10 × 5 whole tiles. Oversized existing layouts are rejected rather than resized. Dedicated room checks: 77 assertions passed in Unity; headset acceptance remains pending. See [calibration operations](PHYSICAL_ROOM_CALIBRATION.md).

Items moved here from the [backlog](TO_BE_IMPLEMENTED.md) once they are implemented in source and covered by offline checks. Open work stays in the backlog, and [PROGRESS.md](PROGRESS.md) tracks status and history.

**Finished does not mean accepted on the headset.** Unless an entry says otherwise, nothing here has been verified on the Quest or the study floor. The Quest acceptance checks for each feature stay in the backlog until they pass.

| ID | Finished here | Quest acceptance |
| --- | --- | --- |
| VR-01 | Standing physical-walking mode, tracking kept during focus, mode-specific instructions | Pending |
| VR-02 | Whole feature | Pending |
| VR-03 | Left-controller attachment of general panels | Pending |
| VR-04 | Builder outline, revalidation on shrink, nine-furniture gate | Pending |
| VR-06 | Tracked movement and walking gain ignore walls; joystick wall collision optional | Pending |
| VR-08 | Standing movement is the default on the assignment screen | Pending |
| UI-AUDIT-2026-11-19 | Eight desktop UI layout bugs fixed; stages and overlays are prefabs | Not applicable (desktop UI) |

## VR-01: Physical walking

Moved 2026-11-17. Open work: [backlog VR-01](TO_BE_IMPLEMENTED.md#vr-01-physical-walking).

The preparation UI offers seated/controller and standing/physical study modes. During Study, standing mode returns from `HandleVrLocomotion()` before processing either joystick, forces `ActiveVrPhysicalWalkingGain` to 1, and instructs the participant to walk and turn physically. Seated mode retains joystick translation, 30-degree snap turns, and the configured physical walking gain. The joystick-driven vignette is off in standing Study. Both modes use the same `vrStudyEntryEyeHeight` (default 1.60 m) plus `vrViewHeightOffset`. Application placement and movement move the outer Camera GameObject, preserving TrackingSpace as the local headset/controller coordinate frame.

- [x] Provide a standing physical-walking study mode that disables joystick translation and snap turns and uses 1:1 tracked movement. Seated/controller mode remains selectable; confirm the intended mode before each study.
- [x] Keep native head/hand tracking active while a learning panel is open; focus does not disable the tracking drivers. Physical tracking and reachability still need Quest verification.
- [x] Display mode-specific participant/Ready instructions: physical walking/turning for standing mode and joystick controls for seated mode.

## VR-02: World-anchored method-of-loci learning panel

Moved 2026-11-17: the whole feature is finished in source. Quest acceptance: [backlog VR-02](TO_BE_IMPLEMENTED.md#vr-02-world-anchored-method-of-loci-learning-panel).

**Requirement:** when the participant points at/selects furniture during method-of-loci learning, the panel containing the word and story appears at a stable location in the room associated with that furniture. Its position stays anchored as the participant moves their head or walks. The panel may rotate toward the participant like a billboard so it remains readable; it must not be parented to the face or pinned to screen coordinates.

The focused learning card uses a world-space Canvas. Its anchor is 0.5 m beyond the participant-facing edge of the furniture bounds at the world-space eye height sampled when the panel opens, and it rotates about the vertical axis toward the participant. A minimum-clearance adjustment (`VrStudyPanelView.PlaceAt`) keeps the panel plane at least 0.25 m horizontally from the headset when approached; stepping away restores its anchor position. Offline coverage is in **Tools > Memory Palace** via `Assets/Editor/VrStudyFocusChecks.cs`.

- [x] Position the learning card relative to the selected furniture/locus in world space, with a readable offset and size.
- [x] Keep its room position stable after opening; head and controller motion must not drag it around. Allow billboard rotation around that world anchor to face the participant, without camera-relative translation.
- [x] Retain the selected word, meaning, image, story segment, audio controls, and route actions in the prefab view/controller bindings. Actual media playback remains a headset check.
- [x] Retain selection distance, route eligibility, occlusion, narration completion, replay, snapshot handling, and completion requirements, with offline regression coverage.
- [x] Review the world-space panel's rendering, physics button hit targets, clipping, and ray selection. Offline checks render the card in front of geometry behind it, select its Next button by ray, block the ray through opaque room geometry, and keep the panel at least 0.25 m from the headset.
- [x] Cover dismissal, tracking loss/recovery, and snapshots that hide learning UI with offline checks: Next releases the card, tracking loss hides and restores the same card, and clean snapshots omit and then restore it. Revisiting furniture and room rebuilds have no dedicated offline check and are part of Quest acceptance.

## VR-03: Controller-attached general UI

Moved 2026-11-17. Open work, including the hand-locked redesign: [backlog VR-03](TO_BE_IMPLEMENTED.md#vr-03-controller-attached-general-ui).

- [x] Attach Ready, study HUD, word-image, and recall/result panels to the left controller, with authored sizes and offsets. `MountVrGeneralPanel()` parents them to `vrLeftControllerAnchor` through `FloatNearHand`, and `FaceCamera` turns them toward the viewer. Readability and interaction distance remain Quest acceptance checks.

## VR-04: Physical room bounds in Self room Builder

Moved 2026-11-17. Open work: [backlog VR-04](TO_BE_IMPLEMENTED.md#vr-04-physical-room-bounds-in-self-room-builder).

The Builder reads `selfRoomPhysicalLengthMeters` and `selfRoomPhysicalWidthMeters` from the controller Inspector. `GetSelfRoomBuildAreaCellCounts()` rounds down to whole cells. `PaintGridFloorCell()` and the furniture/wall-item preview reject cells outside the area, using rotated footprints. `TryValidateSelfRoomBuildArea()` blocks **Done** with an explanation, is re-run when the Inspector values change, and applies to loaded layouts, which are re-centered but not clipped.

- [x] Show the permitted outline and dimensions in Builder. Reject an oversized edit with an explanation rather than accepting an unusable room.
- [x] Revalidate existing layouts when limits shrink; keep the source layout available for correction rather than silently clipping/rearranging it.
- [x] Keep the nine-distinct-furniture requirement and eight learning targets. If they cannot fit, block completion and explain the conflict rather than increasing the room limit. **Done** requires both the build area and nine furniture types; the message names whichever fails, not a fit conflict between them.

## VR-06: No wall collisions for the participant

Moved 2026-11-17. Open work: [backlog VR-06](TO_BE_IMPLEMENTED.md#vr-06-no-wall-collisions-for-the-participant).

`ApplyVrPhysicalWalkingGain()` now adds the extra gain displacement to `vrRigRoot` directly and no longer calls `ResolveVrHeadMovement()`, so neither the room-footprint clamp nor wall colliders can push the rig in response to tracked head movement, in standing (1:1) or seated (gain) mode. Joystick translation in `MoveVrRigWithCollision()` collides only when the new Inspector toggle **VR Joystick Wall Collision** (`vrJoystickWallCollision`, under **VR Physical Walking**) is on; it is off by default, so the joystick also passes through walls. `ResolveVrHeadMovement()`, `TryFindVrBlockingHit()` and `ClampVrHeadToRoomFootprint()` remain for that toggle. Room colliders are unchanged, so controller rays are still blocked by walls.

- [x] Stop wall colliders and the room-footprint clamp from moving `vrRigRoot` in response to tracked (physical) head movement.
- [x] Decide joystick and gain behavior: walking gain above 1 never collides; joystick collision is the off-by-default `vrJoystickWallCollision` toggle. Standing mode is unaffected by the toggle.
- [x] Keep wall colliders that other systems need: no colliders were removed; the existing "A solid wall blocks selection through it" check still passes.
- [x] Offline check in `VrStudyFocusChecks.CheckStandingWalkIgnoresWalls()`: in standing and seated mode, tracked movement through a wall while outside the room footprint leaves `vrRigRoot` unchanged. The former code moved the head 17.4 m back at that position.

## VR-08: Standing movement as the default

Moved 2026-11-19 (commit `b4fb19a`). Requested by the researcher on 2026-11-19.

The VR movement choice on the furniture-assignment screen now starts on **Physical Walking (Standing)** instead of **Controller Movement (Seated)**: `vrStudyMovement` in `MemoryPalaceExperimentController.cs` defaults to `VrStudyMovement.PhysicalStanding`. The researcher can still switch to seated with the `Assignment_StudyMovement` button. Enum values (`ControllerSeated = 1`, `PhysicalStanding = 2`) and the session-package field are unchanged. The vignette test still forces seated mode and restores the previous choice.

- [x] Change the starting value to standing.
- [x] Offline checks that cover seated movement (Study focus, General VR study UI, BirdView) set seated explicitly.
- [ ] Not verified: clicking through the assignment screen in Play Mode, and Quest acceptance.

## UI-AUDIT-2026-11-19: Desktop scene UI layout bugs

Moved 2026-11-19 from [BUGS_TO_FIX.md](BUGS_TO_FIX.md).

- **Status:** Fixed on branch `jeyshel/ui-bugs-and-prefabs` (commit `c50e510`); offline and desktop Play Mode checks only.
- **How they were found:** a layout check run in the Editor over all 11 `Stage_*` stages and 5 `Overlay_*` overlays (text taller than its box, scroll content barely taller than its panel, overlapping text), then Play Mode screenshots of each stage with runtime text, in a 1280×720 Game view.

| Screen | Bug | Fix in `SampleScene` |
| --- | --- | --- |
| Explore the example room | Scrollbar only revealed the **Finish** button; title cut to "Explore the example" (JL repo BUG-004) | Text rows size to their text; `Familiarization_Panel` height fits its content (230 → 261 px) |
| Study (desktop) | Title cut to "VR Memory Palace"; left panel scrolled because of fixed empty text boxes | Text rows in `Study_LeftPanel_Content` size to their text |
| Furniture assignment | Left panel scrolled; movement and Finish buttons pushed below the fold | Text rows in `Assignment_LeftPanel_Content` size to their text |
| Context overlay ("Assignment saved", "Choose furniture") | Title and body overlapped (JL repo BUG-003): the two rects had swapped offsets | `Overlay_ContextTitle` is a 26 px band at the top, `Overlay_ContextBody` below it |
| Word-image overlay | Label box was 432 px tall inside a 380 px panel | `Overlay_WordImageLabel` is a 52 px band at the top |
| Header stage badge | Long stage names ("Final test A - Spatial anchor", "Write per-word stories") wrapped to two lines | `Common_StageBadge` is 380 px wide (was 226) |
| Questionnaire | Slider handles were twice the slider height; row labels floated mid-row | Handles fit the slider (16 px wide); `*_Header` grids aligned left |
| Setup | Page scrolled 93 px to show the bottom of the Room card | Title, intro and card text size to their text; card rows fit their tallest card |

- **Not changed:** long pages (generation, story writing, recall, questionnaire, results) still scroll because their content is genuinely long. The Builder (`Stage_RoomBuilder`) had no findings.
- **Not verified:** the Recall typed-answer state, assignment/study screens with a furniture item selected (word image and snapshot sizes), and any window size other than 1280×720. Those need a real session with data.
- **Rebake warning:** `MemoryPalaceSceneUiBuilder` still holds the old sizes. **Bake Legacy UI Into SampleScene** would bring these bugs back and replace the prefab instances.
