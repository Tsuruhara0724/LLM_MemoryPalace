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
            var cursorLock = Cursor.lockState;
            var cursorVisible = Cursor.visible;
            try
            {
                var c = root.AddComponent<MemoryPalaceExperimentController>();
                CheckRoomTiming(c);
                CheckMatchingTiming(c);
                if ((bool)typeof(MemoryPalaceExperimentController).GetField("SkipExposureForTesting", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue())
                {
                    Debug.Log("PREPARATION EXPOSURE CHECKS PASSED: " + checks + "; room/matching timing enforced; story/VR minimum checks skipped because their existing testing bypass is enabled.");
                    return;
                }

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
            finally { UnityEngine.Object.DestroyImmediate(root); Cursor.lockState = cursorLock; Cursor.visible = cursorVisible; }
            Debug.Log("PREPARATION EXPOSURE CHECKS PASSED: " + checks + "; offline, no network or participant files.");
        }

        private static void CheckRoomTiming(MemoryPalaceExperimentController c)
        {
            Set(c, "condition", ExperimentCondition.SelfRoomSelfStory);
            Set(c, "playSessionActive", true);
            Set(c, "stage", ExperimentStage.RoomBuilder);
            Call(c, "StartRoomExposure", "self_room_building");
            var building = (ExposureTimingData)Get(c, "roomExposureTiming");
            Expect(building.targetSeconds == 600f, "Building keeps the ten-minute soft limit.");
            Expect((bool)Call(c, "CanFinishRoomExposure"), "Valid building can finish before the soft limit.");
            Set(c, "roomPhaseStartTime", Time.unscaledTime - 600f);
            Call(c, "UpdatePreparationExposure");
            Expect((ExperimentStage)Get(c, "stage") == ExperimentStage.RoomBuilder && !building.completed,
                "Building never auto-advances at the deadline.");
            Expect((bool)Get(c, "preparationOvertimeReminderPending") && building.deadlineReached,
                "The building deadline shows a reminder even with the testing bypass.");
            Call(c, "CompleteRoomBuilding");
            Expect((ExperimentStage)Get(c, "stage") == ExperimentStage.RoomBuilder, "The reminder must be acknowledged before finishing.");
            Call(c, "DismissPreparationOvertimeReminder");
            Set(c, "roomPhaseStartTime", Time.unscaledTime - 637f);
            Call(c, "UpdatePreparationExposure");
            Expect(!(bool)Get(c, "preparationOvertimeReminderPending"), "The acknowledged reminder is not shown repeatedly.");
            Expect(Mathf.Abs(building.overtimeSeconds - 37f) < 0.02f && building.deviationReason == "building_overtime",
                "Building overtime continues after acknowledgement.");
            Call(c, "CompleteExposureRecord", building, Time.unscaledTime - 637f);
            Call(c, "UpdateExposureRecord", building, Time.unscaledTime - 1000f);
            Expect(building.completed && Mathf.Abs(building.actualSeconds - 637f) < 0.02f, "Completed building time is frozen.");
            Set(c, "roomBuildingExposureTiming", building);
            foreach (var self in new[] { true, false })
            {
                Set(c, "condition", self ? ExperimentCondition.SelfRoomSelfStory : ExperimentCondition.DefaultRoomSelfStory);
                Set(c, "roomBuildingExposureTiming", self ? building : null);
                Set(c, "stage", ExperimentStage.RoomFamiliarization);
                Call(c, "StartRoomExposure", self ? "self_room_exploration" : "prepared_room_exploration");
                var exploration = (ExposureTimingData)Get(c, "roomExposureTiming");
                Expect(exploration.targetSeconds == 120f, "Both room conditions explore for two minutes.");
                Set(c, "roomPhaseStartTime", Time.unscaledTime - 119f);
                Call(c, "CompleteSceneUiRoomFamiliarization");
                Call(c, "UpdatePreparationExposure");
                Expect((ExperimentStage)Get(c, "stage") == ExperimentStage.RoomFamiliarization, "Exploration cannot finish early.");
                Set(c, "roomPhaseStartTime", Time.unscaledTime - 120f);
                Call(c, "UpdatePreparationExposure");
                Expect((ExperimentStage)Get(c, "stage") == ExperimentStage.PreTest && exploration.completed,
                    "Exploration auto-advances at 120 seconds despite the testing bypass.");
                Expect(Mathf.Abs((float)Get(c, "roomPhaseDurationSeconds") - (self ? 757f : 120f)) < 0.05f,
                    "Total room time includes building only for self rooms.");
                var package = JsonUtility.FromJson<VRSessionPackage>(JsonUtility.ToJson(new VRSessionPackage {
                    roomExposureTiming = exploration, roomBuildingExposureTiming = self ? building : null }));
                Expect(package.roomExposureTiming.completed && package.roomExposureTiming.targetSeconds == 120f &&
                    (!self || Mathf.Abs(package.roomBuildingExposureTiming.overtimeSeconds - 37f) < 0.02f),
                    "Quest packages retain separate building overtime and exploration timing.");
            }
            var csv = new StringBuilder();
            Call(c, "AppendCsvExposureTiming", csv, building);
            Expect(csv.ToString().StartsWith("600.000,637.000,37.000,"), "Building overtime is exported numerically to CSV.");
            var export = new ExperimentSessionExport { roomBuildingExposureTiming = building,
                roomExposureTiming = (ExposureTimingData)Get(c, "roomExposureTiming") };
            var header = ((string)Call(c, "BuildRecallCsv", export)).Split('\n')[0].TrimEnd('\r').Split(',');
            csv.Clear();
            Call(c, "AppendCsvSessionPrefix", csv, export);
            var values = csv.ToString().Split(',');
            Expect(header.Length == values.Length - 1 + 10 && values[Array.IndexOf(header, "room_building_overtime_seconds")] == "37.000",
                "CSV prefix remains aligned with its added building columns.");
            var legacy = JsonUtility.FromJson<VRSessionPackage>("{}");
            Expect(Call(c, "CopyExposureTiming", legacy.roomBuildingExposureTiming) == null,
                "Old packages do not invent a building record.");
            Expect((bool)Get(c, "skipRoomExploration"), "PC exploration is temporarily disabled by default.");
            foreach (var self in new[] { true, false })
            {
                Set(c, "condition", self ? ExperimentCondition.SelfRoomSelfStory : ExperimentCondition.DefaultRoomSelfStory);
                Set(c, "roomBuildingExposureTiming", self ? building : null);
                Call(c, "StartRoomFamiliarization");
                Expect((ExperimentStage)Get(c, "stage") == ExperimentStage.PreTest && Get(c, "roomExposureTiming") == null,
                    "Both room conditions skip exploration without fabricating exposure time.");
                Expect(Mathf.Abs((float)Get(c, "roomPhaseDurationSeconds") - (self ? 637f : 0f)) < 0.02f,
                    "Skipping exploration retains only actual building duration.");
            }
            Set(c, "playSessionActive", false);
        }

        private static void CheckMatchingTiming(MemoryPalaceExperimentController c)
        {
            var first = new MnemonicItemData { word = "hola", meaning = "hello", anchorId = "practice_desk" };
            var second = new MnemonicItemData { word = "adiós", meaning = "goodbye", anchorId = string.Empty };
            Set(c, "currentItems", new List<MnemonicItemData> { first, second });
            Set(c, "stage", ExperimentStage.SelfAuthoring);
            Set(c, "selectedStudyItem", new MnemonicItemData { anchorId = "practice_desk" });
            var timing = new ExposureTimingData { activity = "furniture_assignment", targetSeconds = 180f };
            Set(c, "furnitureAssignmentExposureTiming", timing);
            Set(c, "selfChoiceStartTime", Time.unscaledTime - 179f);
            Call(c, "UpdatePreparationExposure");
            Expect(!(bool)Get(c, "preparationOvertimeReminderPending") && !timing.deadlineReached,
                "Matching does not warn before three minutes.");
            Set(c, "selfChoiceStartTime", Time.unscaledTime - 180f);
            Call(c, "UpdatePreparationExposure");
            Expect((bool)Get(c, "preparationOvertimeReminderPending") && timing.incompleteAtDeadline && timing.deadlineReached,
                "Incomplete matching shows the three-minute reminder despite the testing bypass.");
            Call(c, "AssignWordToSelectedFurniture", second);
            Call(c, "ClearSelectedFurnitureAssignment");
            Call(c, "FinalizeSelfChoiceAndEnterStudy", false);
            Expect(first.anchorId == "practice_desk" && string.IsNullOrEmpty(second.anchorId) &&
                (ExperimentStage)Get(c, "stage") == ExperimentStage.SelfAuthoring,
                "The modal preserves partial matching and never fills missing assignments or enters study.");
            Call(c, "DismissPreparationOvertimeReminder");
            Set(c, "selfChoiceStartTime", Time.unscaledTime - 217f);
            Call(c, "UpdatePreparationExposure");
            Expect(!(bool)Get(c, "preparationOvertimeReminderPending") && !timing.completed &&
                Mathf.Abs(timing.overtimeSeconds - 37f) < 0.02f && timing.deviationReason == "matching_overtime",
                "Acknowledged matching remains editable, records overtime, and does not repeat the popup.");
            Call(c, "CompleteExposureRecord", timing, Time.unscaledTime - 217f);
            Set(c, "selfChoiceStartTime", Time.unscaledTime - 1000f);
            Call(c, "UpdatePreparationExposure");
            Expect(Mathf.Abs((float)Call(c, "GetFurnitureAssignmentElapsedSeconds") - 217f) < 0.02f,
                "Completed matching timing excludes later audio preparation.");
            var restored = JsonUtility.FromJson<VRSessionPackage>(JsonUtility.ToJson(new VRSessionPackage {
                furnitureAssignmentExposureTiming = timing }));
            Expect(restored.furnitureAssignmentExposureTiming.incompleteAtDeadline &&
                restored.furnitureAssignmentExposureTiming.completed &&
                Mathf.Abs(restored.furnitureAssignmentExposureTiming.overtimeSeconds - 37f) < 0.02f,
                "Quest JSON retains matching overtime, incompleteness at deadline and final completion.");
            var export = new ExperimentSessionExport { furnitureAssignmentExposureTiming = timing };
            var header = ((string)Call(c, "BuildRecallCsv", export)).Split('\n')[0].TrimEnd('\r').Split(',');
            var csv = new StringBuilder();
            Call(c, "AppendCsvSessionPrefix", csv, export);
            var values = csv.ToString().Split(',');
            Expect(header.Length == values.Length - 1 + 10 &&
                values[Array.IndexOf(header, "matching_overtime_seconds")] == "37.000",
                "CSV retains matching overtime with aligned columns.");
            second.anchorId = "practice_chair";
            Set(c, "furnitureAssignmentExposureTiming", new ExposureTimingData { activity = "furniture_assignment", targetSeconds = 180f });
            Set(c, "selfChoiceStartTime", Time.unscaledTime - 180f);
            Call(c, "UpdatePreparationExposure");
            Expect(!(bool)Get(c, "preparationOvertimeReminderPending"), "Matching completed at the deadline needs no incomplete-work reminder.");
            Call(c, "ResetSessionState");
            Expect(Get(c, "furnitureAssignmentExposureTiming") == null && !(bool)Get(c, "preparationOvertimeReminderPending"),
                "Session reset clears matching timing and the shared modal.");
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
