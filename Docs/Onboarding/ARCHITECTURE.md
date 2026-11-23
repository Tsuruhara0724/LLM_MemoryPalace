> Historical development notes. For this filtered public snapshot, start with the [portfolio setup guide](../Portfolio/SETUP.md); some materials and references below are intentionally omitted.

# MemoryPalace architecture and source walkthrough

This guide describes the source in this checkout, inspected on 2026-10-30. Operational guidance is consolidated in the [setup and study guide](README.md). The [to-be-implemented backlog](../TO_BE_IMPLEMENTED.md) records planned physical walking, physical Builder bounds, world-anchored billboard learning cards, controller UI, and headset build/session handoff; this walkthrough describes the current implementation.

## 1. What the application does

MemoryPalace is a Unity desktop/Quest application for Spanish vocabulary-learning research. A participant builds or explores a room, screens vocabulary, writes or selects a story, assigns eight words to furniture, studies in VR, and completes an immediate assessment. Unity exports the session; a separate Python website supports delayed testing.

The four `ExperimentCondition` values in [ExperimentModels.cs](../../Assets/Scripts/Data/ExperimentModels.cs) encode two independent choices:

| Enum value | Room | Story |
| --- | --- | --- |
| `SelfRoomSelfStory = 0` | Participant builds | Participant writes |
| `SelfRoomLlmStory = 1` | Participant builds | LLM generates |
| `DefaultRoomSelfStory = 2` | Prepared example | Participant writes |
| `DefaultRoomLlmStory = 3` | Prepared example | LLM generates |

These values are serialized into session data. Treat their numbers as part of the data contract.

## 2. Overall structure

The runtime uses namespace `MemPalaceLLM`. Most orchestration lives in one large `MonoBehaviour`, `MemoryPalaceExperimentController`. Its partial files organize some concerns but share the same instance and private fields. There is no separate scene or controller for each experiment stage.

```mermaid
flowchart TD
    Scene[SampleScene] --> Controller[MemoryPalaceExperimentController]
    View[MemoryPalaceSceneUiView + Canvas] <--> Controller
    Controller <--> Models[ExperimentModels + RoomSpecCatalog]
    Controller --> LLM[OllamaLlmService + MnemonicStoryPrompts]
    Controller --> English[ParticipantStoryEnglish]
    Controller --> Media[WordImageCatalog + furniture + speech adapter]
    Resources[Assets/Resources] --> Models
    Resources --> Media
    Media --> Proxy[Python speech proxy / Azure]
    Controller --> Package[VRSessionPackage JSON]
    Package --> Quest[Same runtime on Quest]
    Controller --> Exports[ExperimentSessionExport JSON + CSV]
    Quest --> Exports
    Exports --> Web[Python delayed-test website]
```

The service classes are called directly by the controller. Network operations use Unity web requests and coroutines; speech also advances through `Tick()` in the controller's `Update()`.

## 3. Read the source in this order

1. [ExperimentModels.cs](../../Assets/Scripts/Data/ExperimentModels.cs): conditions, stages, words, stories, packages, results.
2. [SampleScene.unity](../../Assets/Scenes/SampleScene.unity): the entry scene and its configured `MemoryPalaceExperimentController`.
3. [MemoryPalaceExperimentController.cs](../../Assets/Scripts/Runtime/MemoryPalaceExperimentController.cs): search for `Awake`, `Update`, and `BeginSimpleSetupFlow`, then follow the workflow table below. Reading this roughly 30,000-line file straight through is less useful than following one path.
4. [RoomSpecModels.cs](../../Assets/Scripts/Data/RoomSpecModels.cs): how rooms and furniture anchors are represented.
5. [Controller.SceneUi.cs](../../Assets/Scripts/Runtime/MemoryPalaceExperimentController.SceneUi.cs) and [MemoryPalaceSceneUiView.cs](../../Assets/Scripts/Runtime/MemoryPalaceSceneUiView.cs): how buttons invoke controller actions and state reaches the Canvas.
6. [Controller.VrStudyFocus.cs](../../Assets/Scripts/Runtime/MemoryPalaceExperimentController.VrStudyFocus.cs): the current click-to-learn interaction.
7. The story and speech services in section 7, then the export and transfer methods in section 8.

Search by method name; line numbers shift as this large controller changes.

## 4. Startup and the frame loop

`SampleScene` starts the experiment through the `MemoryPalaceExperimentController` attached to its `MemoryPalaceExperiment` object.

