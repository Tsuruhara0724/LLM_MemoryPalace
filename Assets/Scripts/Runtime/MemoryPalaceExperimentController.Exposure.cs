using UnityEngine;

namespace MemPalaceLLM
{
    public sealed partial class MemoryPalaceExperimentController
    {
        private ExposureTimingData roomExposureTiming;
        private ExposureTimingData roomBuildingExposureTiming;
        private ExposureTimingData furnitureAssignmentExposureTiming;
        private const float RoomExplorationSeconds = 2f * 60f;
        [SerializeField, Tooltip("Temporarily skip PC room exploration in both room conditions. Disable to restore the fixed two-minute exploration.")]
        private bool skipRoomExploration = true;
        private bool preparationOvertimeReminderPending;
        private GameObject preparationOvertimePopup;
        private ExposureTimingData storyExposureTiming;
        private ExposureTimingData studyExposureTiming;
        private const float StudyExposureMaximumSeconds = 12f * 60f;

        // Story/VR testing bypass. Room building/exploration always follows the participant protocol.
        private const bool SkipExposureForTesting = true;

        private float llmGenerationStartTime;
        private float llmGenerationDurationSeconds;

        private void StartRoomExposure(string activity)
        {
            roomPhaseStartTime = Time.unscaledTime;
            roomPhaseDurationSeconds = roomBuildingExposureTiming?.actualSeconds ?? 0f;
            roomExposureTiming = new ExposureTimingData { activity = activity,
                targetSeconds = activity == "self_room_building" ? RoomPhaseTargetSeconds : RoomExplorationSeconds };
        }

        private void StartStoryExposure(string activity)
        {
            storyAuthoringStartTime = Time.unscaledTime;
            storyAuthoringDurationSeconds = 0f;
            storyExposureTiming = new ExposureTimingData { activity = activity, targetSeconds = StoryPhaseTargetSeconds };
        }

        private static float ExposureElapsed(float startedAt) => Mathf.Max(0f, Time.unscaledTime - startedAt);
        private bool RoomExposureTimeComplete() =>
            roomExposureTiming != null &&
            ExposureElapsed(roomPhaseStartTime) >= roomExposureTiming.targetSeconds;

        private bool StoryExposureTimeComplete() =>
            SkipExposureForTesting || (storyExposureTiming != null &&
            ExposureElapsed(storyAuthoringStartTime) >= storyExposureTiming.targetSeconds);

        // Ten minutes is a soft building limit, not a minimum or an automatic completion.
        private bool CanFinishRoomExposure() => !preparationOvertimeReminderPending;

        private bool StudyExposureTimeComplete() =>
            SkipExposureForTesting || studyExposureTiming == null ||
            studyExposureTiming.completed ||
            GetStudyElapsedSeconds() >= studyExposureTiming.targetSeconds;

