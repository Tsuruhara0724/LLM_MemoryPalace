# Guided source tour

Project overview (`../../README.md`; omitted from this snapshot) · [Architecture](ARCHITECTURE.md)

| Start here | What to inspect |
| --- | --- |
| [ExperimentModels.cs](../../Assets/Scripts/Data/ExperimentModels.cs) | Conditions, stages, vocabulary, session packages, and export contracts |
| [RoomSpecModels.cs](../../Assets/Scripts/Data/RoomSpecModels.cs) | Rooms and furniture anchors |
| [MemoryPalaceExperimentController.cs](../../Assets/Scripts/Runtime/MemoryPalaceExperimentController.cs) | Startup and experiment transitions; begin at `Awake` |
| [SceneUi partial](../../Assets/Scripts/Runtime/MemoryPalaceExperimentController.SceneUi.cs) | Desktop UI bindings |
| [VR study focus](../../Assets/Scripts/Runtime/MemoryPalaceExperimentController.VrStudyFocus.cs) | Furniture selection and focused learning |
| [Physical room](../../Assets/Scripts/Runtime/MemoryPalaceExperimentController.PhysicalRoom.cs) | Physical-space constraints and calibration flow |
| [Room anchors](../../Assets/Scripts/Runtime/MemoryPalaceExperimentController.PhysicalRoomAnchors.cs) | Calibration anchor handling |
| [BirdView](../../Assets/Scripts/Runtime/MemoryPalaceExperimentController.BirdView.cs) | Trajectory recording and learning-round inspection |
| [Exposure](../../Assets/Scripts/Runtime/MemoryPalaceExperimentController.Exposure.cs) | Study preparation and exposure timing |
| [MnemonicStoryPrompts.cs](../../Assets/Scripts/Services/MnemonicStoryPrompts.cs) | Prompt construction |
| [OllamaLlmService.cs](../../Assets/Scripts/Services/OllamaLlmService.cs) | Generation requests and response handling |
| [Editor checks](../../Assets/Editor/) | Experiment invariants, data round trips, and interaction checks |
| [Delayed-test application](../../Tools/DelayedTestWeb/README.md) | Separate Python assessment workflow and synthetic tests |

For a short review, follow one target word from the data model through story assignment, furniture selection, and export. This is more useful than reading the entire controller in file order.
