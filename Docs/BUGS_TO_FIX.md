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
- **Note:** diagnosed and fixed on branch `jeyshel/legacy-ui-review` (not merged); see UI-01 in the backlog on that branch.

## BUG-002: Controller ray starts at the center of the headset view in the method-of-loci phase

- **Status:** Open; reported by the researcher, not reproduced on the headset yet.
- **Reported:** 2026-11-17.
- **Observed:** during the method-of-loci (Study) phase, the pointing ray starts at the center of the VR camera's eyes instead of at the controller.
- **Expected:** the ray starts at the right controller and points where the controller points.
- **Researcher's hypothesis:** the project does not use Meta XR interactions for rays; they are hand-coded.
- **What the code shows (source review):** the hypothesis is correct that the ray is hand-coded. `BuildVrPointerRay()` in `MemoryPalaceExperimentController.cs` builds it itself; Meta's Interaction SDK (`Oculus.Interaction`) is only used for the comfort vignette. The function tries the right controller's pose from Input System actions (`vrRightPointerPositionAction` / `vrRightPointerRotationAction`), then from `XRNode.RightHand`. If neither returns a pose, it falls back to a ray from the camera's position and forward direction, which is exactly the eye-center ray observed. So the likely cause is that the controller pose is not being read during Study (for example, the actions are not bound or active over Air Link/OpenXR, or the device is reported under a different node), not the ray math itself. A second possibility is a mismatch between the tracking space used to transform the controller pose and the Meta camera rig's tracking space.
- **Next steps:** in the headset, log `hasControllerRay` and which branch `BuildVrPointerRay()` takes; check the right-hand position/rotation action bindings and whether `activeControl` is set over Air Link. Decide whether to keep the hand-coded ray (and fix the pose source) or switch to Meta XR's controller ray interactors.
- **Fix verification:** in Study, the ray visibly starts at the right controller and follows it; selecting furniture and learning-panel buttons works, and walls still block the ray.

## BUG-003: "Assignment saved" and "Click another…" text overlap on the assignment screen

- **Status:** Open; reported by the researcher, not yet reproduced or diagnosed.
- **Reported:** 2026-11-17.
- **Steps to reproduce:**
  1. In the furniture-assignment step (PC), click a furniture model and assign a word to it.
  2. Look at the instruction overlay that appears.
- **Observed:** the overlay's title "Assignment saved" and its body text "Click another unassigned furniture model (n/8 assigned)." overlap each other.
- **Expected:** the title and body are laid out one under the other and both are readable.
- **Where it comes from (source review):** the text is set in `TryGetDesiredContextInstruction()` in `MemoryPalaceExperimentController.cs` (title "Assignment saved", body "Click another unassigned furniture model…"). In the modern UI it is shown by the scene overlay `Overlay_Context`, with the texts in `Overlay_ContextTitle` and `Overlay_ContextBody` (set in `MemoryPalaceExperimentController.SceneUi.cs`). Likely a layout problem in those two text boxes (fixed positions or sizes that don't allow for the body wrapping), not a logic problem. Not yet confirmed.
- **Fix verification:** assign several words in a row; every overlay message (including "Choose a word" and "Assignment saved") is readable with no overlap, at the usual desktop window sizes.
