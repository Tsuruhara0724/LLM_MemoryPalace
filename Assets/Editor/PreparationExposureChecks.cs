using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MemPalaceLLM.Editor
{
    public static class PreparationExposureChecks
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int checks;

        [MenuItem("Tools/Memory Palace/Check Preparation Exposure")]
        public static void Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Run outside Play Mode.");
            checks = 0;
            var root = new GameObject("Exposure contract check") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var c = root.AddComponent<MemoryPalaceExperimentController>();
                Set(c, "condition", ExperimentCondition.SelfRoomSelfStory);
                Set(c, "playSessionActive", true);
                Set(c, "stage", ExperimentStage.RoomBuilder);
                Call(c, "StartRoomExposure", "self_room_building");
                Set(c, "roomPhaseStartTime", Time.unscaledTime - 599f);
                Expect(!(bool)Call(c, "CanFinishRoomExposure"), "A completed room still cannot skip the final second.");
                Call(c, "CompleteRoomBuilding");
                Expect((ExperimentStage)Get(c, "stage") == ExperimentStage.RoomBuilder, "Direct room completion cannot bypass the timer or save early.");
                Set(c, "stage", ExperimentStage.RoomFamiliarization);
                Call(c, "CompleteSceneUiRoomFamiliarization");
                Expect((ExperimentStage)Get(c, "stage") == ExperimentStage.RoomFamiliarization, "Prepared-room exploration cannot finish early either.");
                Set(c, "roomPhaseStartTime", Time.unscaledTime - 600f);
                Expect((bool)Call(c, "RoomExposureTimeComplete"), "The exact ten-minute boundary unlocks the room phase.");
                Set(c, "playSessionActive", false);
                Set(c, "roomPhaseStartTime", Time.unscaledTime);
                Expect((bool)Call(c, "CanFinishRoomExposure"), "Standalone room editing is not subjected to participant timing.");

                Set(c, "activeWordSet", new WordSetDefinition { words = new List<WordEntry> {
                    new WordEntry { word = "pájaro", meaning = "bird" }
                }});
                Set(c, "stage", ExperimentStage.StoryAuthoring);
                Call(c, "StartStoryExposure", "self_story_writing");
                Call(c, "SetParticipantWordStory", 0, "A bird taps loudly on your window until you wake.");
                Set(c, "storyAuthoringStartTime", Time.unscaledTime - 599f);
                Call(c, "FinalizeParticipantStory");
                Expect((ExperimentStage)Get(c, "stage") == ExperimentStage.StoryAuthoring, "Valid writing cannot finish before ten minutes.");
                Expect(!(bool)Call(c, "IsStoryReadyForStudy"), "Material readiness cannot bypass exposure for VR/package entry.");
                Call(c, "BeginFurnitureAssignmentFlow");
                Expect((ExperimentStage)Get(c, "stage") == ExperimentStage.StoryAuthoring, "Direct assignment entry cannot bypass exposure.");

                Call(c, "SetParticipantWordStory", 0, "A bird.");
                Set(c, "storyAuthoringStartTime", Time.unscaledTime - 600f);
                Call(c, "UpdatePreparationExposure");
                var timing = (ExposureTimingData)Get(c, "storyExposureTiming");
                Expect(timing.incompleteAtDeadline && !timing.completed && timing.deadlineReached,
                    "Invalid writing at the deadline stays editable and records the missed requirement.");
                Call(c, "SetParticipantWordStory", 0, "A bird taps loudly on your window until you wake.");
                Set(c, "storyAuthoringStartTime", Time.unscaledTime - 637f);
                Call(c, "UpdatePreparationExposure");
                Expect((ExperimentStage)Get(c, "stage") == ExperimentStage.StoryAuthoring &&
                    (bool)Call(c, "AreParticipantStorySegmentsComplete"), "Overtime writing can be corrected without interrupting the participant before explicit completion.");
                Expect(Mathf.Abs(timing.overtimeSeconds - 37f) < 0.02f && timing.deviationReason == "requirements_incomplete_at_deadline",
                    "Actual extra exposure and its reason survive corrections.");
                Call(c, "CompleteExposureRecord", timing, Time.unscaledTime - 637f);
                Call(c, "UpdateExposureRecord", timing, Time.unscaledTime - 1000f);
                Expect(timing.completed && Mathf.Abs(timing.actualSeconds - 637f) < 0.02f, "A completed phase's duration never keeps growing.");

                Set(c, "condition", ExperimentCondition.SelfRoomLlmStory);
                Set(c, "stage", ExperimentStage.StoryReview);
                Set(c, "llmGenerationDurationSeconds", 90f);
                Call(c, "StartStoryExposure", "llm_story_reading");
                Call(c, "CompleteStoryExposure");
                Expect((ExperimentStage)Get(c, "stage") == ExperimentStage.StoryReview && !(bool)Call(c, "StoryExposureTimeComplete"),
                    "Ninety seconds of model waiting do not shorten the reading period.");
                var reading = (ExposureTimingData)Get(c, "storyExposureTiming");
                Expect(reading.targetSeconds == timing.targetSeconds && reading.targetSeconds == 600f,
                    "Self writing and generated-story reading share the same target.");

                Set(c, "stage", ExperimentStage.Study);
                Set(c, "studyAwaitingParticipantStart", false);
                Set(c, "studyExposureTiming", new ExposureTimingData { activity = "vr_learning", targetSeconds = 600f, maximumSeconds = 720f });
                Set(c, "studyStartTime", Time.unscaledTime - 599f);
                Expect(!(bool)Call(c, "StudyExposureTimeComplete"), "VR learning cannot finish early.");
                Call(c, "BeginSnapshotTest", true);
                Expect((ExperimentStage)Get(c, "stage") == ExperimentStage.Study, "Direct test entry respects VR minimum exposure.");
                Set(c, "studyStartTime", Time.unscaledTime - 600f);
                Expect((bool)Call(c, "StudyExposureTimeComplete"), "VR may finish after ten minutes when normal tasks are complete.");
                var study = (ExposureTimingData)Get(c, "studyExposureTiming");
                Expect(study.maximumSeconds == 720f, "VR maximum is twelve minutes, separate from the ten-minute target.");

                var package = new VRSessionPackage { roomExposureTiming = (ExposureTimingData)Get(c, "roomExposureTiming"),
                    storyExposureTiming = timing, llmGenerationDurationSeconds = 90f };
                var restored = JsonUtility.FromJson<VRSessionPackage>(JsonUtility.ToJson(package));
                Expect(restored.storyExposureTiming.completed && restored.storyExposureTiming.incompleteAtDeadline &&
                    Mathf.Abs(restored.storyExposureTiming.overtimeSeconds - 37f) < 0.02f && restored.llmGenerationDurationSeconds == 90f,
                    "Quest JSON retains actual exposure, overtime, deadline status, and separate generation waiting.");
                Expect(Call(c, "CopyExposureTiming", JsonUtility.FromJson<VRSessionPackage>("{\"storyAuthoringDurationSeconds\":24}").storyExposureTiming) == null,
                    "Legacy packages remain readable without invented timing records.");
                var csv = new StringBuilder();
                Call(c, "AppendCsvExposureTiming", csv, timing);
                Expect(csv.ToString().StartsWith("600.000,637.000,37.000,1,"), "CSV preserves numerical duration and the deadline deviation.");
                csv.Clear();
                Call(c, "AppendCsvExposureTiming", csv, null);
                Expect(csv.ToString() == ",,,,,,", "Legacy CSV rows keep aligned empty timing columns.");
                Expect((int)ExperimentStage.Result == 10 && (int)ExperimentStage.StoryReview == 11, "Existing serialized stage IDs do not change.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            Debug.Log("PREPARATION EXPOSURE CHECKS PASSED: " + checks + "; offline, no network or participant files.");
        }

        private static object Get(object target, string name) => target.GetType().GetField(name, Private).GetValue(target);
        private static void Set(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
        private static object Call(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Private | BindingFlags.Static).Invoke(target, args);
        private static void Expect(bool value, string reason)
        {
            if (!value) throw new InvalidOperationException(reason);
            checks++;
        }
    }
}
