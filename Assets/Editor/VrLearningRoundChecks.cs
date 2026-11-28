using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace MemPalaceLLM.Editor
{
    // Drive the existing speech callbacks without initializing a voice provider or XR.
    public static class VrLearningRoundChecks
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [MenuItem("Tools/Memory Palace/Check VR Learning Rounds")]
        public static void Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Run outside Play Mode.");
            var root = new GameObject("VR learning rounds fixture") { hideFlags = HideFlags.HideAndDontSave };
            root.SetActive(false);
            var originalRoom = RoomSpecCatalog.CurrentRoom;
            var snapshot = Path.Combine(Path.GetTempPath(), "vr-rounds-" + Guid.NewGuid().ToString("N") + ".bin");
            var checks = 0;
            void Expect(bool pass, string message)
            {
                if (!pass) throw new InvalidOperationException("VR learning rounds: " + message);
                checks++;
            }
            try
            {
                var controller = root.AddComponent<MemoryPalaceExperimentController>();
                var type = typeof(MemoryPalaceExperimentController);
                object Get(string name) => type.GetField(name, Private).GetValue(controller);
                void Set(string name, object value) => type.GetField(name, Private).SetValue(controller, value);
                object Call(string name, params object[] args) => type.GetMethod(name, Private).Invoke(controller, args);
                void Phase(string name) => Set("voiceRoutePhase", Enum.Parse(type.GetField("voiceRoutePhase", Private).FieldType, name));
                Set("condition", ExperimentCondition.SelfRoomSelfStory);
                bool Is(string name) => (bool)Call(name);
                var first = new MnemonicItemData { word = "hola", meaning = "hello", anchorId = "round_desk", anchorLabel = "Desk", mnemonic = "A friend at the desk says hola, hello." };
                var second = new MnemonicItemData { word = "adiós", meaning = "goodbye", anchorId = "round_chair", anchorLabel = "Chair", mnemonic = "Someone by the chair waves adiós, goodbye." };
                var items = new List<MnemonicItemData> { first, second };
                Set("currentItems", items);
                Set("stage", ExperimentStage.Study);
                Set("enableVrStudyMode", true);
                Set("enableVoiceGuidance", true);
                Set("vrHeadTrackingActive", true);
                Set("studyAwaitingParticipantStart", false);
                Set("voiceRouteIndex", 0);
                var started = Time.unscaledTime - 601f;
                Set("studyStartTime", started);
                var timing = new ExposureTimingData { activity = "vr_learning", targetSeconds = 600, maximumSeconds = 720 };
                Set("studyExposureTiming", timing);
                var camera = new GameObject("Round check camera", typeof(Camera)).GetComponent<Camera>();
                camera.transform.SetParent(root.transform);
                camera.transform.position = new Vector3(0, 1.6f, 0);
                camera.enabled = false;
                Set("runtimeCamera", camera);
                RoomSpecCatalog.SetCurrentRoom(new RoomSpecDefinition { roomId = "round_fixture", anchors = new List<AnchorDefinition> {
                    new() { id = first.anchorId, label = first.anchorLabel, position = new Vector3(0, 0, 1) },
                    new() { id = second.anchorId, label = second.anchorLabel, position = new Vector3(1, 0, 1) }
                } });
                var points = (Dictionary<string, Vector3>)Get("studyItemRevealPoints");
                points[first.word] = new Vector3(0, 1.6f, 1);
                points[second.word] = new Vector3(1, 1.6f, 1);
                var snapshots = (Dictionary<string, string>)Get("memorySnapshotPaths");
                File.WriteAllBytes(snapshot, new byte[] { 1 });
                foreach (var item in items) snapshots[item.word] = snapshot;

                Expect(((string)Call("BuildCurrentVoiceGuideText", first)).Contains("Desk"), "Round one retains the furniture cue.");
                var oldGuideId = (string)Call("BuildVoiceUtteranceId", "guide", first);
                var preloadTexts = new List<string>();
                foreach (var entry in (IEnumerable)Call("BuildVoicePreloadEntries"))
                    preloadTexts.Add((string)entry.GetType().GetField("Text").GetValue(entry));
                Expect(preloadTexts.Contains((string)Call("BuildVoiceGuideText", first)) &&
                       preloadTexts.Contains((string)Call("BuildSpanishWordGuideText", first)), "Both cue styles are preloaded before learning.");
                Expect(preloadTexts.Contains(first.word) && preloadTexts.Contains(first.mnemonic), "Spanish pronunciation and the same story remain preloaded.");
                Call("CompleteVoiceRoute");
                Expect(!(bool)Get("voiceRouteInitialPassCompleted"), "An incomplete route cannot be marked complete.");
                Phase("PlayingStorySegment");
                Call("AdvanceVoiceRouteAfterStorySegment", true);
                Expect((int)Get("voiceRouteIndex") == 0, "VR Next cannot skip unfinished narration even without an open card.");

                var gaze = (FurnitureGazeRecorder)Get("vrFurnitureGaze");
                gaze.Begin(RoomSpecCatalog.Anchors, 0, 0.25, 100);
                gaze.Sample(0, first.anchorId, true);
                gaze.Sample(0.1, first.anchorId, true);
                var bird = (BirdViewRecorder)Get("birdViewRecorder");
                bird.Begin(new BirdViewRecording(), 0, 0.1, 0.25, 1.5f);
                bird.Observe(0, Vector3.one, Vector3.forward, true, "learning", first.anchorId);
                var trajectory = bird.Data;

                void CompleteCurrentStory()
                {
                    Phase("PlayingStorySegment");
                    var item = (MnemonicItemData)Call("GetCurrentVoiceRouteItem");
                    var id = (string)Call("BuildVoiceUtteranceId", "story", item);
                    Set("expectedVoiceUtteranceId", id);
                    Call("HandleVoiceUtteranceCompleted", id);
                    Expect(Get("voiceRoutePhase").ToString() == "WaitingForStoryAdvance", "Story completion still waits for participant Next.");
                    Call("AdvanceVoiceRouteAfterStorySegment", true);
                }
                CompleteCurrentStory();
                Expect((int)Get("voiceRouteIndex") == 1 && !(bool)Get("voiceRouteInitialPassCompleted"), "Round one advances through every furniture target.");
                CompleteCurrentStory();
                Expect((bool)Get("voiceRouteInitialPassCompleted") && !(bool)Get("voiceRouteSpanishPassCompleted") &&
                       Is("IsSpanishWordLearningPass") && (int)Get("voiceRouteIndex") == 0, "Finishing round one automatically starts round two at its first word.");
                Expect(((HashSet<string>)Get("narratedStoryWords")).Count == 0, "Round two requires fresh narration for every target.");
                Expect((float)Get("studyStartTime") == started && ReferenceEquals(Get("studyExposureTiming"), timing), "Switching rounds preserves the original study clock.");
                Expect(ReferenceEquals(gaze, Get("vrFurnitureGaze")) && gaze.IsRecording && Math.Abs(gaze.summaries[0].totalLookingSeconds - 0.1) < 0.00001,
                    "Gaze remains cumulative across both rounds.");
                Expect(ReferenceEquals(bird.Data, trajectory) && bird.IsRecording && trajectory.samples.Count == 1,
                    "The existing trajectory remains recording across rounds.");
                Expect(snapshots.Count == 2 && Is("AreAllCurrentSnapshotsSaved"), "Previously saved snapshots remain valid.");
                Expect(!Is("IsVrReviewPhaseActive") && !Is("CanNavigateVoiceRoute") && !Is("IsReadyForPostStudyShowcase"),
                    "All snapshots in round one cannot unlock review, route skipping or Finish.");
                Call("BeginSnapshotTest", true);
                Expect((ExperimentStage)Get("stage") == ExperimentStage.Study, "Direct test entry cannot bypass the second required round after ten minutes.");
                Call("JumpToVoiceRouteSegment", 1);
                Expect((int)Get("voiceRouteIndex") == 0, "Route-bar navigation cannot skip a second-round item.");
                var cue = (string)Call("BuildCurrentVoiceGuideText", first);
                Expect(cue == "Please find the Spanish word hola." && !cue.Contains("Desk") && !cue.Contains("hello"),
                    "Round two cues the Spanish word without its furniture or English meaning.");
                var newGuideId = (string)Call("BuildVoiceUtteranceId", "guide", first);
                Expect(oldGuideId != newGuideId, "Audio request IDs distinguish the two rounds.");
                Set("expectedVoiceUtteranceId", newGuideId);
                Phase("GuidingToAnchor");
                Call("HandleVoiceUtteranceCompleted", oldGuideId);
                Expect(Get("voiceRoutePhase").ToString() == "GuidingToAnchor", "A delayed first-round audio callback cannot advance round two.");
                Call("HandleVoiceUtteranceCompleted", newGuideId);
                Expect(Get("voiceRoutePhase").ToString() == "WaitingForTargetView" && !((string)Get("voiceRouteStatus")).Contains("Desk"),
                    "The waiting instruction also uses the Spanish target.");
                object[] instruction = { null, null, null };
                Call("TryGetDesiredContextInstruction", instruction);
                Expect(((string)instruction[0]).Contains("spanish_") && ((string)instruction[1]).Contains("hola") &&
                    !((string)instruction[1]).Contains("Desk"), "The context HUD updates to a word cue rather than reusing the first-round furniture prompt.");
                Expect((bool)Call("IsVrStudyFurnitureEligible", first) && !(bool)Call("IsVrStudyFurnitureEligible", second),
                    "Round two accepts the furniture mapped to the requested word and rejects the other target.");

                // Check the same pronunciation -> pronunciation -> story callbacks without voice I/O.
                Phase("PlayingWordPronunciationFirst");
                Set("expectedVoiceUtteranceId", "pronunciation-fixture");
                Call("HandleVoiceUtteranceCompleted", "pronunciation-fixture");
                Expect(((string)Get("expectedVoiceUtteranceId")).Contains("word_2"), "Second-round learning repeats the second Spanish pronunciation.");
                Phase("PlayingWordPronunciationSecond");
                Call("HandleVoiceUtteranceCompleted", (string)Get("expectedVoiceUtteranceId"));
                Expect((string)Get("currentVoiceSubtitle") == first.mnemonic, "Second-round learning repeats the existing furniture story.");
                CompleteCurrentStory();
                Expect(!Is("IsVrReviewPhaseActive") && (int)Get("voiceRouteIndex") == 1, "Review stays locked until the last second-round target finishes.");
                snapshots.Remove(second.word);
                CompleteCurrentStory();
                Expect(Is("HasCompletedRequiredVoicePasses") && Is("IsVrReviewPhaseActive") && Is("CanNavigateVoiceRoute"),
                    "Only both completed rounds unlock review and missing-snapshot navigation.");
                Expect(!Is("IsReadyForPostStudyShowcase"), "A missing snapshot still blocks Finish after both rounds.");
                Expect(((string)Call("BuildMissingSnapshotSummary")).Contains("Chair"), "Missing snapshots identify the missing furniture.");
                Set("voiceRouteIndex", 1);
                Expect(((string)Call("BuildCurrentVoiceGuideText", second)).Contains("Now walk to Chair"), "Missing-snapshot revisits return to furniture-based speech.");
                snapshots[second.word] = snapshot;
                Expect(Is("IsReadyForPostStudyShowcase"), "Both rounds, saved snapshots and the minimum exposure unlock Finish.");
                Call("StopVoiceRoute", "fixture reset", true);
                Expect(!(bool)Get("voiceRouteInitialPassCompleted") && !(bool)Get("voiceRouteSpanishPassCompleted"), "A new session resets both round flags.");
                Set("enableVrStudyMode", false);
                Set("voiceRouteIndex", items.Count);
                Call("CompleteVoiceRoute");
                Expect(Is("HasCompletedRequiredVoicePasses") && !(bool)Get("voiceRouteSpanishPassCompleted"), "Desktop narration retains its existing single-pass behavior.");
                Debug.Log("VR LEARNING ROUND CHECKS PASSED: " + checks + "; two rounds, word-only cues, narration, completion gates, research continuity, preload and reset; no XR or voice requests.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                RoomSpecCatalog.SetCurrentRoom(originalRoom);
                if (File.Exists(snapshot)) File.Delete(snapshot);
            }
        }
    }
}
