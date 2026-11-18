# VR collaboration integration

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
