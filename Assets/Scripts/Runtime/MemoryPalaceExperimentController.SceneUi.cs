using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MemPalaceLLM
{
    public sealed partial class MemoryPalaceExperimentController
    {
        private sealed class WordStoryInputRow
        {
            public GameObject Root;
            public InputField Input;
            public Text Label;
            public Text Feedback;
        }
        private readonly List<WordStoryInputRow> sceneUiWordStoryRows = new();
        private bool sceneUiEventsBound;
        private Button sceneUiStudyMovementButton;
        private Text sceneUiStudyMovementLabel;

        private bool IsEditableSceneUiActive()
        {
            return useEditableSceneUi && editableSceneUi != null && editableSceneUi.IsReady &&
                   (stage != ExperimentStage.Setup || !showLegacySetupUi);
        }

        private void InitializeEditableSceneUiRuntime()
        {
            if (!useEditableSceneUi || editableSceneUi == null)
            {
                return;
            }

            if (!editableSceneUi.RebuildLookup())
            {
                Debug.LogWarning(
                    "Memory Palace editable Scene UI is incomplete. The legacy IMGUI interface remains active. " +
                    "Run Tools > Memory Palace > Bake Legacy UI Into SampleScene.");
                return;
            }

            BindEditableSceneUiEvents();
            UpdateEditableSceneUiRuntime();
        }

        private void BindEditableSceneUiEvents()
        {
            if (sceneUiEventsBound || editableSceneUi == null)
            {
                return;
            }

            BindInput("Setup_ParticipantInput", value => participantId = value);
            BindInput("Setup_RoomLoadInput", value => roomArchiveLoadFileName = value);
            for (var i = 0; i < PreparedStudyConditions.Length; i++)
            {
                var group = PreparedStudyConditions[i];
                BindButton($"Setup_Condition{i + 1}", () => condition = group);
            }
            BindButton("Setup_Start", BeginSimpleSetupFlow);
            BindButton("Setup_StartSaved", BeginSimpleSetupFlowWithSavedRoom);
            BindButton("Setup_ReloadExample", ReloadDefaultRoomForSetup);
            BindButton("Setup_Researcher", OpenResearchSettings);
            BindButton("Common_LegacyUi", SwitchToLegacyUi);
            AddVignetteTestEntryButton();
            AddSceneUiDelayedTestEntry();

            BindButton("Room_ModeFloor", () => SetGridEditorMode(GridEditorMode.Floor));
            BindButton("Room_ModeWall", () => SetGridEditorMode(GridEditorMode.Wall));
            BindButton("Room_ModeFurniture", () => SetGridEditorMode(GridEditorMode.Furniture));
            BindButton("Room_ModeSelect", () => SetGridEditorMode(GridEditorMode.Select));
            BindButton("Room_Center", MoveCameraToPlanView);
            BindButton("Room_Undo", UndoGridRoomEdit);
            BindButton("Room_Redo", RedoGridRoomEdit);
            BindButton("Room_ToggleOptions", ToggleSceneUiRoomOptions);
            BindButton("Room_FillArea", ResetSceneUiRoomShapeToBuildArea);
            BindButton("Room_LShape", ResetSceneUiRoomShapeToLShape);
            BindInput("Room_ArchiveName", value => roomArchiveName = value);
            BindInput("Room_LoadName", value => roomArchiveLoadFileName = value);
            BindButton("Room_Save", SaveGridRoomLayout);
            BindButton("Room_SaveParticipant", SaveSceneUiRoomWithParticipantId);
            BindButton("Room_Load", () => LoadGridRoomLayoutByFileName(roomArchiveLoadFileName));
            BindButton("Room_LoadLatest", LoadLatestGridRoomLayout);
            BindButton("Room_Refresh", RefreshSavedRoomArchiveFileNames);
            BindButton("Room_Move", ToggleSelectedGridFurnitureMove);
            BindButton("Room_Rotate", RotateSelectedGridFurniture);
            BindButton("Room_Remove", DeleteSelectedGridFurniture);
            BindButton("Room_Done", CompleteRoomBuilding);
            for (var i = 0; i < GridFurnitureDefinitions.Length; i++)
            {
                var captured = i;
                BindButton($"Room_Furniture_{i}", () => SelectGridFurnitureDefinitionFromSceneUi(captured));
            }

            BindButton("Familiarization_Done", CompleteSceneUiRoomFamiliarization);

            BindInput("PreTest_Answer", value =>
            {
                if (InPreparedVocabulary) preparedAnswer = value;
                else preTestAnswer = value;
            });
            BindButton("PreTest_Submit", SubmitVocabularyInput);

            BindButton("Generation_Cancel", CancelMnemonicGeneration);
            BindButton("Generation_Retry", RetryLlmStoryGeneration);
            BindButton("Generation_Back", ReturnFromGenerationToSetup);

            BindButton("Story_Continue", CompleteStoryExposure);
            BindButton("Story_Back", ReturnToSetupFromSceneUi);

            BindButton("Assignment_Clear", ClearSelectedFurnitureAssignment);
            AddSceneUiStudyMovementChoice();
            BindButton("Assignment_EnterStudy", () => FinalizeSelfChoiceAndEnterStudy());
            BindButton("Assignment_Leave", HandleMatchingSecondaryAction);
            for (var i = 0; i < RandomAdvancedWordCount; i++)
            {
                var captured = i;
                BindButton($"Assignment_Word_{i}", () => AssignSceneUiWordToSelectedFurniture(captured));
            }

            BindButton("Study_Replay", ReplayCurrentVoiceStep);
            BindButton("Study_Restart", StartVoiceRoute);
            BindButton("Study_Finish", () => BeginSnapshotTest(true));
            BindButton("Study_Back", LeaveStudyToSetupFromSceneUi);
            BindButton("Study_Capture", CaptureSelectedStudyItemFromSceneUi);
            BindButton("Study_Pronounce", PlaySelectedStudyWordPronunciation);
            BindButton("Overlay_SubtitleAdvance", () => AdvanceVoiceRouteAfterStorySegment(true));

            BindInput("Recall_TypedAnswer", value => postTestAnswer = value);
            BindButton("Recall_SubmitTyped", SubmitTypedPostTestAnswer);
            BindButton("Recall_Next", AdvanceRecognitionFlow);
            BindButton("Recall_Back", ReturnToStudyFromSceneUi);
            BindButton("Recall_ContinueQuestionnaire", ContinueEmptyRecallToQuestionnaireFromSceneUi);
            for (var i = 0; i < RequiredImagePromptCandidateCount; i++)
            {
                var captured = i;
                BindButton($"Recall_Option_{i}", () => SubmitSceneUiRecognitionOption(captured));
            }

            BindQuestionnaireSlider("Questionnaire_Mental", value => questionnaire.mentalDemand = value);
            BindQuestionnaireSlider("Questionnaire_Physical", value => questionnaire.physicalDemand = value);
            BindQuestionnaireSlider("Questionnaire_Temporal", value => questionnaire.temporalDemand = value);
            BindQuestionnaireSlider("Questionnaire_Performance", value => questionnaire.performance = value);
            BindQuestionnaireSlider("Questionnaire_Effort", value => questionnaire.effort = value);
            BindQuestionnaireSlider("Questionnaire_Frustration", value => questionnaire.frustration = value);
            BindQuestionnaireSlider("Questionnaire_Vividness", value => questionnaire.vividness = value);
            BindQuestionnaireSlider("Questionnaire_Helpfulness", value => questionnaire.helpfulness = value);
            BindQuestionnaireSlider("Questionnaire_Trust", value => questionnaire.trust = value);
            BindInput("Questionnaire_Notes", value => questionnaire.notes = value);
            BindButton("Questionnaire_Finish", FinishQuestionnaireFromSceneUi);
            BindButton("Questionnaire_Back", ReturnToStudyFromSceneUi);

            BindButton("Result_Return", ReturnToSetupFromSceneUi);
            sceneUiEventsBound = true;
        }

        private void BindButton(string objectName, Action callback)
        {
            var button = editableSceneUi.Get<Button>(objectName);
            if (button != null)
            {
                button.onClick.AddListener(() => callback?.Invoke());
            }
        }

        private void AddSceneUiStudyMovementChoice()
        {
            var entry = editableSceneUi.Get<Button>("Assignment_EnterStudy");
            if (entry == null)
            {
                return;
            }

            // Reuse the existing operator UI's sizing and style without rebaking the scene.
            sceneUiStudyMovementButton = Instantiate(entry, entry.transform.parent);
            sceneUiStudyMovementButton.name = "Assignment_StudyMovement";
            sceneUiStudyMovementButton.transform.SetSiblingIndex(entry.transform.GetSiblingIndex());
            sceneUiStudyMovementLabel = sceneUiStudyMovementButton.GetComponentInChildren<Text>(true);
            if (sceneUiStudyMovementLabel != null)
            {
                sceneUiStudyMovementLabel.name = "Assignment_StudyMovementLabel";
            }
            sceneUiStudyMovementButton.onClick = new Button.ButtonClickedEvent();
            sceneUiStudyMovementButton.onClick.AddListener(() =>
            {
                vrStudyMovement = UsesStandingVrStudy ? VrStudyMovement.ControllerSeated : VrStudyMovement.PhysicalStanding;
                RefreshSceneUiStudyMovementChoice();
            });
            RefreshSceneUiStudyMovementChoice();
        }

        private void RefreshSceneUiStudyMovementChoice()
        {
            if (sceneUiStudyMovementButton != null)
            {
                sceneUiStudyMovementButton.interactable = !isPreparingVoiceAudioBeforeStudy;
            }
            if (sceneUiStudyMovementLabel != null)
            {
                sceneUiStudyMovementLabel.text = VrStudyMovementLabel + "\n(Click to change)";
            }
        }

        private void BindInput(string objectName, Action<string> callback)
        {
            var input = editableSceneUi.Get<InputField>(objectName);
            if (input != null)
            {
                input.onValueChanged.AddListener(value => callback?.Invoke(value));
            }
        }

        private void BindQuestionnaireSlider(string objectName, Action<int> callback)
        {
            var slider = editableSceneUi.Get<Slider>(objectName);
            if (slider != null)
            {
                slider.onValueChanged.AddListener(value => callback?.Invoke(Mathf.RoundToInt(value)));
            }
        }

        private void UpdateEditableSceneUiRuntime()
        {
            if (!useEditableSceneUi || editableSceneUi == null)
            {
                return;
            }

            if (!editableSceneUi.IsReady && !editableSceneUi.RebuildLookup())
            {
                return;
            }

            if (!sceneUiEventsBound)
            {
                BindEditableSceneUiEvents();
            }

            var hideDesktopInterface = IsVrParticipantViewActive() || (InPreparedDesktop && !UsesPreparedDesktopCanvas) ||
                                       (stage == ExperimentStage.Setup && showLegacySetupUi);
            editableSceneUi.SetInterfaceVisible(!hideDesktopInterface);
            if (hideDesktopInterface)
            {
                return;
            }

            HandleSceneUiKeyboardShortcuts();
            if (InPreparedDesktop && !UsesPreparedDesktopCanvas)
            {
                editableSceneUi.SetInterfaceVisible(false);
                return;
            }
            var sceneUiStage = InPreparedVocabulary ? ExperimentStage.PreTest : InPreparedSpatial ? ExperimentStage.Recall :
                stage == ExperimentStage.StoryReview ? ExperimentStage.StoryAuthoring : stage;
            editableSceneUi.ShowOnlyStage("Stage_" + sceneUiStage);
            editableSceneUi.ApplyLegacyStageTheme(sceneUiStage);
            editableSceneUi.SetText("Common_Title", GetSceneUiHeaderTitle());
            editableSceneUi.SetText("Common_Status", GetSceneUiHeaderSubtitle());
            editableSceneUi.SetText("Common_Stage", GetSceneUiHeaderBadge());
            editableSceneUi.SetStageProgress(GetStageStepNumber() / 7f);

            if (InPreparedVocabulary)
            {
                editableSceneUi.SetText("Common_Title", GetPreparedDesktopTitle());
                editableSceneUi.SetText("Common_Status", "Enter the English meaning of each Spanish word.");
                editableSceneUi.SetText("Common_Stage", string.Empty);
                RefreshPreparedVocabulary();
                return;
            }
            if (InPreparedSpatial)
            {
                editableSceneUi.SetText("Common_Title", GetPreparedDesktopTitle());
                editableSceneUi.SetText("Common_Status", "Choose which furniture view matches each Spanish word.");
                editableSceneUi.SetText("Common_Stage", string.Empty);
                RefreshSceneUiRecall();
                return;
            }

            switch (stage)
            {
                case ExperimentStage.Setup:
                    RefreshSceneUiSetup();
                    break;
                case ExperimentStage.RoomBuilder:
                    RefreshSceneUiRoomBuilder();
                    break;
                case ExperimentStage.RoomFamiliarization:
                    RefreshSceneUiFamiliarization();
                    break;
                case ExperimentStage.PreTest:
                    RefreshSceneUiPreTest();
                    break;
                case ExperimentStage.Generation:
                    RefreshSceneUiGeneration();
                    break;
                case ExperimentStage.StoryReview:
                case ExperimentStage.StoryAuthoring:
                    RefreshSceneUiStoryAuthoring();
                    break;
                case ExperimentStage.SelfAuthoring:
                    RefreshSceneUiFurnitureAssignment();
                    break;
                case ExperimentStage.Study:
                    RefreshSceneUiStudy();
                    break;
                case ExperimentStage.Recall:
                    RefreshSceneUiRecall();
                    break;
                case ExperimentStage.Questionnaire:
                    RefreshSceneUiQuestionnaire();
                    break;
                case ExperimentStage.Result:
                    RefreshSceneUiResult();
                    break;
            }

            RefreshSceneUiOverlays();
        }

        private string GetSceneUiHeaderTitle()
        {
            return stage switch
            {
                ExperimentStage.Setup => "Prepare the expedition",
                ExperimentStage.RoomBuilder => "Create your memory room",
                ExperimentStage.RoomFamiliarization => "Explore the room",
                ExperimentStage.PreTest => "Vocabulary baseline",
                ExperimentStage.Generation => "Prepare per-word stories",
                ExperimentStage.StoryReview => "Read per-word stories",
                ExperimentStage.StoryAuthoring => "Write per-word stories",
                ExperimentStage.SelfAuthoring => "Map words to landmarks",
                ExperimentStage.Study => "Walk the memory route",
                ExperimentStage.Recall => "Immediate recall",
                ExperimentStage.Questionnaire => "Research questionnaire",
                ExperimentStage.Result => "Session complete",
                _ => "Memory Palace"
            };
        }

        private string GetSceneUiHeaderSubtitle()
        {
            return stage switch
            {
                ExperimentStage.Setup => "Configure one controlled vocabulary-learning session.",
                ExperimentStage.RoomBuilder => $"Shape a familiar place, then add at least {MinimumGridFurnitureTypeCount} distinct landmarks.",
                ExperimentStage.RoomFamiliarization => "Explore the room on PC for exactly 2 minutes before the vocabulary task begins.",
                ExperimentStage.PreTest => "Spanish → English screening · no correctness feedback is shown.",
                ExperimentStage.Generation => "Preparing one independent English story per word. Reading time starts after generation.",
                ExperimentStage.StoryReview => "Read every story during the full 10-minute period.",
                ExperimentStage.StoryAuthoring => "Write a separate 10–20-word story in each target word's box.",
                ExperimentStage.SelfAuthoring => "Give every target word one unique furniture landmark.",
                ExperimentStage.Study => "Follow the guided route and encode each word–landmark association.",
                ExperimentStage.Recall => "Complete the immediate post-test without returning to the study material.",
                ExperimentStage.Questionnaire => "Record workload and experience measures for this session.",
                ExperimentStage.Result => "Exports are ready for the research record.",
                _ => string.Empty
            };
        }

        private string GetSceneUiHeaderBadge()
        {
            return $"{GetStageStepNumber():00} / 07  ·  {GetStageDisplayName().ToUpperInvariant()}";
        }

        private void HandleSceneUiKeyboardShortcuts()
        {
            var keyboard = Keyboard.current;
            var selected = EventSystem.current?.currentSelectedGameObject;
            if (keyboard == null || selected == null ||
                (!keyboard.enterKey.wasPressedThisFrame && !keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                return;
            }

            if ((stage == ExperimentStage.PreTest || InPreparedVocabulary) &&
                selected == editableSceneUi.Get<InputField>("PreTest_Answer")?.gameObject)
            {
                SubmitVocabularyInput();
            }
            else if (stage == ExperimentStage.Recall &&
                     selected == editableSceneUi.Get<InputField>("Recall_TypedAnswer")?.gameObject &&
                     !awaitingRecognitionAdvance)
            {
                SubmitTypedPostTestAnswer();
            }
        }

        private void RefreshSceneUiSetup()
        {
            EnsureFormalWordSetForSimpleSetup();
            editableSceneUi.SetInputText("Setup_ParticipantInput", participantId);
            editableSceneUi.SetInputText("Setup_RoomLoadInput", roomArchiveLoadFileName);
            editableSceneUi.SetText("Setup_Intro", "Choose study group A, B, or C.");
            editableSceneUi.SetText("Setup_VocabularyDescription", StudyMaterialNotice);
            editableSceneUi.SetVisible("Setup_Condition4", false);
            for (var i = 0; i < PreparedStudyConditions.Length; i++)
            {
                var group = PreparedStudyConditions[i];
                var buttonName = $"Setup_Condition{i + 1}";
                editableSceneUi.SetSelected(buttonName, condition == group);
                editableSceneUi.SetInteractable(buttonName, !playSessionActive);
                var label = editableSceneUi.Get<Button>(buttonName)?.GetComponentInChildren<Text>();
                if (label != null) label.text = "GROUP " + GetPreparedStudyGroup(group);
            }

            editableSceneUi.SetText("Setup_ConditionDescription", GetSimpleSetupConditionDescription());
            editableSceneUi.SetText("Setup_NextHint",
                string.IsNullOrWhiteSpace(studySetupError) ? GetSimpleSetupNextStepHint() : studySetupError);
            editableSceneUi.SetText("Setup_StartLabel", GetSimpleSetupNextStepLabel());
            editableSceneUi.SetVisible("Setup_SavedRoomGroup", !IsPreparedStudy && ConditionUsesSelfRoom());
            editableSceneUi.SetVisible("Setup_ReloadExample", !ConditionUsesSelfRoom());
            editableSceneUi.SetText(
                "Setup_RoomDescription",
                IsPreparedStudy ? "Build your familiar room after the pre-test."
                : ConditionUsesSelfRoom()
                    ? "Participant-created familiar room. A saved room JSON may be reused."
                    : skipRoomExploration ? "Prepared example_room.json. Continue directly to the pre-test."
                    : "Prepared example_room.json. The participant explores it before the pre-test.");
            editableSceneUi.SetInteractable("Setup_Start", !isGeneratingRoom && !isGenerating);
            editableSceneUi.SetInteractable("Setup_StartSaved", !playSessionActive);
            editableSceneUi.SetInteractable("Setup_DelayedTest", !playSessionActive);
        }

        private void RefreshSceneUiRoomBuilder()
        {
            EnsureGridRoomEditorInitialized();
            EnsureGridRoomLayoutLists();
            editableSceneUi.SetText("Room_Title", GetGridBuilderStepTitle());
            editableSceneUi.SetText("Room_Instructions", GetGridBuilderStepInstruction());
            editableSceneUi.SetText("Room_BuildArea", GetSelfRoomBuildAreaSummary());
            var placedTypeCount = GetPlacedGridFurnitureTypeCount();
            var remainingTypeCount = Mathf.Max(0, MinimumGridFurnitureTypeCount - placedTypeCount);
            editableSceneUi.SetText(
                "Room_Status",
                string.IsNullOrWhiteSpace(gridEditorStatus)
                    ? remainingTypeCount > 0
                        ? $"Next objective: place {remainingTypeCount} more distinct landmark{(remainingTypeCount == 1 ? string.Empty : "s")}."
                        : "Landmark requirement complete. Review the room, then continue."
                    : gridEditorStatus);
            editableSceneUi.SetText(
                "Room_Count",
                $"LANDMARKS  {placedTypeCount}/{MinimumGridFurnitureTypeCount}   ·   " +
                $"{gridRoomLayout.floorCells.Count} floor tiles | {gridRoomLayout.manualWalls.Count} inside walls");
            editableSceneUi.SetInputText("Room_ArchiveName", roomArchiveName);
            editableSceneUi.SetInputText("Room_LoadName", roomArchiveLoadFileName);
            editableSceneUi.SetText("Room_LastSaved", string.IsNullOrWhiteSpace(lastSavedRoomArchiveFileName)
                ? string.Empty
                : "Last saved: " + lastSavedRoomArchiveFileName);
            editableSceneUi.SetInteractable("Room_Undo", gridUndoStack.Count > 0);
            editableSceneUi.SetInteractable("Room_Redo", gridRedoStack.Count > 0);
            editableSceneUi.SetText("Room_ToggleOptionsLabel", showRoomBuilderOptions ? "Hide room options" : "Room options");
            editableSceneUi.SetVisible("Room_OptionsGroup", showRoomBuilderOptions);
            editableSceneUi.SetVisible("Room_FurnitureSection", gridEditorMode == GridEditorMode.Furniture);
            // The building timer used to replace the control instructions whenever it ran, which since the
            // 10-minute building limit is always. The instructions fill the 60 px hint (3 lines), so the timer
            // goes in compact form on the title line instead.
            editableSceneUi.SetText("Room_HudTitle", roomExposureTiming == null
                ? GetGridBuilderStepTitle()
                : GetGridBuilderStepTitle() + "   |   " + CompactExposureTimerText(roomExposureTiming, roomPhaseStartTime));
            editableSceneUi.SetText("Room_HudHint", GetGridBuilderViewportHint());

            for (var i = 0; i < 4; i++)
            {
                editableSceneUi.SetSelected($"Room_Mode{(i == 0 ? "Floor" : i == 1 ? "Wall" : i == 2 ? "Furniture" : "Select")}", (int)gridEditorMode == i);
            }

            for (var i = 0; i < GridFurnitureDefinitions.Length; i++)
            {
                var definition = GridFurnitureDefinitions[i];
                var alreadyPlaced = IsGridFurnitureDefinitionAlreadyPlaced(definition.id);
                editableSceneUi.SetText(
                    $"Room_FurnitureLabel_{i}",
                    alreadyPlaced ? "Placed - " + definition.displayName : definition.displayName);
                editableSceneUi.SetInteractable($"Room_Furniture_{i}", !alreadyPlaced);
                editableSceneUi.SetSelected($"Room_Furniture_{i}", selectedGridFurnitureDefinitionIndex == i);
            }

            var hasSelected = TryGetSelectedGridFurniture(out _, out var selectedDefinition);
            var showSelected = hasSelected && gridEditorMode != GridEditorMode.Furniture;
            editableSceneUi.SetVisible("Room_SelectedGroup", showSelected);
            if (showSelected)
            {
                editableSceneUi.SetText("Room_SelectedName", selectedDefinition.displayName);
                editableSceneUi.SetText(
                    "Room_MoveLabel",
                    movingGridFurnitureInstanceIndex == selectedGridFurnitureInstanceIndex ? "Cancel move" : "Move");
                editableSceneUi.SetInteractable("Room_Rotate", selectedDefinition.canRotate);
            }

            var canComplete = HasMinimumGridFurnitureTypes(out _) && TryValidateSelfRoomBuildArea(out _);
            editableSceneUi.SetInteractable("Room_ModeSelect", HasMinimumGridFurnitureTypes(out _));
            editableSceneUi.SetInteractable("Room_Done", canComplete && CanFinishRoomExposure());
            editableSceneUi.SetText(
                "Room_DoneLabel",
                !CanFinishRoomExposure() ? "Acknowledge the time reminder" : canComplete
                    ? playSessionActive && ConditionUsesSelfRoom()
                        ? skipRoomExploration ? "Finish → Pre-test" : "Finish → Explore (2 min)"
                        : "Save completed room"
                    : remainingTypeCount > 0 ? $"Place {remainingTypeCount} more landmark{(remainingTypeCount == 1 ? string.Empty : "s")}" : "Finish the room outline");
        }

        private void RefreshSceneUiFamiliarization()
        {
            editableSceneUi.SetText("Familiarization_Title", "Explore the room");
            editableSceneUi.SetText("Familiarization_Timer", ExposureTimerText(roomExposureTiming, roomPhaseStartTime));
            editableSceneUi.SetText("Familiarization_Instructions", "WASD: move | Right mouse drag: look. Explore the furniture and layout for exactly 2 minutes. The pre-test starts automatically when time ends.");
            editableSceneUi.SetVisible("Familiarization_Done", false);
        }

        private void RefreshSceneUiPreTest()
        {
            editableSceneUi.SetText("PreTest_Title", "Spanish Word Pre-test");
            editableSceneUi.SetText("PreTest_Instructions",
                "Type the English meaning. Leave it blank if you do not know. Screening stops after eight unknown words; no correctness feedback is shown.");
            var enoughCandidates = preTestCandidateWords.Count >= RandomAdvancedWordCount;
            var hasQuestion = enoughCandidates && preTestIndex >= 0 && preTestIndex < preTestCandidateWords.Count;
            editableSceneUi.SetVisible("PreTest_QuestionGroup", hasQuestion);
            editableSceneUi.SetVisible("PreTest_ErrorGroup", !hasQuestion);
            editableSceneUi.SetInteractable("PreTest_Submit", hasQuestion);
            editableSceneUi.SetInputText("PreTest_Answer", preTestAnswer);
            if (!hasQuestion)
            {
                editableSceneUi.SetText(
                    "PreTest_Error",
                    enoughCandidates
                        ? $"All {preTestCandidateWords.Count} candidates were screened, but fewer than 8 unknown words were found."
                        : statusMessage);
                return;
            }

            var elapsed = Time.unscaledTime - preTestStartTime;
            var unknownSlot = Mathf.Clamp(preTestUnknownWords.Count + 1, 1, RandomAdvancedWordCount);
            editableSceneUi.SetText("PreTest_Counter", $"Candidate {unknownSlot} / {RandomAdvancedWordCount}");
            editableSceneUi.SetText("PreTest_Word", preTestCandidateWords[preTestIndex].word);
            editableSceneUi.SetText(
                "PreTest_Timer",
                elapsed <= PreTestTargetSeconds
                    ? "Target time remaining: " + FormatPhaseTime(PreTestTargetSeconds - elapsed)
                    : "Five-minute target exceeded by " + FormatPhaseTime(elapsed - PreTestTargetSeconds));
        }

        private void RefreshSceneUiGeneration()
        {
            editableSceneUi.SetText("Generation_Title", "Preparing independent stories");
            editableSceneUi.SetText("Generation_Intro", "One English story per word: 10–20 words, 1–2 sentences. Read all stories for 10 minutes after generation finishes.");
            editableSceneUi.SetText("Generation_Timer", $"Generation wait {FormatPhaseTime(ExposureElapsed(llmGenerationStartTime))} · Reading timer has not started");
            editableSceneUi.SetVisible("Generation_ProgressGroup", isGenerating);
            editableSceneUi.SetText("Generation_Progress", statusMessage);
            editableSceneUi.SetText("Generation_Error", generationError ?? string.Empty);
            // Old scene-authored controls are hidden; no scene rebake is required.
            for (var i = 0; i < 3; i++) editableSceneUi.SetVisible($"Generation_Card_{i}", false);
            editableSceneUi.SetVisible("Generation_Confirm", false);
            editableSceneUi.SetVisible("Generation_Retry", !isGenerating);
            var retry = editableSceneUi.Get<Button>("Generation_Retry");
            if (retry != null && retry.GetComponentInChildren<Text>() != null)
                retry.GetComponentInChildren<Text>().text = "Retry Generation";
        }

        private void RefreshSceneUiStoryAuthoring()
        {
            var reading = stage == ExperimentStage.StoryReview;
            editableSceneUi.SetText("Story_Title", reading ? "Read one independent story per word" : "Write one independent story per word");
            editableSceneUi.SetText("Story_Intro", reading
                ? "Read all stories for 10 minutes. Furniture assignment starts automatically when time ends."
                : "Use 10–20 English words and 1–2 sentences per box. Use the full 10 minutes; completed stories advance automatically. Unfinished work may continue with extra time recorded.");
            editableSceneUi.SetText("Story_Timer", ExposureTimerText(storyExposureTiming, storyAuthoringStartTime));
            foreach (var name in new[] { "Story_FullText", "Story_ActionGrid", "Story_Split", "Story_ClearAssignments",
                         "Story_SplitStatus", "Story_SentenceTemplate", "Story_Preview", "Story_TargetWords" })
                editableSceneUi.SetVisible(name, false);
            RefreshSceneUiWordStoryRows();
            var ready = reading || AreParticipantStorySegmentsComplete();
            editableSceneUi.SetInteractable("Story_Continue", ready && StoryExposureTimeComplete());
            editableSceneUi.SetText("Story_Readiness", !StoryExposureTimeComplete()
                ? "Continue reading or writing until the 10-minute period ends."
                : ready ? "Ready to continue. Extra time is recorded." : GetParticipantStoryReadinessHint());
        }

        private void RefreshSceneUiWordStoryRows()
        {
            EnsureParticipantWordStoryShape();
            var container = editableSceneUi.GetTransform("Story_SentenceRows");
            var inputTemplate = editableSceneUi.Get<InputField>("Story_FullText");
            var labelTemplate = editableSceneUi.Get<Text>("Story_TargetWords");
            if (container == null || inputTemplate == null || labelTemplate == null) return;
            // Remove retired section captions in scenes baked before the per-word workflow.
            foreach (var label in container.parent.GetComponentsInChildren<Text>(true))
                if (label.text == "Classify each sentence" || label.text == "Word segment preview" || label.text == "English target words")
                    label.gameObject.SetActive(false);
            while (sceneUiWordStoryRows.Count < participantWordStories.Count)
            {
                var index = sceneUiWordStoryRows.Count;
                var root = new GameObject("Story_WordRow_" + index, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
                root.transform.SetParent(container, false);
                var layout = root.GetComponent<VerticalLayoutGroup>();
                layout.spacing = 6f;
                layout.padding = new RectOffset(6, 6, 8, 8);
                layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;
                root.GetComponent<LayoutElement>().preferredHeight = 210f;
                var label = Instantiate(labelTemplate, root.transform);
                label.name = "Story_WordLabel_" + index;
                label.gameObject.SetActive(true);
                label.color = new Color(0.46f, 0.80f, 0.80f, 1f);
                label.GetComponent<LayoutElement>().preferredHeight = 28f;
                var input = Instantiate(inputTemplate, root.transform);
                input.name = "Story_WordInput_" + index;
                input.gameObject.SetActive(true);
                input.lineType = InputField.LineType.MultiLineNewline;
                input.characterLimit = 600;
                input.GetComponent<LayoutElement>().preferredHeight = 88f;
                input.onValueChanged = new InputField.OnChangeEvent();
                input.onEndEdit = new InputField.EndEditEvent();
                input.onValueChanged.AddListener(value => { if (stage == ExperimentStage.StoryAuthoring) SetParticipantWordStory(index, value); });
                if (input.placeholder is Text placeholder) placeholder.text = "Write a separate English scene for this word…";
                var feedback = Instantiate(labelTemplate, root.transform);
                feedback.name = "Story_WordFeedback_" + index;
                feedback.gameObject.SetActive(true);
                feedback.fontSize = 15;
                feedback.fontStyle = FontStyle.Normal;
                feedback.supportRichText = false;
                feedback.color = input.textComponent.color;
                feedback.GetComponent<LayoutElement>().preferredHeight = 60f;
                sceneUiWordStoryRows.Add(new WordStoryInputRow { Root = root, Input = input, Label = label, Feedback = feedback });
            }
            for (var i = 0; i < sceneUiWordStoryRows.Count; i++)
            {
                var row = sceneUiWordStoryRows[i];
                var visible = i < participantWordStories.Count;
                row.Root.SetActive(visible);
                if (!visible) continue;
                var word = activeWordSet.words[i];
                row.Label.text = $"{i + 1}. {EscapeRichText(GetParticipantStoryTargetWord(word))}";
                var reading = stage == ExperimentStage.StoryReview;
                row.Input.readOnly = reading;
                if (reading)
                {
                    var item = currentStory.orderedItems[i];
                    if (row.Input.text != item.storySegment) row.Input.SetTextWithoutNotify(item.storySegment);
                    row.Feedback.text = $"{IsolatedMnemonicStories.CountWords(item.originalStory)} English words";
                    continue;
                }
                if (row.Input.text != participantWordStories[i]) row.Input.SetTextWithoutNotify(participantWordStories[i]);
                var valid = IsolatedMnemonicStories.Validate(participantWordStories[i], word, out var error);
                row.Feedback.text = valid
                    ? $"{IsolatedMnemonicStories.CountWords(participantWordStories[i])} words · Ready\n" + ParticipantStoryEnglish.AnnotateFirst(participantWordStories[i].Trim(), word)
                    : error;
            }
        }

        private void RefreshSceneUiFurnitureAssignment()
        {
            SetTextMatchingLayout(IsPreparedStudy);
            if (IsPreparedStudy)
            {
                RefreshTextMatching();
                return;
            }

            editableSceneUi.SetText("Assignment_Count", $"Assigned {CountSelfChoiceAssignments()} / {currentItems.Count}");
            editableSceneUi.SetText(
                "Assignment_Timer",
                ExposureTimerText(furnitureAssignmentExposureTiming, selfChoiceStartTime));
            var summary = new StringBuilder();
            for (var i = 0; i < currentItems.Count; i++)
            {
                var item = currentItems[i];
                summary.Append(i + 1).Append(". ").Append(item.word).Append(" (").Append(item.meaning).Append("): ")
                    .AppendLine(string.IsNullOrWhiteSpace(item.anchorId) ? "Not assigned" : item.anchorLabel);
            }
            editableSceneUi.SetText("Assignment_Summary", summary.ToString());

            var selected = selectedStudyItem != null;
            editableSceneUi.SetVisible("Assignment_SelectedGroup", selected);
            editableSceneUi.SetVisible("Assignment_SelectHint", !selected);
            MnemonicItemData assigned = null;
            if (selected)
            {
                assigned = GetAssignedSelfChoiceItem(selectedStudyItem.anchorId);
                editableSceneUi.SetText("Assignment_SelectedFurniture", selectedStudyItem.anchorLabel);
                editableSceneUi.SetText("Assignment_Current", assigned == null
                    ? "No word assigned"
                    : $"Current: {assigned.word} ({assigned.meaning})");
                editableSceneUi.SetInteractable("Assignment_Clear", assigned != null);
            }

            for (var i = 0; i < RandomAdvancedWordCount; i++)
            {
                var available = i < currentItems.Count;
                editableSceneUi.SetVisible($"Assignment_Word_{i}", available);
                if (!available)
                {
                    continue;
                }

                var item = currentItems[i];
                var assignedHere = selected && string.Equals(item.anchorId, selectedStudyItem.anchorId, StringComparison.OrdinalIgnoreCase);
                var usedElsewhere = !string.IsNullOrWhiteSpace(item.anchorId) && !assignedHere;
                editableSceneUi.SetText(
                    $"Assignment_WordLabel_{i}",
                    assignedHere ? $"Selected: {item.word}\n{item.meaning}"
                        : usedElsewhere ? $"{item.word}\nUsed: {item.anchorLabel}"
                        : $"{item.word}\n{item.meaning}");
                editableSceneUi.SetInteractable($"Assignment_Word_{i}", selected && !usedElsewhere);
                editableSceneUi.SetSelected($"Assignment_Word_{i}", assignedHere);
            }

            editableSceneUi.SetRawImage(
                "Assignment_Image",
                assigned != null && mnemonicImageCues.TryGetValue(assigned.word, out var texture) ? texture : null);
            var canEnter = CanEnterStudyAfterAssignment();
            RefreshSceneUiStudyMovementChoice();
            editableSceneUi.SetInteractable("Assignment_EnterStudy", canEnter && !isPreparingVoiceAudioBeforeStudy);
            editableSceneUi.SetText("Assignment_EnterLabel", isPreparingVoiceAudioBeforeStudy
                ? "Preparing Voice Audio..."
                : IsPreparedStudy ? "Finish Matching and Enter VR" : "Finish Assignment and Enter VR Study");
            editableSceneUi.SetText(
                "Assignment_Status",
                isPreparingVoiceAudioBeforeStudy ? preStudyVoiceStatus
                    : !canEnter ? GetAssignmentCompletionHint()
                    : IsPreparedStudy ? matchingSaveError
                    : preStudyVoiceStatus ?? string.Empty);
        }

        private void RefreshSceneUiStudy()
        {
            var timer = IsPreparedStudy
                ? InFormalStudy ? $"Formal Study · {FormatPhaseTime(FormalStudyRemaining)} left"
                    : FormalStudyEndPending ? FormalStudyEndMessage
                    : TryDescribeInitialStudy(out var title, out var body) ? $"{title} · {body}" : "VR Ready · Waiting for Start learning"
                : studyAwaitingParticipantStart
                ? "Target 10:00 | Waiting for participant to press Start learning"
                : $"Target 10:00 | Elapsed {FormatPhaseTime(GetStudyElapsedSeconds())} | Remaining {FormatPhaseTime(StudyPhaseTargetSeconds - GetStudyElapsedSeconds())}";
            editableSceneUi.SetText(
                "Study_Info",
                $"Participant: {participantId}\nStory source: {ResolveProviderLabel()}\nWord set: {activeWordSet?.displayName}\n" +
                $"Room: {RoomSpecCatalog.RoomName}\nViewed images: {viewedWords.Count}/{currentItems.Count}\n" +
                $"Snapshots: {memorizedWords.Count}/{currentItems.Count}\n{timer}");
            editableSceneUi.SetText("Study_VoiceStatus", voiceRouteStatus ?? string.Empty);
            editableSceneUi.SetText("Study_Story", currentStory?.fullStory ?? string.Empty);
            editableSceneUi.SetText("Study_ProgressHint", GetStudyProgressHint());
            editableSceneUi.SetInteractable("Study_Replay", !IsPreparedStudy && enableVoiceGuidance);
            editableSceneUi.SetInteractable("Study_Restart", !IsPreparedStudy && enableVoiceGuidance);
            editableSceneUi.SetInteractable("Study_Finish", !IsPreparedStudy && IsReadyForPostStudyShowcase());

            var selected = selectedStudyItem != null;
            editableSceneUi.SetVisible("Study_SelectedGroup", selected);
            if (!selected)
            {
                return;
            }

            editableSceneUi.SetText(
                "Study_SelectedInfo",
                $"{selectedStudyItem.word}\n{GetDisplayMeaningText(selectedStudyItem)}\nAnchor: {selectedStudyItem.anchorLabel}\n\n{selectedStudyItem.mnemonic}");
            editableSceneUi.SetRawImage("Study_WordImage", GetStudyWordImageTexture(selectedStudyItem));
            var hasSnapshot = memorySnapshots.ContainsKey(selectedStudyItem.word);
            editableSceneUi.SetRawImage("Study_Snapshot", hasSnapshot ? memorySnapshots[selectedStudyItem.word] : null);
            editableSceneUi.SetText("Study_CaptureLabel", hasSnapshot ? "Replace Scene Snapshot" : "Capture Scene Snapshot");
            editableSceneUi.SetInteractable("Study_Capture", !IsPreparedStudy && !isCapturingSnapshot);
            editableSceneUi.SetInteractable("Study_Pronounce", !IsPreparedStudy && CanPlayStudyWordPronunciation(selectedStudyItem));
        }

        private void RefreshSceneUiRecall()
        {
            var elapsed = Time.unscaledTime - postTestStartTime;
            editableSceneUi.SetText("Recall_Title", InPreparedSpatial ? GetPreparedDesktopTitle()
                : "Immediate Post-test | " + GetRecognitionTestDisplayName());
            editableSceneUi.SetText("Recall_Instructions", GetRecognitionTestInstructionText());
            editableSceneUi.SetText(
                "Recall_Timer",
                InPreparedSpatial ? string.Empty
                    : $"Target 05:00 | Elapsed {FormatPhaseTime(elapsed)} | Remaining {FormatPhaseTime(PreTestTargetSeconds - elapsed)}");
            var hasQuestion = recognitionQueue.Count > 0 && !string.IsNullOrWhiteSpace(currentRecognitionTargetWord);
            editableSceneUi.SetVisible("Recall_QuestionGroup", hasQuestion);
            editableSceneUi.SetVisible("Recall_EmptyGroup", !hasQuestion);
            if (!hasQuestion)
            {
                editableSceneUi.SetText("Recall_EmptyMessage", GetEmptyRecognitionBlockMessage());
                editableSceneUi.SetVisible("Recall_ContinueQuestionnaire", CanContinueFromEmptyRecognitionBlock());
                editableSceneUi.SetVisible("Recall_Back", !CanContinueFromEmptyRecognitionBlock());
                return;
            }

            editableSceneUi.SetText("Recall_Counter", $"Question {recognitionIndex + 1} / {recognitionQueue.Count}");
            editableSceneUi.SetText("Recall_Target", "Target Spanish Word: " + currentRecognitionTargetWord);
            var typed = activeRecognitionTestKind == RecognitionTestKind.WordMeaning;
            editableSceneUi.SetVisible("Recall_TypedGroup", typed);
            editableSceneUi.SetVisible("Recall_OptionsGroup", !typed);
            editableSceneUi.SetInputText("Recall_TypedAnswer", postTestAnswer);
            editableSceneUi.SetInteractable("Recall_SubmitTyped", !awaitingRecognitionAdvance);
            for (var i = 0; i < RequiredImagePromptCandidateCount; i++)
            {
                var available = !typed && i < recognitionOptions.Count;
                editableSceneUi.SetVisible($"Recall_Option_{i}", available);
                if (!available)
                {
                    continue;
                }

                var optionWord = recognitionOptions[i];
                editableSceneUi.SetRawImage(
                    $"Recall_OptionImage_{i}",
                    TryGetRecognitionOptionTexture(optionWord, out var optionTexture) ? optionTexture : null);
                editableSceneUi.SetText($"Recall_OptionLabel_{i}", GetRecognitionOptionCaption(optionWord));
                editableSceneUi.SetInteractable($"Recall_Option_{i}", !awaitingRecognitionAdvance && !isCapturingSnapshot);
            }
            editableSceneUi.SetVisible("Recall_FeedbackGroup", !string.IsNullOrWhiteSpace(recognitionFeedback));
            editableSceneUi.SetText("Recall_Feedback", recognitionFeedback ?? string.Empty);
            editableSceneUi.SetVisible("Recall_Next", awaitingRecognitionAdvance);
            editableSceneUi.SetText("Recall_NextLabel", GetRecognitionAdvanceButtonText());
            editableSceneUi.SetVisible("Recall_Back", !InPreparedSpatial && !awaitingRecognitionAdvance);
        }

        private void RefreshSceneUiQuestionnaire()
        {
            editableSceneUi.SetText(
                "Questionnaire_Timer",
                "Target 05:00 | Elapsed " + FormatPhaseTime(Time.unscaledTime - questionnaireStartTime));
            SetQuestionnaireSlider("Questionnaire_Mental", "Questionnaire_MentalValue", questionnaire.mentalDemand);
            SetQuestionnaireSlider("Questionnaire_Physical", "Questionnaire_PhysicalValue", questionnaire.physicalDemand);
            SetQuestionnaireSlider("Questionnaire_Temporal", "Questionnaire_TemporalValue", questionnaire.temporalDemand);
            SetQuestionnaireSlider("Questionnaire_Performance", "Questionnaire_PerformanceValue", questionnaire.performance);
            SetQuestionnaireSlider("Questionnaire_Effort", "Questionnaire_EffortValue", questionnaire.effort);
            SetQuestionnaireSlider("Questionnaire_Frustration", "Questionnaire_FrustrationValue", questionnaire.frustration);
            SetQuestionnaireSlider("Questionnaire_Vividness", "Questionnaire_VividnessValue", questionnaire.vividness);
            SetQuestionnaireSlider("Questionnaire_Helpfulness", "Questionnaire_HelpfulnessValue", questionnaire.helpfulness);
            SetQuestionnaireSlider("Questionnaire_Trust", "Questionnaire_TrustValue", questionnaire.trust);
            editableSceneUi.SetInputText("Questionnaire_Notes", questionnaire.notes);
        }

        private void SetQuestionnaireSlider(string sliderName, string valueName, int value)
        {
            editableSceneUi.SetSliderValue(sliderName, value);
            editableSceneUi.SetText(valueName, value.ToString());
        }

        private void RefreshSceneUiResult()
        {
            var spatialCorrect = CountSnapshotResponses(FinalSpatialAnchorPhaseId, true);
            var spatialTotal = CountSnapshotResponses(FinalSpatialAnchorPhaseId, null);
            var wordImageCorrect = CountSnapshotResponses(FinalWordImagePhaseId, true);
            var wordImageTotal = CountSnapshotResponses(FinalWordImagePhaseId, null);
            var wordMeaningCorrect = CountSnapshotResponses(FinalWordMeaningPhaseId, true);
            var wordMeaningTotal = CountSnapshotResponses(FinalWordMeaningPhaseId, null);
            editableSceneUi.SetText(
                "Result_Summary",
                $"Participant: {participantId}\nStory source: {ResolveProviderLabel()}\nRoom: {RoomSpecCatalog.RoomName}\n" +
                $"Study duration: {studyDurationSeconds:F1}s\nPre-test candidates screened: {preTestScreenedWordCount}\n" +
                $"Snapshots: {memorizedWords.Count}/{currentItems.Count}\nSpatial anchor: {spatialCorrect}/{spatialTotal}\n" +
                $"Word image: {wordImageCorrect}/{wordImageTotal}\nSpanish post-test: {wordMeaningCorrect}/{wordMeaningTotal}\n" +
                $"Immediate total: {spatialCorrect + wordImageCorrect + wordMeaningCorrect}/{spatialTotal + wordImageTotal + wordMeaningTotal}");
            editableSceneUi.SetText(
                "Result_Exports",
                $"JSON\n{lastJsonExportPath}\n\nCSV\n{lastCsvExportPath}\n\n{exportMessage}");
            var items = new StringBuilder();
            for (var i = 0; i < currentItems.Count; i++)
            {
                var item = currentItems[i];
                items.Append(i + 1).Append(". ").Append(item.word).Append(" @ ").AppendLine(item.anchorLabel);
                items.AppendLine(item.mnemonic);
                items.AppendLine();
            }
            editableSceneUi.SetText("Result_Items", items.ToString());
        }

        private void RefreshSceneUiOverlays()
        {
            SetCanvasGroup("Overlay_Flash", flashOverlayAlpha, flashOverlayAlpha > 0.001f);
            SetCanvasGroup("Overlay_Teleport", teleportOverlayAlpha, teleportOverlayAlpha > 0.001f);

            // These pages already contain persistent instructions and inline readiness
            // feedback. The floating legacy card would overlap the page heading.
            var contextAlpha = stage == ExperimentStage.RoomBuilder ||
                               stage == ExperimentStage.StoryAuthoring ||
                               stage == ExperimentStage.StoryReview ||
                               stage == ExperimentStage.Generation
                ? 0f
                : GetContextInstructionAlpha();
            SetCanvasGroup("Overlay_Context", contextAlpha, contextAlpha > 0.001f);
            editableSceneUi.SetText("Overlay_ContextTitle", contextInstructionTitle);
            editableSceneUi.SetText("Overlay_ContextBody", contextInstructionBody);

            var showSubtitle = stage == ExperimentStage.Study && ShouldKeepVoiceSubtitleVisible();
            editableSceneUi.SetVisible("Overlay_Subtitle", showSubtitle);
            editableSceneUi.SetText("Overlay_SubtitleText", currentVoiceSubtitle);
            editableSceneUi.SetVisible("Overlay_SubtitleAdvance", showSubtitle && ShouldShowStoryAdvanceButton());

            var showWordImage = stage == ExperimentStage.Study && ConditionUsesStoryNarration() && selectedStudyItem != null && !allPhotoShowcaseActive;
            var wordTexture = showWordImage ? GetStudyWordImageTexture(selectedStudyItem) : null;
            editableSceneUi.SetVisible("Overlay_WordImage", wordTexture != null);
            editableSceneUi.SetRawImage("Overlay_WordImageTexture", wordTexture);
            editableSceneUi.SetText(
                "Overlay_WordImageLabel",
                selectedStudyItem == null ? string.Empty : $"{selectedStudyItem.word}\n{selectedStudyItem.meaning}");
        }

        private void SetCanvasGroup(string objectName, float alpha, bool visible)
        {
            editableSceneUi.SetVisible(objectName, visible);
            var group = editableSceneUi.Get<CanvasGroup>(objectName);
            if (group != null)
            {
                group.alpha = Mathf.Clamp01(alpha);
                group.blocksRaycasts = visible;
            }
        }

        private void OpenResearchSettings()
        {
            showLegacySetupUi = true;
            setupScroll = Vector2.zero;
            editableSceneUi?.SetInterfaceVisible(false);
        }

        private void SwitchToLegacyUi()
        {
            useEditableSceneUi = false;
            showLegacySetupUi = true;
            editableSceneUi?.SetInterfaceVisible(false);
            statusMessage = "Legacy code-drawn UI enabled. Re-enable 'Use Editable Scene UI' in the controller Inspector to return.";
        }

        private void ToggleSceneUiRoomOptions()
        {
            showRoomBuilderOptions = !showRoomBuilderOptions;
        }

        private void ResetSceneUiRoomShapeToBuildArea()
        {
            PushGridRoomUndo();
            CreateEmptyGridRoomForSelfBuildArea();
            ApplyGridRoomLayoutToCurrentRoom(true);
            gridEditorStatus = "Reset the floor to the current physical build area.";
        }

        private void ResetSceneUiRoomShapeToLShape()
        {
            PushGridRoomUndo();
            CreateDefaultLShapeGridRoom();
            ApplyGridRoomLayoutToCurrentRoom(true);
            gridEditorStatus = "Started with a clear L-shaped room.";
        }

        private void SaveSceneUiRoomWithParticipantId()
        {
            roomArchiveName = BuildDefaultRoomArchiveName(participantId);
            roomArchiveNameParticipantId = participantId ?? string.Empty;
            SaveGridRoomLayout();
        }

        private void SelectGridFurnitureDefinitionFromSceneUi(int index)
        {
            if (index < 0 || index >= GridFurnitureDefinitions.Length || IsGridFurnitureDefinitionAlreadyPlaced(GridFurnitureDefinitions[index].id))
            {
                return;
            }

            if (movingGridFurnitureInstanceIndex >= 0)
            {
                CancelGridFurnitureMove("Move cancelled.");
            }
            selectedGridFurnitureInstanceIndex = -1;
            selectedBuilderAnchorIndex = -1;
            gridEditorMode = GridEditorMode.Furniture;
            selectedGridFurnitureDefinitionIndex = index;
            gridGhostRotation = 0;
            gridEditorStatus = $"{GridFurnitureDefinitions[index].displayName} selected. Choose a green spot in the room.";
            UpdateGridFurniturePreview(true);
        }

        private void ToggleSelectedGridFurnitureMove()
        {
            if (movingGridFurnitureInstanceIndex == selectedGridFurnitureInstanceIndex)
            {
                CancelGridFurnitureMove("Move cancelled.");
            }
            else
            {
                BeginMoveSelectedGridFurniture();
            }
        }

        private void CompleteSceneUiRoomFamiliarization()
        {
            if (stage != ExperimentStage.RoomFamiliarization || !RoomExposureTimeComplete()) return;
            CompleteExposureRecord(roomExposureTiming, roomPhaseStartTime);
            roomPhaseDurationSeconds = (roomBuildingExposureTiming?.actualSeconds ?? 0f) + roomExposureTiming.actualSeconds;
            LogInteraction(ConditionUsesSelfRoom() ? "self_room_familiarization_completed" : "default_room_familiarization_completed",
                string.Empty, string.Empty, $"Exploration {roomExposureTiming.actualSeconds:F1}s; total room phase {roomPhaseDurationSeconds:F1}s.");
            BeginPreTest();
        }



        private void ReturnFromGenerationToSetup()
        {
            StopAllCoroutines();
            isGenerating = false;
            isPreparingImageCuesBeforeStudy = false;
            preStudyImageCueCoroutine = null;
            generatingImageCueWords.Clear();
            regeneratingMnemonicWords.Clear();
            stage = ExperimentStage.Setup;
            statusMessage = "Returned to setup.";
            generationError = string.Empty;
        }



        private void AssignSceneUiWordToSelectedFurniture(int index)
        {
            if (selectedStudyItem != null && index >= 0 && index < currentItems.Count)
            {
                AssignWordToSelectedFurniture(currentItems[index]);
            }
        }

        private void LeaveFurnitureAssignmentFromSceneUi()
        {
            if (isPreparingVoiceAudioBeforeStudy)
            {
                CancelPreStudyVoiceAudioPreparation();
            }
            if (isGenerating)
            {
                CancelMnemonicGeneration();
            }
            ClearStudyRoom();
            stage = ExperimentStage.Setup;
            selectedStudyItem = null;
            MoveCameraToOverview();
        }

        private void CaptureSelectedStudyItemFromSceneUi()
        {
            if (selectedStudyItem != null && !isCapturingSnapshot)
            {
                StartCoroutine(CaptureMemorySnapshotRoutine(selectedStudyItem));
            }
        }

        private void LeaveStudyToSetupFromSceneUi()
        {
            ClearStudyRoom();
            stage = ExperimentStage.Setup;
            statusMessage = "Returned to setup.";
            selectedStudyItem = null;
            MoveCameraToOverview();
        }

        private void SubmitSceneUiRecognitionOption(int index)
        {
            if (!awaitingRecognitionAdvance && index >= 0 && index < recognitionOptions.Count)
            {
                SubmitRecognitionChoice(recognitionOptions[index]);
            }
        }

        private void ContinueEmptyRecallToQuestionnaireFromSceneUi()
        {
            if (!CanContinueFromEmptyRecognitionBlock())
            {
                return;
            }
            finalTestCompleted = true;
            stage = ExperimentStage.Questionnaire;
            statusMessage = "Final test block skipped as not applicable. Questionnaire is ready.";
        }

        private void ReturnToStudyFromSceneUi()
        {
            stage = ExperimentStage.Study;
            ResetCameraForStudy();
            SetupVrStudyRuntime();
        }

        private void FinishQuestionnaireFromSceneUi()
        {
            questionnaireDurationSeconds = Mathf.Max(0f, Time.unscaledTime - questionnaireStartTime);
            FinalizeAndExport();
        }

        private void ReturnToSetupFromSceneUi()
        {
            stage = ExperimentStage.Setup;
            statusMessage = "Returned to setup.";
            MoveCameraToOverview();
        }
    }
}
