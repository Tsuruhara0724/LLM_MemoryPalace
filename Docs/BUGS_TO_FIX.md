# Bugs to fix

## BUG-001: Returning from Researcher settings changes the simple UI and later screens

- **Status:** Open; reported by the researcher, not yet reproduced or diagnosed.
- **Reported:** 2026-11-10.
- **Steps to reproduce:**
  1. Start at the home screen in the simple UI.
  2. Select **Researcher settings**.
  3. Select the option to return to the simple UI.
  4. Inspect the simple UI and continue through the following screens.
- **Observed:** Returning changes the simple UI and subsequent screens unexpectedly. The exact visual or behavioral changes still need to be captured during reproduction.
- **Expected:** Returning restores the same simple UI presentation and navigation flow as before opening Researcher settings. Later screens should behave consistently with that flow.
- **Fix verification:** Compare a fresh simple-UI flow with one that opens Researcher settings and returns; verify the home screen and subsequent screens match when no settings were changed.
- **Note:** a fix exists on branch `jeyshel/legacy-ui-review` (commit `d431c38`), copied here unmerged on 2026-11-19.

## BUG-002: Controller ray starts at the center of the headset view in the method-of-loci phase

- **Status:** Open; reported by the researcher, not reproduced on the headset yet.
- **Reported:** 2026-11-17.
- **Observed:** during the method-of-loci (Study) phase, the pointing ray starts at the center of the VR camera's eyes instead of at the controller.
- **Expected:** the ray starts at the right controller and points where the controller points.
- **Researcher's hypothesis:** the project does not use Meta XR interactions for rays; they are hand-coded.
- **What the code shows (source review):** the hypothesis is correct that the ray is hand-coded. `BuildVrPointerRay()` in `MemoryPalaceExperimentController.cs` builds it itself; Meta's Interaction SDK (`Oculus.Interaction`) is only used for the comfort vignette. The function tries the right controller's pose from Input System actions (`vrRightPointerPositionAction` / `vrRightPointerRotationAction`), then from `XRNode.RightHand`. If neither returns a pose, it falls back to a ray from the camera's position and forward direction, which is exactly the eye-center ray observed. So the likely cause is that the controller pose is not being read during Study (for example, the actions are not bound or active over Air Link/OpenXR, or the device is reported under a different node), not the ray math itself. A second possibility is a mismatch between the tracking space used to transform the controller pose and the Meta camera rig's tracking space.
- **Next steps:** in the headset, log `hasControllerRay` and which branch `BuildVrPointerRay()` takes; check the right-hand position/rotation action bindings and whether `activeControl` is set over Air Link. Decide whether to keep the hand-coded ray (and fix the pose source) or switch to Meta XR's controller ray interactors.
- **Fix verification:** in Study, the ray visibly starts at the right controller and follows it; selecting furniture and learning-panel buttons works, and walls still block the ray.

## BUG-003: Other furniture hides the learning card

- **Status:** Fixed in source 2026-11-22; Quest check pending.
- **Reported:** pilot study notes ("Another Furniture blocked furniture ui").
- **Observed:** the AC was behind a bookshelf. The participant pointed over the shelf at the AC, but the learning card opens at eye height on a level line toward the clicked furniture (`GetVrStudyPanelPosition`), which ran into the bookshelf. The shelf hid the card.
- **Fix:** while a piece of furniture other than the clicked one overlaps the card or sits between the head and it, `VrStudyPanelView.SetDrawOnTop(true)` swaps the card's UI material for one with `unity_GUIZTestMode = Always`. `FindVrPanelButton` then lets its buttons be clicked through that furniture. Walls and the clicked furniture don't count. When nothing blocks it, the card returns to normal depth-tested drawing. Every switch is logged as `vr_study_panel_draw_on_top` / `vr_study_panel_draw_normal` with the blocking anchor ID. The other study cards keep depth testing (`ConfigureStudyUiRenderer`, dropped "Always" in `3195e3e`).
- **If the rays move to Meta XR's interactors:** the click exception in `FindVrPanelButton` goes away with that method; the on-top drawing and detection don't depend on the ray code. Meta's ray cursor may need the same on-top treatment.
- **Fix verification:** in the headset, click an AC behind a bookshelf: the card shows over the shelf and its buttons work. Furniture in the open shows a normally drawn card; walking so other furniture comes between you and the card switches it on top, and a wall still hides it. Check that the on-top card is comfortable to read.
