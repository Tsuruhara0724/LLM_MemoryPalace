using UnityEngine;

namespace MemPalaceLLM
{
    public sealed partial class MemoryPalaceExperimentController
    {
        private ExposureTimingData roomExposureTiming;
        private ExposureTimingData storyExposureTiming;
        private ExposureTimingData studyExposureTiming;
        private const float StudyExposureMaximumSeconds = 12f * 60f;

        // For testing, skip the exposure timing and allow immediate completion of the room and story phases.
        private const bool SkipExposureForTesting = true;

        private float llmGenerationStartTime;
        private float llmGenerationDurationSeconds;

        private void StartRoomExposure(string activity)
        {
            roomPhaseStartTime = Time.unscaledTime;
            roomPhaseDurationSeconds = 0f;
            roomExposureTiming = new ExposureTimingData { activity = activity, targetSeconds = RoomPhaseTargetSeconds };
        }

        private void StartStoryExposure(string activity)
        {
            storyAuthoringStartTime = Time.unscaledTime;
            storyAuthoringDurationSeconds = 0f;
            storyExposureTiming = new ExposureTimingData { activity = activity, targetSeconds = StoryPhaseTargetSeconds };
        }

        private static float ExposureElapsed(float startedAt) => Mathf.Max(0f, Time.unscaledTime - startedAt);
        private bool RoomExposureTimeComplete() =>
            SkipExposureForTesting || (roomExposureTiming != null &&
            ExposureElapsed(roomPhaseStartTime) >= roomExposureTiming.targetSeconds);

        private bool StoryExposureTimeComplete() =>
            SkipExposureForTesting || (storyExposureTiming != null &&
            ExposureElapsed(storyAuthoringStartTime) >= storyExposureTiming.targetSeconds);

        private bool CanFinishRoomExposure() =>
            !(playSessionActive && ConditionUsesSelfRoom()) || RoomExposureTimeComplete();

        private bool StudyExposureTimeComplete() =>
            SkipExposureForTesting || studyExposureTiming == null ||
            studyExposureTiming.completed ||
            GetStudyElapsedSeconds() >= studyExposureTiming.targetSeconds;

        // Apply the same deadline to each pair. Only incomplete work is allowed to continue;
        // after a missed deadline the participant explicitly finishes when ready.
        private void UpdatePreparationExposure()
        {
            if (physicalLearningSuspended && UsesFixedPhysicalRoom) return;
            if (SkipExposureForTesting) return;

            if ((stage == ExperimentStage.RoomBuilder || stage == ExperimentStage.RoomFamiliarization) && roomExposureTiming != null)
            {
                UpdateExposureRecord(roomExposureTiming, roomPhaseStartTime);
                roomPhaseDurationSeconds = roomExposureTiming.actualSeconds;
                if (!roomExposureTiming.deadlineReached && RoomExposureTimeComplete())
                {
                    var ready = stage == ExperimentStage.RoomFamiliarization ||
                        (HasMinimumGridFurnitureTypes(out _) && TryValidateSelfRoomBuildArea(out _));
                    ReachExposureDeadline(roomExposureTiming, ready);
                    if (ready)
                    {
                        if (stage == ExperimentStage.RoomFamiliarization) CompleteSceneUiRoomFamiliarization();
                        else
                        {
                            CompleteRoomBuilding();
                            if (stage == ExperimentStage.RoomBuilder)
                                roomExposureTiming.deviationReason = "room_save_failed_at_deadline";
                        }
                    }
                }
            }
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
            if (stage == ExperimentStage.Study && !studyAwaitingParticipantStart && studyExposureTiming != null && !studyExposureTiming.completed)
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
                timing.deviationReason = timing.activity == "vr_learning"
                    ? "participant_transition_delay" : "deadline_processing_delay";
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
            return elapsed < timing.targetSeconds
                ? $"Required {FormatPhaseTime(timing.targetSeconds)} | Elapsed {FormatPhaseTime(elapsed)} | Remaining {FormatPhaseTime(timing.targetSeconds - elapsed)}"
                : $"Required {FormatPhaseTime(timing.targetSeconds)} | Elapsed {FormatPhaseTime(elapsed)} | Overtime +{FormatPhaseTime(elapsed - timing.targetSeconds)}";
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