        private void UpdatePreparationExposure()
        {
            if (physicalLearningSuspended && UsesFixedPhysicalRoom) return;

            if ((stage == ExperimentStage.RoomBuilder || stage == ExperimentStage.RoomFamiliarization) && roomExposureTiming != null)
            {
                UpdateExposureRecord(roomExposureTiming, roomPhaseStartTime);
                roomPhaseDurationSeconds = (roomBuildingExposureTiming?.actualSeconds ?? 0f) + roomExposureTiming.actualSeconds;
                if (!roomExposureTiming.deadlineReached && RoomExposureTimeComplete())
                {
                    var ready = stage == ExperimentStage.RoomFamiliarization ||
                        (HasMinimumGridFurnitureTypes(out _) && TryValidateSelfRoomBuildArea(out _));
                    ReachExposureDeadline(roomExposureTiming, ready);
                    if (stage == ExperimentStage.RoomFamiliarization)
                        CompleteSceneUiRoomFamiliarization();
                    else
                    {
                        roomExposureTiming.deviationReason = "building_overtime";
                        statusMessage = "The 10-minute building limit has been reached. Finish your room when ready; overtime is recorded.";
                        ShowRoomBuildOvertimeReminder();
                    }
                }
            }
            if (stage == ExperimentStage.SelfAuthoring && furnitureAssignmentExposureTiming != null && !furnitureAssignmentExposureTiming.completed)
            {
                UpdateExposureRecord(furnitureAssignmentExposureTiming, selfChoiceStartTime);
                selfChoiceDurationSeconds = furnitureAssignmentExposureTiming.actualSeconds;
                if (!furnitureAssignmentExposureTiming.deadlineReached && selfChoiceDurationSeconds >= FurnitureAssignmentTargetSeconds)
                {
                    var ready = AllSelfChoiceAssignmentsComplete();
                    ReachExposureDeadline(furnitureAssignmentExposureTiming, ready);
                    if (!ready)
                    {
                        furnitureAssignmentExposureTiming.deviationReason = "matching_overtime";
                        statusMessage = "The 3-minute matching limit has been reached. Finish the remaining matches; extra time is recorded.";
                        LogInteraction("furniture_assignment_overtime_reminder", string.Empty, string.Empty,
                            $"Assigned {CountSelfChoiceAssignments()}/{currentItems.Count}; overtime is recorded.");
                        ShowPreparationOvertimeReminder("3-minute matching limit reached\n\nSome words are not matched yet.\nContinue matching when ready; extra time is being recorded.");
                    }
                }
            }
            if (SkipExposureForTesting) return;
            if ((stage == ExperimentStage.StoryAuthoring || stage == ExperimentStage.StoryReview) && storyExposureTiming != null)
            {
                UpdateExposureRecord(storyExposureTiming, storyAuthoringStartTime);
                storyAuthoringDurationSeconds = storyExposureTiming.actualSeconds;
                if (!storyExposureTiming.deadlineReached && StoryExposureTimeComplete())
                {
                    var ready = stage == ExperimentStage.StoryReview || AreParticipantStorySegmentsComplete();
                    ReachExposureDeadline(storyExposureTiming, ready);
                    if (ready) CompleteStoryExposure();
                }
            }
            if (!IsPreparedStudy && stage == ExperimentStage.Study && !studyAwaitingParticipantStart &&
                studyExposureTiming != null && !studyExposureTiming.completed)
            {
                UpdateExposureRecord(studyExposureTiming, studyStartTime);
                if (!studyExposureTiming.deadlineReached && StudyExposureTimeComplete())
                    ReachExposureDeadline(studyExposureTiming, IsVrReviewPhaseActive() && AreAllCurrentSnapshotsSaved());
                if (studyExposureTiming.actualSeconds >= StudyExposureMaximumSeconds)
                {
                    studyExposureTiming.maximumReached = true;
                    studyExposureTiming.incompleteAtMaximum = !IsVrReviewPhaseActive() || !AreAllCurrentSnapshotsSaved();
                    studyExposureTiming.deviationReason = studyExposureTiming.incompleteAtMaximum
                        ? "study_maximum_reached_incomplete" : "study_maximum_reached";
                    studyExposureTiming.unavailableSpatialWords.Clear();
                    if (currentItems != null)
                        foreach (var item in currentItems)
                            if (item != null && !HasRecognitionOption(RecognitionTestKind.SpatialAnchor, item.word))
                                studyExposureTiming.unavailableSpatialWords.Add(item.word);
                    LogInteraction("study_exposure_maximum", string.Empty, string.Empty,
                        $"12-minute limit; actual={studyExposureTiming.actualSeconds:F3}s; " +
                        $"routeComplete={IsVrReviewPhaseActive()}; snapshots={GetSavedSnapshotCount()}/{currentItems?.Count ?? 0}.");
                    BeginSnapshotTest(true);
                }
            }
        }

        private void ShowRoomBuildOvertimeReminder()
        {
            LogInteraction("room_building_overtime_reminder", string.Empty, string.Empty, statusMessage);
            ShowPreparationOvertimeReminder("10-minute building limit reached\n\nYou may continue building until your room is ready.\nExtra time is being recorded.");
        }

