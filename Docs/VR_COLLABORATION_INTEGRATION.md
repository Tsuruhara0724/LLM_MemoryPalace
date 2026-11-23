# VR collaboration integration

## 2026-11-18: merge collaboration main through PR #7

- Local pre-update checkpoint: `595ba86`. Upstream: `JeanLucGaffud/MemoryPalace` main at `8db44ec`.
- Used the shared pilot-source snapshot `bdac96f` to reconcile the separately maintained research and collaboration histories. The resulting merge retains both parent histories for later updates.
- Integrated two-point right-controller floor capture, optional C verification, session-long calibration, interruption pausing, recenter invalidation and tracking-origin handling, including the prerequisite calibration changes.
- Preserved the local default room and its GUID, furniture, saved scene settings, 10.5 x 5 m usable area, zero marker inset, saved-profile zero-inset compatibility and BirdView round comparison. A=(0,0), B=(10.5,0), C=(0,5); the upstream 0.5 m marker inset does not replace these local measurements.
- Unity compilation succeeded. Outside Play Mode, 15 offline check groups passed, including physical-room and saved-profile checks. The pre-existing preparation exposure assertion still fails with `SkipExposureForTesting` enabled. No headset/controller capture, Air Link recovery or native recenter event was verified on hardware.

## 2026-11-18: JL PR #5

- Personal-repository checkpoint before integration: `bec42af` on `chen/backup-20261118`.
- Source: [JeanLucGaffud/MemoryPalace PR #5](https://github.com/JeanLucGaffud/MemoryPalace/pull/5), head `30b015477fee22d963234917239bb18d88ebb9e5`. It was already merged upstream on 2026-11-17.
- Integrated the physical-walking collision fix, optional joystick wall collision, compact hand HUD, connected Room Builder prefab, Meta setup settings, and pipeline 1.0.0 update.
- Scene conflicts were limited to layout rounding, adjacent controller settings, and the Builder prefab extraction. Retained the local vignette-test fields together with the new HUD/collision fields.
- The local default room, furniture prefabs, physical-room calibration/persistence, controller mapping, research logic, and saved eye height remain on the personal-project version.
- The imported backlog/progress documents describe the collaboration snapshot. Additional local work is documented in `PHYSICAL_ROOM_CALIBRATION.md`, `ISOLATED_MNEMONICS.md`, `BIRDVIEW_RECORDING.md`, and `FURNITURE_GAZE_RECORDING.md`.
- Later changes on upstream `main`, including the lighting and Builder-hint fixes, are outside PR #5 and were not included in this integration.
- Verification: Unity 6000.3.12f1 compiled with pipeline 1.0.0. Fifteen offline check groups passed, including furniture metric sizes, click-to-learn/through-wall movement, general VR UI, physical-room calibration and saved-room persistence. Editable Scene UI validation passed separately.
- Asset smoke check passed: the scene uses the connected 109-object Builder prefab; the HUD canvas is 600 x 348 with 0.26 m world width and retains left-hand attachment. Default-room, furniture and calibration source files match checkpoint `bec42af`; all 35 previously saved controller fields retain their values.
- Delayed-test Python checks: 25 passed. Local TTS checks: 2 passed using the installed Python environment that provides FastAPI.
- `git diff --check` passed after removing trailing spaces from imported added lines; serialized values were unchanged.
- The full project runner still fails `PreparationExposureChecks` because the pre-existing local `SkipExposureForTesting = true` intentionally bypasses waiting. The same assertion failed before integration; that switch and the timing checks were not changed. No Quest/Air Link hardware or live speech test was performed.

## 2026-11-10 to 2026-11-11

- Local integration date: 2026-11-10.
- Pre-integration checkpoint in the original repository: `92b23f1`, tag `checkpoint/20261110-before-jeanluc-vr-integration`.
- Unity/VR source: Jean Luc's `World-Anchored-FurnitureUI/GeneralUI` branch at `022505e4f1ee516cd39c928be8ba47e4f1944329`.
- Follow-up imported on 2026-11-11: Jean Luc's `main` at `d109b8ff9aed8d4c8557918accc1e9ca008e825a`, applying only the functional changes after the integration submitted in PR #1.

## Current Unity behavior

The scene, study UI layout, desktop/XR camera setup, vignette, snapshot feedback, XR settings and dependencies follow the collaborator's version. The learning panel is anchored to the furniture, faces the viewer, and remains available while moving. The earlier screen-centered card is not layered on top. The saved scene's physical walking gain is 1×.

The follow-up moves the outer Meta Camera rig for placement and locomotion while leaving its TrackingSpace transform intact. Seated and standing study retain the shared 1.60 m entry eye height and stable-tracking calibration. Each furniture card now samples world-space eye height when opened and stays at that height until closed; this supersedes the earlier air-conditioner-only lift.

The approved local controller mapping is applied on top of that UI. Right **A** selects the pointed furniture, Start, buttons, progress bar or recall answers. Either main trigger advances **Next** only when narration is ready; either side **Grip** captures the selected furniture view only. X is unbound for these actions. The old capture slots are disabled Grip hints; clean capture and hand-mounted feedback are unchanged. The one-second Start dwell fallback remains available. Held presses do not repeat; simultaneous presses resolve to Grip, then Next, then selection.

The collaborator's scene owns startup; the earlier runtime bootstrap was removed. The local session-package BOM patch and its dedicated editor check are not applied to this Unity version. A legacy package with a BOM may again fail over HTTP. The previous implementation remains recoverable from the checkpoint.

## Preserved locally

The delayed vocabulary protocol, participant exports, and research assets are unchanged. The delayed-test launcher now opens the local page in the default browser; direct invocation of the Python server still requires `--open-browser` to do so. SDK/TMP examples and the collaborator checkout's generated telemetry IDs were not imported. The runtime TMP resources and XR packages referenced by the scene were included in the original integration. The follow-up was applied locally only.

## Validation

The imported scene, VR/controller source and prefab files were checked against the collaborator snapshot. Unity 6000.3.12f1 resolved the XR dependencies, compiled, and passed `ProjectQualityChecks.RunBatch` in an isolated copy. No Quest or Play Mode test was performed. The unchanged online delayed web path passed 21 backend tests and both frontend runs (local and invitation). Three existing offline ZIP tests still fail because their exporter expects an older web template; no delayed-test code was changed during this integration.

After the approved controller remap, the isolated Unity project suite passed again, including 83 click-to-learn checks and 28 general VR UI checks. The virtual controller tests cover right A, ignored X, both triggers and Grips, narration gating, held presses, and non-interactive capture hints. The world-space panel and movement regressions remain in the suite. No Quest hardware test was performed.
