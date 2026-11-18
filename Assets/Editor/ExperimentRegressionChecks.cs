using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace MemPalaceLLM.Editor
{
    /// <summary>Behavior baseline: original-source-code, commit 88e0780.</summary>
    public static class ExperimentRegressionChecks
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int checks;
        private static readonly string[] Words = { "rodilla", "grieta", "pegamento", "rueda", "pajaro", "juego", "paraguas", "burbuja" };
        private static readonly string[] Meanings = { "knee", "crack", "glue", "wheel", "bird", "game", "umbrella", "bubble" };

        [MenuItem("Tools/Memory Palace/Run Experiment Regression Checks")]
        public static void Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Run regression checks outside Play Mode.");
            checks = 0;
            Case("four-condition readiness and export contracts", CheckConditionsAndReadiness);
            Case("adaptive screening completion and exhaustion", CheckScreening);
            Case("one-to-one furniture assignments", CheckAssignments);
            Case("recall scores and Quest package round trip", CheckScoresAndPackage);
            Case("two-round VR narration and snapshot gates", CheckStudyCompletion);
            Case("room rotation, deletion, undo and redo", CheckRoomEdits);
            Debug.Log("EXPERIMENT REGRESSION CHECKS PASSED: " + checks + " assertions; baseline 88e0780; offline isolated fixtures.");
        }

        private static void Case(string name, Action<Fixture> test)
        {
            using var fixture = new Fixture();
            try { test(fixture); Debug.Log("REGRESSION PASS: " + name); }
            catch (Exception error) { throw new InvalidOperationException("Regression failed: " + name, error); }
        }

        private static void CheckConditionsAndReadiness(Fixture f)
        {
            var conditions = new[] { ExperimentCondition.SelfRoomSelfStory, ExperimentCondition.SelfRoomLlmStory,
                ExperimentCondition.DefaultRoomSelfStory, ExperimentCondition.DefaultRoomLlmStory };
            var rooms = new[] { "self_room", "self_room", "default_room", "default_room" };
            var stories = new[] { "self_story", "llm_story_choice", "self_story", "llm_story_choice" };
            for (var i = 0; i < conditions.Length; i++)
            {
                f.Set("condition", conditions[i]);
                Expect((int)conditions[i] == i, "Persisted condition IDs remain 0,1,2,3.");
                f.ReadyStory();
                var export = f.Call<ExperimentSessionExport>("BuildExportPayload");
                Expect(export.roomSource == rooms[i] && export.storySource == stories[i], "Condition selects the expected room/story sources: " + i);
                Expect(export.storyWorkflow == rooms[i] + "_x_" + (i % 2 == 1 ? "llm_story_choice" : "participant_story") + "_plus_user_furniture_assignment", "Workflow label remains compatible: " + i);
                Expect(export.storyNarrationRequired && export.furnitureWordAssignmentRequired && export.hmdEntryReady, "Every condition requires story and mapping and admits a complete fixture.");
                f.Items[0].anchorId = "";
                Expect(!f.Call<bool>("IsHmdEntryReadyForCurrentCondition"), "An unassigned word blocks HMD entry: " + i);
                f.Items[0].anchorId = "anchor_0";
                f.Items[0].mnemonic = "";
                Expect(!f.Call<bool>("IsHmdEntryReadyForCurrentCondition"), "A missing story segment blocks HMD entry: " + i);
                f.Items[0].mnemonic = "A knee rests here.";
                f.Set("currentStory", new StorySessionData());
                Expect(!f.Call<bool>("IsHmdEntryReadyForCurrentCondition"), "An empty full story blocks entry: " + i);
                f.ReadyStory();
                if (i % 2 == 1)
                {
                    f.Set("isGenerating", true);
                    Expect(!f.Call<bool>("IsHmdEntryReadyForCurrentCondition"), "Pending LLM generation blocks entry.");
                    f.Set("isGenerating", false);
                    f.Set("generationError", "Synthetic offline failure");
                    Expect(!f.Call<bool>("IsHmdEntryReadyForCurrentCondition"), "Failed LLM generation blocks entry.");
                    f.Set("generationError", "");
                    f.Items[0].mnemonicMode = "LLM_STORY_PENDING";
                    Expect(!f.Call<bool>("IsHmdEntryReadyForCurrentCondition"), "Pending placeholder segments block entry.");
                }
            }
        }

        private static void CheckScreening(Fixture f)
        {
            // Self-story conditions can complete screening without starting a live LLM request.
            foreach (var condition in new[] { ExperimentCondition.SelfRoomSelfStory, ExperimentCondition.DefaultRoomSelfStory })
            {
                f.Set("condition", condition);
                f.Call("BeginPreTest");
                var pool = f.Get<List<WordEntry>>("preTestCandidateWords");
                Expect(pool.Count == 32 && pool.Select(w => w.word).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 32, "Formal screening contains 32 unique candidates.");
                Expect(f.Get<int>("preTestRandomSeed") != 0, "Screening records a nonzero shuffle seed.");
                var orderedUnknown = pool.Skip(2).Take(8).Select(w => w.word).ToArray();
                // Known answers must not consume one of the eight learning slots.
                for (var i = 0; i < 2; i++)
                {
                    f.Set("preTestAnswer", pool[i].meaning.Split('|', '/', ';')[0].ToUpperInvariant());
                    f.Call("SubmitPreTestAnswer");
                }
                for (var i = 0; i < 7; i++) { f.Set("preTestAnswer", ""); f.Call("SubmitPreTestAnswer"); }
                Expect(f.Get<ExperimentStage>("stage") == ExperimentStage.PreTest, "Seven unknown words cannot advance screening.");
                f.Call("SubmitPreTestAnswer");
                Expect(f.Get<ExperimentStage>("stage") == ExperimentStage.StoryAuthoring, "Eight unknown words advance to participant story authoring.");
                Expect(f.Get<WordSetDefinition>("activeWordSet").words.Select(w => w.word).SequenceEqual(orderedUnknown), "Learning preserves the encountered unknown-word order and excludes known words.");
                Expect(f.Get<int>("preTestScreenedWordCount") == 10, "Screened count includes known and unknown answers.");

                f.Call("BeginPreTest");
                pool = f.Get<List<WordEntry>>("preTestCandidateWords");
                for (var i = 0; i < 32; i++)
                {
                    f.Set("preTestAnswer", i < 7 ? "" : pool[i].meaning.Split('|', '/', ';')[0]);
                    f.Call("SubmitPreTestAnswer");
                }
                Expect(f.Get<ExperimentStage>("stage") == ExperimentStage.PreTest, "Exhausting the pool with fewer than eight unknowns blocks learning.");
                Expect(f.Get<int>("preTestScreenedWordCount") == 32 && f.Get<List<WordEntry>>("preTestUnknownWords").Count == 7, "Exhaustion retains the actual screening counts.");
                f.Call("SubmitPreTestAnswer");
                Expect(f.Get<int>("preTestScreenedWordCount") == 32, "Submitting after exhaustion cannot invent an additional answer.");
            }
        }

        private static void CheckAssignments(Fixture f)
        {
            f.ReadyStory();
            f.Set("stage", ExperimentStage.SelfAuthoring);
            foreach (var item in f.Items) item.anchorId = "";
            for (var i = 0; i < 8; i++)
            {
                f.Set("selectedStudyItem", new MnemonicItemData { anchorId = "anchor_" + i });
                f.Call("AssignWordToSelectedFurniture", f.Items[i]);
            }
            Expect(f.Items.Select(item => item.anchorId).Distinct().Count() == 8 && f.Call<bool>("CanEnterStudyAfterAssignment"), "Eight words map to eight distinct furniture items and unlock study.");
            f.Set("selectedStudyItem", new MnemonicItemData { anchorId = "anchor_0" });
            f.Call("AssignWordToSelectedFurniture", f.Items[1]);
            Expect(f.Items[0].anchorId == "" && f.Items[1].anchorId == "anchor_0", "Replacing an assignment releases the displaced word.");
            Expect(f.Items.Count(item => item.anchorId == "anchor_0") == 1 && !f.Call<bool>("CanEnterStudyAfterAssignment"), "Replacement cannot duplicate furniture usage or retain readiness.");
            f.Set("selectedStudyItem", new MnemonicItemData { anchorId = "anchor_1" });
            f.Call("AssignWordToSelectedFurniture", f.Items[0]);
            Expect(f.Call<bool>("CanEnterStudyAfterAssignment"), "Reassigning the released word restores readiness.");
            f.Call("ClearSelectedFurnitureAssignment");
            Expect(f.Items[0].anchorId == "" && !f.Call<bool>("CanEnterStudyAfterAssignment"), "Clearing an assignment relocks entry.");
            f.Set("selectedStudyItem", null);
            f.Call("AssignWordToSelectedFurniture", f.Items[0]);
            Expect(f.Items[0].anchorId == "", "Choosing a word without selected furniture is a safe no-op.");
        }

        private static void CheckScoresAndPackage(Fixture f)
        {
            f.ReadyStory();
            var responses = f.Get<List<SnapshotTestResponse>>("snapshotTestResponses");
            responses.AddRange(new[]
            {
                Response("final_spatial_anchor", true), Response("final_spatial_anchor", false),
                Response("final_word_image", true), Response("final_word_image", true), Response("final_word_image", false),
                Response("final_word_meaning", true), Response("final_word_meaning", false),
                Response("mid", true) // A legacy/non-final response must not inflate the final score.
            });
            f.Set("preTestRandomSeed", 1701);
            f.Set("preTestScreenedWordCount", 12);
            var export = f.Call<ExperimentSessionExport>("BuildExportPayload");
            Expect(export.finalSpatialAnchorCorrectCount == 1 && export.finalSpatialAnchorTotal == 2, "Spatial score is 1/2.");
            Expect(export.finalWordImageCorrectCount == 2 && export.finalWordImageTotal == 3, "Image score is 2/3.");
            Expect(export.finalWordMeaningCorrectCount == 1 && export.finalWordMeaningTotal == 2, "Meaning score is 1/2.");
            Expect(export.finalTestCorrectCount == 4 && export.finalTestTotal == 7 && export.correctMeaningCount == 3 && export.correctWordCount == 1, "Final and compatibility score fields retain their meanings.");
            var restored = JsonUtility.FromJson<ExperimentSessionExport>(JsonUtility.ToJson(export));
            Expect(restored.participantId == "REGRESSION" && restored.sessionId == "REGRESSION-88e0780" && restored.questionnaireJoinId == "REGRESSION-88e0780", "Export retains participant/session identifiers and questionnaire linkage.");
            Expect(restored.items.Count == 8 && restored.items[0].storyOrder == 1 && restored.items[7].storyOrder == 8 && restored.items.All(item => item.furnitureAssigned), "Export retains eight ordered assigned words.");
            Expect(restored.finalTestCorrectCount == 4 && restored.snapshotTestResponses.Count == 8 && restored.preTestRandomSeed == 1701, "JSON retains scores, response records and screening provenance.");
            for (var i = 0; i < 4; i++)
            {
                f.Set("condition", (ExperimentCondition)i);
                var package = f.Call<VRSessionPackage>("BuildCurrentVRSessionPackage");
                var copy = JsonUtility.FromJson<VRSessionPackage>(JsonUtility.ToJson(package));
                Expect(copy.packageVersion == "vr_session_package_v4_adaptive_pretest" && copy.condition == i, "Quest package version and condition remain compatible.");
                Expect(copy.mnemonicItems.Select(item => item.word).SequenceEqual(Words) && copy.mnemonicItems.Select(item => item.anchorId).Distinct().Count() == 8, "Quest package preserves vocabulary order and furniture mappings.");
                Expect(copy.storySession.fullStory == "A synthetic story with eight learning segments." && copy.storySession.originalParticipantStory == "Original synthetic participant input.", "Quest package retains study and original story text.");
                Expect(copy.roomSpec.roomId == "regression_room" && copy.preTestScreenedWordCount == 12 && copy.preTestRandomSeed == 1701 && copy.hasRuntimeSettings && copy.enableVrStudyMode, "Quest package retains room, screening provenance and VR settings.");
            }
            var legacy = JsonUtility.FromJson<VRSessionPackage>("{\"packageVersion\":\"vr_session_package_v4_adaptive_pretest\",\"condition\":2,\"storySession\":{\"fullStory\":\"Old story\"},\"mnemonicItems\":[{\"word\":\"rodilla\",\"meaning\":\"knee\"}]}");
            Expect(legacy.condition == 2 && legacy.storySession.fullStory == "Old story" && string.IsNullOrEmpty(legacy.storySession.originalParticipantStory), "Legacy package JSON without additive story fields remains readable.");
        }

        private static SnapshotTestResponse Response(string phase, bool correct) => new SnapshotTestResponse
        { phase = phase, targetWord = "rodilla", targetAnchorId = "anchor_0", isCorrect = correct };

        private static void CheckStudyCompletion(Fixture f)
        {
            f.ReadyStory();
            f.Set("stage", ExperimentStage.Study);
            f.Set("enableVrStudyMode", true);
            f.Set("studyStartTime", 1f);
            f.Set("enableVoiceGuidance", true);
            f.Set("studyAwaitingParticipantStart", true);
            var snapshots = f.Get<Dictionary<string, string>>("memorySnapshotPaths");
            // Snapshot gate tests file existence only; image rendering has separate GPU/manual checks.
            var snapshot = Path.Combine(f.TempDirectory, "synthetic-snapshot.bin");
            File.WriteAllBytes(snapshot, new byte[] { 1 });
            foreach (var word in Words) snapshots[word] = snapshot;
            f.Set("voiceRouteInitialPassCompleted", true);
            f.Set("voiceRouteSpanishPassCompleted", true);
            Expect(!f.Call<bool>("IsReadyForPostStudyShowcase"), "Ready screen cannot finish study before Start learning.");
            f.Set("studyAwaitingParticipantStart", false);
            f.Set("voiceRouteInitialPassCompleted", false);
            Expect(!f.Call<bool>("IsReadyForPostStudyShowcase"), "Snapshots cannot bypass the first narration pass.");
            f.Set("voiceRouteInitialPassCompleted", true);
            f.Set("voiceRouteSpanishPassCompleted", false);
            Expect(!f.Call<bool>("IsReadyForPostStudyShowcase"), "All snapshots and the first round cannot bypass Spanish-word learning.");
            f.Set("voiceRouteSpanishPassCompleted", true);
            snapshots.Remove(Words[7]);
            Expect(!f.Call<bool>("IsReadyForPostStudyShowcase"), "One missing snapshot blocks completion.");
            snapshots[Words[7]] = Path.Combine(f.TempDirectory, "not-saved.bin");
            Expect(!f.Call<bool>("IsReadyForPostStudyShowcase"), "A path to a missing file does not count as a snapshot.");
            snapshots[Words[7]] = snapshot;
            Expect(f.Call<bool>("IsReadyForPostStudyShowcase"), "A started study with completed narration and all snapshots unlocks completion.");
            f.Set("finalTestCompleted", true);
            Expect(!f.Call<bool>("IsReadyForPostStudyShowcase"), "Completed final assessment cannot restart the showcase.");
        }

        private static void CheckRoomEdits(Fixture f)
        {
            f.Call("EnsureGridRoomLayoutLists");
            var layout = f.Get<object>("gridRoomLayout");
            var furniture = (IList)layout.GetType().GetField("furniture").GetValue(layout);
            var type = typeof(MemoryPalaceExperimentController).GetNestedType("GridFurnitureInstanceData", BindingFlags.NonPublic);
            var desk = Activator.CreateInstance(type, true);
            type.GetField("id").SetValue(desk, "regression_desk");
            type.GetField("definitionId").SetValue(desk, "desk");
            furniture.Add(desk);
            f.Set("selectedGridFurnitureInstanceIndex", 0);
            f.Call("RotateSelectedGridFurniture");
            Expect(Rotation(f) == 90, "Rotate turns selected furniture by 90 degrees.");
            f.Call("UndoGridRoomEdit");
            Expect(Rotation(f) == 0, "Undo restores the pre-rotation orientation.");
            f.Call("RedoGridRoomEdit");
            Expect(Rotation(f) == 90, "Redo restores the rotated orientation.");
            f.Set("selectedGridFurnitureInstanceIndex", 0);
            f.Call("DeleteSelectedGridFurniture");
            Expect(Furniture(f).Count == 0, "Deletion removes the selected furniture.");
            f.Call("UndoGridRoomEdit");
            Expect(Furniture(f).Count == 1 && Rotation(f) == 90, "Undo deletion restores furniture and its orientation.");
            f.Call("RedoGridRoomEdit");
            Expect(Furniture(f).Count == 0, "Redo deletion removes the restored furniture again.");
        }

        private static IList Furniture(Fixture f)
        {
            var layout = f.Get<object>("gridRoomLayout");
            return (IList)layout.GetType().GetField("furniture").GetValue(layout);
        }
        private static int Rotation(Fixture f) => (int)Furniture(f)[0].GetType().GetField("rotation").GetValue(Furniture(f)[0]);
        private static void Expect(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            checks++;
        }

        // Keep the existing Editor-check reflection seam confined to one adapter. No scene is loaded,
        // no MonoBehaviour lifecycle is started, and no service request or export write is invoked.
        private sealed class Fixture : IDisposable
        {
            private readonly RoomSpecDefinition originalRoom = RoomSpecCatalog.CurrentRoom;
            private readonly CursorLockMode originalLock = Cursor.lockState;
            private readonly bool originalCursor = Cursor.visible;
            private readonly GameObject root;
            private readonly MemoryPalaceExperimentController controller;
            public readonly string TempDirectory;
            public List<MnemonicItemData> Items => Get<List<MnemonicItemData>>("currentItems");

            public Fixture()
            {
                TempDirectory = Path.Combine(Application.temporaryCachePath, "MemoryPalaceRegression", Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(TempDirectory);
                root = new GameObject("Experiment regression fixture") { hideFlags = HideFlags.HideAndDontSave };
                controller = root.AddComponent<MemoryPalaceExperimentController>();
                RoomSpecCatalog.SetCurrentRoom(new RoomSpecDefinition
                {
                    roomId = "regression_room", roomName = "Synthetic regression room",
                    anchors = Enumerable.Range(0, 9).Select(i => new AnchorDefinition
                    { id = "anchor_" + i, label = "Desk " + i, modelKey = "desk", scale = Vector3.one }).ToList()
                });
                Set("participantId", "REGRESSION");
                Set("sessionId", "REGRESSION-88e0780");
                var libraryAsset = Resources.Load<TextAsset>("MemPalaceDemoData");
                if (libraryAsset == null) throw new InvalidOperationException("The committed vocabulary library is missing.");
                Set("library", JsonUtility.FromJson<DemoDataLibrary>(libraryAsset.text));
                Set("activeWordSet", new WordSetDefinition { setId = "regression", displayName = "Synthetic eight-word set",
                    words = Enumerable.Range(0, 8).Select(i => new WordEntry { word = Words[i], meaning = Meanings[i] }).ToList() });
            }

            public void ReadyStory()
            {
                Set("generationError", "");
                Set("isGenerating", false);
                Set("currentItems", Enumerable.Range(0, 8).Select(i => new MnemonicItemData
                { word = Words[i], meaning = Meanings[i], anchorId = "anchor_" + i, anchorLabel = "Desk " + i,
                    anchorType = "desk", mnemonic = "A synthetic " + Meanings[i] + " segment.", mnemonicSource = "participant_written_story" }).ToList());
                Set("currentStory", new StorySessionData { fullStory = "A synthetic story with eight learning segments.",
                    originalParticipantStory = "Original synthetic participant input.", storySource = "participant_written_story",
                    orderedItems = Items.Select((item, i) => new WordImageItemData { word = item.word, meaning = item.meaning,
                        anchorId = item.anchorId, storyOrder = i + 1, storySegment = item.mnemonic }).ToList() });
            }

            public T Get<T>(string name) => (T)Field(name).GetValue(controller);
            public void Set(string name, object value) => Field(name).SetValue(controller, value);
            private static FieldInfo Field(string name) => typeof(MemoryPalaceExperimentController).GetField(name, Private)
                ?? throw new MissingFieldException(typeof(MemoryPalaceExperimentController).Name, name);
            public T Call<T>(string name, params object[] arguments) => (T)Call(name, arguments);
            public object Call(string name, params object[] arguments)
            {
                var method = typeof(MemoryPalaceExperimentController).GetMethod(name, Private)
                    ?? throw new MissingMethodException(typeof(MemoryPalaceExperimentController).Name, name);
                try { return method.Invoke(controller, arguments); }
                catch (TargetInvocationException error) when (error.InnerException != null)
                { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error.InnerException).Throw(); throw; }
            }
            public void Dispose()
            {
                UnityEngine.Object.DestroyImmediate(root);
                RoomSpecCatalog.SetCurrentRoom(originalRoom);
                Cursor.lockState = originalLock;
                Cursor.visible = originalCursor;
                Directory.Delete(TempDirectory, true);
            }
        }
    }
}
