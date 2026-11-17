# Working on MemoryPalace

## Start here

- Read [Docs/Onboarding/ARCHITECTURE.md](Docs/Onboarding/ARCHITECTURE.md) for the source walkthrough and runtime flow.
- Use the consolidated [setup and study guide](Docs/Onboarding/README.md) for setup limitations, missing helper alternatives, study operations, tuning, and handoff. It replaces the former developer and startup guides.
- Read [Docs/TO_BE_IMPLEMENTED.md](Docs/TO_BE_IMPLEMENTED.md) before changing VR navigation or UI anchoring. It records physical walking, physical Builder bounds, world-anchored billboard learning panels, and controller UI as planned work; documentation alone does not implement them. Finished items move to [Docs/FINISHED_FEATURES.md](Docs/FINISHED_FEATURES.md); record status changes and dated verification in [Docs/PROGRESS.md](Docs/PROGRESS.md).
- Unity version: **6000.3.12f1**, pinned in `ProjectSettings/ProjectVersion.txt`. Entry scene: `Assets/Scenes/SampleScene.unity`.
- The current study is Self room / Example room × Self story / LLM story, with eight screened target words. Preserve this design unless the task changes it explicitly.

## Source map

| Area | Start with |
| --- | --- |
| Startup | `Awake` in `Assets/Scripts/Runtime/MemoryPalaceExperimentController.cs` |
| Stages, room Builder, assignment, study, assessment, exports | `Assets/Scripts/Runtime/MemoryPalaceExperimentController.cs` |
| Desktop UI bindings | Controller's `.SceneUi.cs` partial and `MemoryPalaceSceneUiView.cs` |
| General study HUD/Ready prefabs and scene-authored VR templates | Controller's `.SceneVrUi.cs` partial, `VrStudyHudView.cs`, `VrStudyStartGateView.cs` |
| Click-to-learn and locomotion gating | Controller's `.VrStudyFocus.cs` partial |
| Vignette and blur | Controller's `.VrComfort.cs` partial and `VrPeripheralBlur*.cs` |
| JSON contracts, conditions, rooms | `Assets/Scripts/Data/ExperimentModels.cs`, `RoomSpecModels.cs` |
| Story prompts and generation | `Assets/Scripts/Services/MnemonicStoryPrompts.cs`, `OllamaLlmService.cs` |
| Participant English and annotations | `Assets/Scripts/Services/ParticipantStoryEnglish.cs` |
| Speech and prepared word clips | `Assets/Scripts/Services/ElevenLabsTextToSpeechService.cs` |
| Offline checks and UI baking | `Assets/Editor/` |
| PC services | `Tools/LocalTtsServer/`, `Tools/DelayedTestWeb/` |

Paths in the controller-partial rows are relative to `Assets/Scripts/Runtime/`.

## Editing rules

- Inspect `git status` first and preserve existing user changes. Do not casually regenerate settings or upgrade packages.
- Keep Unity `.meta` files and GUIDs with their assets. Do not edit generated `Library/`, `Temp/`, IDE projects, or package-cache sources.
- The controller is a single partial class with shared private state. Search all its partials and `Assets/Editor/` before renaming or removing a member; checks use reflection.
- Preserve serialized field names and Inspector values. Script defaults do not necessarily match saved scene values.
- UI controls bind by unique GameObject names. Layout edits should preserve those names. Rebaking `EditableSceneUI` replaces manual scene UI edits; use it only for an intentional rebuild.
- Preserve enum numeric values, JSON fields, package-version handling, anchor IDs, `modelKey` resource names, original participant text, and story order when changing data flow.
- Missing pictures and furniture have development fallbacks. Formal Spanish word speech uses prepared `WordAudio` with `localOnly`; absent audio must not silently become online synthesis.
- Keep credentials, participant stories, session packages, results, snapshots, and speech caches out of commits and shared source. Ignored configuration under Resources can still be included in a build.

## Unity CLI

The installed executable is `unity`, not `unity-cli`. Live control requires the project's `com.unity.pipeline` package. Always target this checkout explicitly:

```powershell
unity status --project-path . --json
unity pipeline list --json
unity command --project-path . --detail compact --json
```

Discover command names and parameters from the connected Editor. Prefer live commands for scene, prefab, and asset edits; preserve unsaved work. A sandbox can hide processes or block localhost, so a sandbox-only failure does not prove Unity is closed. `STATUS_PIPELINE_LOAD_PENDING` means Unity has not loaded the bridge yet: let imports finish and focus the Editor. Do not close or restart the user's Editor merely to connect.

## Validation

- Documentation-only changes: check new links, referenced source symbols, and `git diff --check`; no gameplay test is required.
- C# changes: wait for Unity compilation, inspect errors, and run relevant checks from **Tools > Memory Palace** outside Play Mode. Use [the regression guide](Docs/REGRESSION_TESTS.md) for the complete runner, coverage, and manual Quest checklist. **Run Project Checks** includes the original-source regression baseline, existing interaction/UI checks, and comfort-vignette checks; editable-UI validation remains separate.
- Never invoke `RunBatch` methods in the user's interactive Editor: they can call `EditorApplication.Exit`.
- Delayed-test changes: `python -m unittest discover -s Tools/DelayedTestWeb/tests -p "test_*.py"` using a working Python installation.
- Run focused manual checks for changed interactions. Offline checks do not establish Quest tracking, performance, comfort, online generation, or speech correctness. State what was actually verified.