`MemoryPalaceExperimentController.Awake()` loads demo data, ensures the scene scaffold, reads environment/local configuration and saved preferences, initializes services and scene UI, and schedules local-package loading/remote fetching for an Android player. Inspector references and values from the saved scene also matter; changing a C# initializer alone may not change them.

`Update()` maintains the scene, tracking, speech, instructions, and Canvas. It then dispatches input and behavior according to the `stage` field. For example, Study updates markers and the voice route, handles VR input when available, and otherwise handles desktop controls. RoomBuilder uses its own input handler. Recall handles feedback advancement and its time limit.

`OnGUI()` retains the legacy interface. The editable Canvas is another presentation layer over the same experiment state and actions.

## 5. Follow one participant session

```mermaid
flowchart TD
    Setup --> Choice{Room condition}
    Choice -->|Self room| Builder[RoomBuilder]
    Choice -->|Example room| Familiar[RoomFamiliarization]
    Builder --> Familiar
    Familiar --> PreTest
    PreTest --> Story{Story condition}
    Story -->|Participant| Author[StoryAuthoring]
    Story -->|LLM| Generate[Generation: choose a candidate]
    Author --> Assign[SelfAuthoring: furniture assignment]
    Generate --> Assign
    Assign --> Ready[Images and audio preparation / VR start gate]
    Ready --> Study
    Study --> Recall[Recall: immediate assessment]
    Recall --> Result[Result + JSON/CSV export]
```

| Step | Controller methods to follow | Behavior and important gates |
| --- | --- | --- |
| Setup | `BeginSimpleSetupFlow`, `BeginPlaySession` | Prepares the formal pool and starts a session. A Play session retains its selected condition. |
| Room | `OpenRoomBuilder`, `CompleteRoomBuilding`, `StartRoomFamiliarization` | Self rooms use the grid Builder with a ten-minute soft limit/overtime reminder, then the same fixed two-minute PC exploration used by example rooms. Builder requires nine distinct valid furniture types; exploration automatically enters screening. |
| Screening | `BeginPreTest`, `SubmitPreTestAnswer`, `CompletePreTest` | Shuffles the formal candidate pool using a recorded seed and collects eight unknown words. Fewer than eight blocks progression. |
| Participant story | `BeginParticipantStoryPhase`, `SplitParticipantStoryIntoSentences`, `FinalizeParticipantStory` | The participant classifies sentences into target-word segments. Original input and annotated study text are stored separately. |
| LLM story | `BeginLlmStoryPhase`, `StartLlmStoryGenerationRequest`, `ConfirmSelectedLlmStory` | Generates candidates, validates them, and uses the selected story. The configured candidate count is three. |
| Assignment | `BeginFurnitureAssignmentFlow`, `CanEnterStudyAfterAssignment`, `FinalizeSelfChoiceAndEnterStudy` | Binds each word to furniture. Both completed assignments and ready story content are required. Assignment must preserve story order. |
| Preparation | `LoadWordImagesForCurrentItems`, `PrepareVoiceAudioBeforeStudyRoutine`, `EnterStudyRoom` | Loads pictures, optionally preloads speech, builds the room, and presents a VR readiness gate. |
| Learning | `BeginLearningAfterParticipantReady`, `UpdateVoiceRoute`, `HandleVrStudyRuntime` | The study timer begins when the participant starts learning, rather than when the room is constructed. |
| Assessment | `BeginSnapshotTest`, `StartRecognitionBlock`, `AdvanceRecognitionFlow` | The active immediate path starts with spatial-anchor recognition, then word-image recognition. It records choices and response times. |
| Finish | `CompleteImmediatePostTest`, `BuildExportPayload`, `WriteExportFiles` | Saves results and shows the completion receipt. Export failures are surfaced in the status message. |

The controller defines target durations of 10 minutes for room work, 5 for screening, 10 for story work, 3 for assignment, and 10 for study. Targets and enforced deadlines are not interchangeable: room completion can be ended early, screening requires eight unknown words, and the immediate post-test has a five-minute timeout. Read each transition before changing timing behavior.

`ExperimentStage` also contains `Questionnaire`; questionnaire data and UI remain in the code. The current `ShouldFinishWithoutInAppQuestionnaire()` returns `true`, so immediate assessment normally proceeds directly to Result. Its comment specifies a later Google Forms questionnaire joined using the session ID. Likewise, the retained word-meaning assessment code is not an extra block in the current `AdvanceRecognitionFlow()` path.