        private void ShowPreparationOvertimeReminder(string message)
        {
            preparationOvertimeReminderPending = true;
            if (!Application.isPlaying) return;
            if (preparationOvertimePopup == null)
            {
                // Reuse the existing overlay canvas/text/button builders; no scene or prefab rebake.
                var canvas = CreateVignetteCanvas("PreparationOvertimeReminder", false);
                preparationOvertimePopup = canvas.gameObject;
                canvas.transform.SetParent(transform, false);
                canvas.sortingOrder = 30000;
                canvas.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0.035f, 0.05f, 0.07f, 0.96f);
                VignetteText(canvas.transform, string.Empty,
                    32, new Vector2(0f, 55f), new Vector2(1000f, 260f));
                VignetteMenuButton(canvas.transform, "Continue", new Vector2(0f, -140f), DismissPreparationOvertimeReminder);
            }
            preparationOvertimePopup.GetComponentInChildren<UnityEngine.UI.Text>(true).text = message;
            preparationOvertimePopup.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private float GetFurnitureAssignmentElapsedSeconds() => furnitureAssignmentExposureTiming?.completed == true
            ? furnitureAssignmentExposureTiming.actualSeconds : ExposureElapsed(selfChoiceStartTime);

        private void DismissPreparationOvertimeReminder()
        {
            preparationOvertimeReminderPending = false;
            if (preparationOvertimePopup != null) preparationOvertimePopup.SetActive(false);
        }

        private void ReachExposureDeadline(ExposureTimingData timing, bool ready)
        {
            timing.deadlineReached = true;
            timing.incompleteAtDeadline = !ready;
            if (!ready)
            {
                timing.deviationReason = "requirements_incomplete_at_deadline";
                statusMessage = "Required time reached. Finish the remaining work, then continue. Extra time is recorded.";
            }
            LogInteraction("exposure_deadline", string.Empty, string.Empty,
                $"{timing.activity}; ready={ready}; actual={timing.actualSeconds:F3}s; target={timing.targetSeconds:F0}s.");
        }

        private static void UpdateExposureRecord(ExposureTimingData timing, float startedAt)
        {
            if (timing == null || timing.completed) return;
            timing.actualSeconds = ExposureElapsed(startedAt);
            timing.overtimeSeconds = Mathf.Max(0f, timing.actualSeconds - timing.targetSeconds);
        }

        private void CompleteExposureRecord(ExposureTimingData timing, float startedAt)
        {
            if (timing == null || timing.completed) return;
            UpdateExposureRecord(timing, startedAt);
            timing.completed = true;
            timing.deadlineReached = timing.actualSeconds >= timing.targetSeconds;
            if (string.IsNullOrEmpty(timing.deviationReason) && timing.overtimeSeconds > 1f)
                timing.deviationReason = timing.activity == "self_room_building" ? "building_overtime"
                    : timing.activity == "furniture_assignment" ? "matching_overtime"
                    : timing.activity == "vr_learning" ? "participant_transition_delay" : "deadline_processing_delay";
            LogInteraction("exposure_completed", string.Empty, string.Empty,
                $"{timing.activity}; actual={timing.actualSeconds:F3}s; target={timing.targetSeconds:F0}s; " +
                $"overtime={timing.overtimeSeconds:F3}s; incompleteAtDeadline={timing.incompleteAtDeadline}; {timing.deviationReason}");
        }

        // JsonUtility can instantiate missing nested objects with zero-valued fields.
        // A zero target therefore means a legacy package with no exposure record.
        private static ExposureTimingData CopyExposureTiming(ExposureTimingData timing) => timing == null || timing.targetSeconds <= 0f ? null :
            JsonUtility.FromJson<ExposureTimingData>(JsonUtility.ToJson(timing));

        private static void AppendCsvExposureTiming(System.Text.StringBuilder builder, ExposureTimingData timing)
        {
            if (timing == null) { builder.Append(",,,,,,"); return; }
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            builder.Append(timing.targetSeconds.ToString("F3", culture)).Append(',')
                .Append(timing.actualSeconds.ToString("F3", culture)).Append(',')
                .Append(timing.overtimeSeconds.ToString("F3", culture)).Append(',')
                .Append(timing.incompleteAtDeadline ? "1" : "0").Append(',')
                .Append(QuoteCsv(timing.deviationReason)).Append(',')
                .Append(timing.completed ? "1" : "0").Append(',');
        }