## 6. Rooms, UI, and VR

For a Meta rig, application placement, locomotion, snap turns, and height adjustments move the outer `Camera` GameObject (`OVRCameraRig.transform`). `TrackingSpace` retains its authored local transform and remains the coordinate frame for headset/controller poses, controller rays, and walking gain. Entry placement accounts for both the existing rig transform and the TrackingSpace offset; cleanup preserves the scene-authored Camera rig. The configured study-entry eye height still determines the initial viewpoint above the virtual floor.

### Rooms are data, then runtime objects

`RoomSpecDefinition` contains camera poses, environment primitives, and furniture anchors. An `AnchorDefinition` has a stable ID, label, transform, `modelKey`, and optional procedural model parts. `RoomSpecCatalog` holds the active room in static state, loads `MemPalaceRoomSpec` on demand, supplies defaults, and supports replacing the room.

The controller converts the Builder's grid model to a room spec and builds runtime geometry from that data. Look for `BuildRoomSpecFromGridLayout`, `BuildSelfChoiceRoom`, `BuildStudyRoom`, and `CreateFurnitureModel`. Saved Builder archives also preserve layout information for later editing.

`FurniturePrefabAvailability` checks whether a prefab has usable meshes and materials. Procedural fallback furniture allows development with missing commercial assets. Root prefab scale and rotation matter; avoid normalizing them indiscriminately.

### Two UI paths share the controller

| File | Responsibility |
| --- | --- |
| `MemoryPalaceSceneUiView.cs` | Scene-owned Canvas/templates, unique-name lookup, stage visibility and presentation. |
| `MemoryPalaceExperimentController.SceneUi.cs` | Binds named controls to actions and updates displayed values. For example, `Setup_Start` calls `BeginSimpleSetupFlow`. |
| `MemoryPalaceExperimentController.SceneVrUi.cs` | Instantiates the general study HUD/Ready prefabs and remaining scene-authored VR templates. |
| `VrStudyHudView.cs`, `VrStudyStartGateView.cs`, `VrStudyPanelView.cs` | Prefab-owned UI references and runtime action binding for the general HUD, Ready gate, and furniture learning card. |
| `MemoryPalaceSceneUiBuilder.cs` in `Assets/Editor/` | Bakes the legacy UI specification into the scene and validates control names. |

All runtime filenames in that table are under `Assets/Scripts/Runtime/`. The Canvas hierarchy is editable, but its unique control names act as an interface to code. Rebaking replaces the existing editable UI. See [the scene UI notes](../../Assets/Scenes/EditableSceneUI_README.md).

### Current VR learning interaction

`MemoryPalaceExperimentController.VrStudyFocus.cs` owns explicit furniture selection and a focused learning card. `IsVrStudyFurnitureEligible()` checks study state, distance, membership, and narrated-route eligibility. `TryEnterVrStudyFocus()` records the selected item while joystick navigation, configured walking gain, and native head tracking remain available. Opening or closing the card does not require recentering the sticks.

Ray selection respects nearer furniture occlusion. The focused card is instantiated from `Assets/Resources/UI/VrStudyPanel.prefab`. `VrStudyPanelView` owns its serialized content references and button bindings; the controller supplies data and action eligibility through a serialized prefab-view field, with a Resources fallback. It uses a world-space Canvas anchored 0.5 m in front of the selected furniture at the world-space eye height sampled when the panel opens and rotates about the vertical axis toward the participant. Within 0.25 m horizontally of that anchor, the panel shifts outward to keep its vertical plane at least 0.25 m from the headset, then returns to the furniture anchor when the participant steps away. Editing an older scene Study Panel template does not change this prefab.

Comfort behavior is split across `.VrComfort.cs`, `VrPeripheralBlur.cs`, and `VrPeripheralBlurRendererFeature.cs`, with shaders under Resources. The renderer feature integrates peripheral blur with URP; controller code handles the movement-related vignette state.

## 7. Story, image, and speech services

### Story generation

[OllamaLlmService.cs](../../Assets/Scripts/Services/OllamaLlmService.cs) has a historical name: it also routes requests to Claude and OpenAI, and retains Gemini support. The active provider enum exposes `ClaudeHaiku` and `GptLuna`; the controller's `CreateLlmService()` passes the selected backend configuration.

`GenerateStory()` performs planning, writing, response parsing/validation, and at most one story repair. An incomplete planning response can receive a structural fallback plan, but the resulting participant-facing story still goes through validation. Request failures return through error callbacks. This is asynchronous coroutine work, with status maintained by the controller.

[MnemonicStoryPrompts.cs](../../Assets/Scripts/Services/MnemonicStoryPrompts.cs) builds the runtime prompts and JSON output contracts. Its content policy version is `MSF-2.1`. External prompt-design documents are not runtime input; edit this C# file to change generated requests, then run the prompt compatibility checks.

### Participant stories

[ParticipantStoryEnglish.cs](../../Assets/Scripts/Services/ParticipantStoryEnglish.cs) matches English meanings and known inflections using the bundled `EnglishInflections.bytes`. It adds Spanish annotations to the study copy and preserves `originalParticipantStory`. This is offline lexical matching; sentence assignment remains participant-confirmed. It is not semantic disambiguation.

### Pictures and retained generation tooling

[WordImageCatalog.cs](../../Assets/Scripts/Services/WordImageCatalog.cs) resolves word images through Resources. The controller falls back to a programmatic blank texture if neither the word image nor placeholder asset is available. A loaded blank texture can satisfy a development readiness check; it does not establish that approved research imagery is present.

`PreGeneratedMnemonicCatalog`, `PreGeneratedImageCueCatalog`, `MockMnemonicGenerator`, and image-generation/review code remain available. Their presence does not mean the normal continuous-story flow requires live image generation. That flow loads local word pictures through `LoadWordImagesForCurrentItems`.

### Speech

[ElevenLabsTextToSpeechService.cs](../../Assets/Scripts/Services/ElevenLabsTextToSpeechService.cs) is also historically named. It handles configuration, prepared clips, preload/cache state, web requests, audio playback, seeking, and utterance completion/failure events. The controller calls `Tick()` and uses speech events to advance narration.

Narration can use the PC's [local TTS proxy](../../Tools/LocalTtsServer/local_tts_server.py), a FastAPI service whose default backend is Azure. It exposes `/health`, `/v1/models`, and `/v1/audio/speech`; Azure credentials remain in the proxy process. Formal word pronunciation uses prepared `Resources/WordAudio` with `localOnly`, so missing clips produce an error instead of automatic synthesis.

The shared development snapshot omits approved word pictures and prepared word audio; locally restored or untracked materials still need verification. See [onboarding](README.md) and [the asset inventory](../THIRD_PARTY_ASSETS.md) before treating a development run as a study-ready installation.

## 8. Data transfer and persistence

The main JSON contracts use serializable classes and `JsonUtility`:

| Contract | Purpose |
| --- | --- |
| `WordSetDefinition`, `WordEntry` | Candidate vocabulary and word/meaning pairs. |
| `StorySessionData`, `WordImageItemData` | Full story, original participant input, source/model metadata, ordered story segments and furniture links. |
| `MnemonicItemData` | Working per-word state, including its story segment and spatial assignment. The name also reflects older mnemonic workflows. |
| `VRSessionPackage` | PC-to-Quest content/configuration transfer. |
| `ExperimentSessionExport` | Research output: condition, timing, readiness, story, items, responses, scores and interaction logs. |

`TryWriteCurrentVRSessionPackage()` writes a timestamped package and `VRSessionPackages/session_package_latest.json`. The current package version is `vr_session_package_v4_adaptive_pretest`. Quest can load a local file or fetch it over HTTP; follow `TryLoadLocalSessionPackageFile`, `FetchRemoteSessionPackageRoutine`, `TryApplyRemoteSessionPackage`, and `EnterRemoteSessionPackageStudy`.

A session package carries data and settings. C#, scene, and shader changes require a new application build. Quest must use a reachable PC LAN address for services hosted on the PC; its own loopback address refers to the headset.

| Output | Desktop location | Android location |
| --- | --- | --- |
| Session JSON/CSV | `ExperimentExports/` beside `Assets/` | `Application.persistentDataPath/ExperimentExports/` |
| Saved rooms | `GeneratedRooms/` beside `Assets/` | `Application.persistentDataPath/GeneratedRooms/` |
| Saved learning snapshots | `Application.persistentDataPath/MemoryPalaceSessionData/…` | Same persistent-data subdirectory convention |

`BuildExportPayload()` assembles state; `WriteExportFiles()` serializes JSON and constructs the CSV. Treat field names, condition values, word order and anchor identities as shared interfaces with existing packages and analysis tools.

## 9. The delayed-test website