        private string ExposureTimerText(ExposureTimingData timing, float startedAt)
        {
            if (timing == null) return string.Empty;
            var elapsed = timing.completed ? timing.actualSeconds : ExposureElapsed(startedAt);
            var targetLabel = timing.activity == "self_room_building" ? "Building limit"
                : timing.activity == "furniture_assignment" ? "Matching limit" : "Required";
            return elapsed < timing.targetSeconds
                ? $"{targetLabel} {FormatPhaseTime(timing.targetSeconds)} | Elapsed {FormatPhaseTime(elapsed)} | Remaining {FormatPhaseTime(timing.targetSeconds - elapsed)}"
                : $"{targetLabel} {FormatPhaseTime(timing.targetSeconds)} | Elapsed {FormatPhaseTime(elapsed)} | Overtime +{FormatPhaseTime(elapsed - timing.targetSeconds)}";
        }

        /// <summary>"Remaining 08:22" or "Overtime +01:23", for places too small for ExposureTimerText.</summary>
        private string CompactExposureTimerText(ExposureTimingData timing, float startedAt)
        {
            if (timing == null) return string.Empty;
            var elapsed = timing.completed ? timing.actualSeconds : ExposureElapsed(startedAt);
            return elapsed < timing.targetSeconds
                ? $"Remaining {FormatPhaseTime(timing.targetSeconds - elapsed)}"
                : $"Overtime +{FormatPhaseTime(elapsed - timing.targetSeconds)}";
        }

        private void BeginLlmStoryReview()
        {
            llmGenerationDurationSeconds = ExposureElapsed(llmGenerationStartTime);
            StartStoryExposure("llm_story_reading");
            stage = ExperimentStage.StoryReview;
            authoringScroll = Vector2.zero;
            statusMessage = "Read each independent story for 10 minutes. Furniture assignment starts when the reading time ends.";
            LogInteraction("llm_story_review_started", string.Empty, string.Empty,
                $"{currentItems.Count} stories; generation wait {llmGenerationDurationSeconds:F3}s excluded from exposure.");
        }

        private void CompleteStoryExposure()
        {
            if (!StoryExposureTimeComplete()) return;
            if (stage == ExperimentStage.StoryAuthoring) FinalizeParticipantStory();
            else if (stage == ExperimentStage.StoryReview)
            {
                CompleteExposureRecord(storyExposureTiming, storyAuthoringStartTime);
                storyAuthoringDurationSeconds = storyExposureTiming.actualSeconds;
                BeginFurnitureAssignmentFlow();
            }
        }

        private void DrawLlmStoryReviewView()
        {
            var rect = new Rect(18f, ContentTop, Screen.width - 36f, ContentHeight);
            GUI.Box(rect, GUIContent.none, panelStyle);
            RegisterGuiRect(rect);
            GUILayout.BeginArea(rect);
            authoringScroll = GUILayout.BeginScrollView(authoringScroll);
            GUILayout.Label("Read one independent story per word", titleStyle);
            GUILayout.Label("Read all stories during the 10-minute period. Furniture assignment starts automatically when time ends.", guideStyle);
            GUILayout.Label(ExposureTimerText(storyExposureTiming, storyAuthoringStartTime), mutedStyle);
            foreach (var item in currentStory.orderedItems)
            {
                GUILayout.BeginVertical(sectionStyle);
                GUILayout.Label(item.meaning, smallTitleStyle);
                GUILayout.Label(item.storySegment, guideStyle);
                GUILayout.EndVertical();
            }
            GUI.enabled = StoryExposureTimeComplete();
            if (GUILayout.Button("Continue: Assign Words To Furniture", buttonStyle)) CompleteStoryExposure();
            GUI.enabled = true;
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