[Tools/DelayedTestWeb/server.py](../../Tools/DelayedTestWeb/server.py) is a separate standard-library Python HTTP service. It reads Unity exports, resolves a session ID or the latest session for a participant, creates a test attempt, scores responses, and writes delayed JSON/CSV results. The browser client lives in `web/app.js`, `index.html`, and `styles.css`.

The flow is typed English meanings followed by three-choice recognition. Round one does not reveal the answers. The service reports the seven-day schedule but permits early and repeated attempts. Results default to `ExperimentExports/DelayedTests/`; in-progress attempt state is held in the Python process.

The standalone web service defaults to port 8765. When also serving Quest session packages on 8765, launch the delayed test on 8766. See [its README](../../Tools/DelayedTestWeb/README.md) and the corrected launch examples in onboarding.

## 10. Making and checking changes

| Change | Start here | Relevant validation |
| --- | --- | --- |
| Stage transition or assignment | Controller methods in section 5 | Compile, relevant project checks, exercise the changed transition with a test ID. |
| Canvas appearance | Scene UI view / scene hierarchy | Validate unique control names; preview the affected stage. |
| LLM request format | Prompt builder and LLM service together | Story prompt compatibility checks; preserve parser contracts. |
| Participant text handling | `ParticipantStoryEnglish` | Participant Story English checks, including package round trips. |
| Furniture or Builder | Room models, controller, prefab availability | Furniture fallback and Builder delete-shortcut checks. |
| VR learning card or movement | `.VrStudyFocus.cs`, controller input | VR Click-to-Learn checks; headset validation for changed tracking/comfort behavior. |
| Vignette/blur | `.VrComfort.cs`, blur component/renderer/shader | VR Comfort Vignette checks and rendering validation. |
| Delayed testing | Python server and browser client | Python unit suite and a synthetic-session browser test. |

Use **Tools > Memory Palace > Run Project Checks** outside Play Mode for the offline aggregate. It includes the original-source regression baseline, furniture, prompts, participant English, Builder deletion, click-to-learn, general VR study UI, and comfort-vignette checks. Editable-UI validation remains separate. See the [regression guide](../REGRESSION_TESTS.md) for the complete runner and coverage. Some checks access private controller members through reflection, so a member rename can break them even when ordinary callers compile.

Do not call `RunBatch` check entry points inside a normal editing session; they can exit Unity. Offline checks do not verify external API credentials, Azure synthesis, Quest performance, or participant comfort.

The delayed-test unit suite is:

```powershell
python -m unittest discover -s Tools/DelayedTestWeb/tests -p "test_*.py"
```

## 11. Connecting with Unity CLI

The CLI executable is `unity`. Its local Editor bridge is the UPM package **`com.unity.pipeline`**, added to this checkout as **`0.9.1-exp.1`**. This is development tooling, not a replacement for application services such as speech.

Run from the repository root:

```powershell
unity status --project-path . --json
unity pipeline list --json
unity command --project-path . --detail compact --json
```

For example, the discovered `build` group exposes a read-only settings query:

```powershell
unity command build get_settings --project-path . --json
```

Pass the command group and verb as separate arguments. This query was verified against the running Editor during this walkthrough; it returned Android as the active target and `SampleScene` as an enabled build scene.

`status` should report this project's Editor as `ready`, and `pipeline list` should report `pipelineServer.isReachable: true`. Discover exact commands from the Editor's catalog before executing them; command names can differ between package versions.

After installation, an already-open Editor may need focus and time to import/compile. `STATUS_PIPELINE_LOAD_PENDING` indicates the manifest lists the package but the bridge has not started. Check import/compile status and Safe Mode before assuming the package is broken. A restricted agent shell can also hide running processes or block localhost.

## 12. Checkout limits and maintenance boundaries

The [setup and study guide](README.md) provides the included service commands and direct PC/Quest transfer workflow. Verify a script exists before recommending it.

Keep authored source in `Assets`, `Packages`, `ProjectSettings`, `Tools` and documentation. Unity's `Library`, `Temp`, logs, IDE projects and package cache are generated. Preserve `.meta` identities, scene references, serialized fields and manually tuned scene values. Keep research outputs and credentials out of shared source; ignored Resources configuration can still ship inside a build.

The large controller, static room catalog, and shared partial-class state are the present architecture. They create coupling between UI, stages, services and exports. Future extraction should preserve those contracts and move one responsibility at a time with the existing checks; this guide does not imply that such a refactor has been performed.
