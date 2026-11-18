using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MemPalaceLLM.Editor
{
    public static class FurnitureGazeChecks
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int checks;
        private static readonly AnchorDefinition[] Anchors =
        {
            new() { id = "chair_a", label = "Chair, \"A\"", modelKey = "chair" },
            new() { id = "chair_b", label = "Chair B", modelKey = "chair" },
            new() { id = "unused", label = "Unassigned furniture", modelKey = "table" }
        };

        [MenuItem("Tools/Memory Palace/Check Furniture Gaze Recording")]
        public static void Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Run gaze checks outside Play Mode.");
            checks = 0;
            CheckTimingAndExports();
            CheckRebuiltTotals();
            CheckInterruptions();
            CheckRayAndUi();
            CheckControllerLifecycle();
            Debug.Log("FURNITURE GAZE CHECKS PASSED: " + checks + " assertions; synthetic timing, physics, UI, lifecycle and export fixtures.");
        }

        private static void CheckTimingAndExports()
        {
            var recorder = new FurnitureGazeRecorder();
            recorder.Sample(99, "chair_a", true);
            Expect(recorder.summaries.Count == 0, "No data before learning starts.");
            recorder.Begin(Anchors, 100, 0.25, 100);
            Expect(recorder.summaries.Count == 3, "All furniture, including unassigned furniture, has a row.");
            Expect(!recorder.Sample(100, "chair_a", true), "The first sample has no path continuity.");
            recorder.Sample(100.1, "chair_a", true);
            recorder.Sample(100.2, "chair_a", true);
            recorder.Sample(100.3, "chair_b", true);
            recorder.Sample(100.4, "chair_b", true);
            recorder.Sample(100.5, null, true);
            recorder.Sample(100.6, "chair_a", true);
            Expect(recorder.summaries[0].isLooking && !recorder.summaries[1].isLooking, "Only the currently hit furniture isLooking.");
            recorder.End(100.7, true, true);
            Near(recorder.summaries[0].totalLookingSeconds, 0.4, "Returning to a furniture accumulates duration.");
            Near(recorder.summaries[1].totalLookingSeconds, 0.2, "Switching furniture closes the previous interval.");
            Near(recorder.info.validTrackingSeconds, 0.7, "Valid empty-space time is part of tracking, not furniture gaze.");
            Expect(recorder.summaries[0].lookCount == 2 && recorder.summaries[1].lookCount == 1, "Counts represent continuous visits, not frames.");
            Expect(recorder.summaries[2].totalLookingSeconds == 0 && recorder.summaries[2].lookCount == 0, "Unseen furniture exports zero values.");
            Expect(recorder.summaries.All(s => !s.isLooking) && recorder.info.completed, "Ending learning finalizes the active visit.");
            CheckInvariants(recorder);

            var export = new ExperimentSessionExport { participantId = "synthetic", sessionId = "gaze-check", roomId = "fixture" };
            recorder.CopyTo(export);
            var roundTrip = JsonUtility.FromJson<ExperimentSessionExport>(JsonUtility.ToJson(export));
            Near(roundTrip.furnitureGazeSummaries[0].totalLookingSeconds, 0.4, "JSON preserves gaze durations.");
            Expect(roundTrip.furnitureGazeSegments.Count == 3 && roundTrip.furnitureGazeRecording.measurement == "head_camera_forward", "JSON includes segments and the measurement method.");
            var culture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
                var csv = FurnitureGazeRecorder.BuildSummaryCsv(export);
                Expect(csv.Contains("\"Chair, \"\"A\"\"\"") && csv.Contains("0.400000"), "CSV escapes names and uses invariant decimal separators.");
                Expect(csv.Split('\n').Length == 5 && FurnitureGazeRecorder.BuildSegmentsCsv(export).Split('\n').Length == 5,
                    "Summary and interval CSVs contain every record.");
            }
            finally { CultureInfo.CurrentCulture = culture; }
            recorder.Begin(Anchors, 200, 0.25, 100);
            Expect(recorder.summaries.All(s => s.totalLookingSeconds == 0) && recorder.segments.Count == 0, "New learning sessions reset all prior totals.");
            Near(export.furnitureGazeSummaries[0].totalLookingSeconds, 0.4, "An exported snapshot remains unchanged after reset.");
            Expect(JsonUtility.FromJson<ExperimentSessionExport>("{\"sessionId\":\"legacy\"}").sessionId == "legacy", "Old session JSON remains readable.");
        }

        private static void CheckRebuiltTotals()
        {
            var known = new[] {
                new FurnitureGazeSummary { anchorId = "a", furnitureLabel = "Chair", totalLookingSeconds = 999 },
                new FurnitureGazeSummary { anchorId = "b", furnitureLabel = "Chair" },
                new FurnitureGazeSummary { anchorId = "unseen", furnitureLabel = "Lamp" }
            };
            var intervals = new[] {
                new FurnitureGazeSegment { anchorId = "a", durationSeconds = 1.25 },
                new FurnitureGazeSegment { anchorId = "A", durationSeconds = 2.75 },
                new FurnitureGazeSegment { anchorId = "b", durationSeconds = 0.5 },
                new FurnitureGazeSegment { anchorId = "legacy_only", durationSeconds = 3 },
                new FurnitureGazeSegment { anchorId = "a", durationSeconds = double.NaN },
                new FurnitureGazeSegment { anchorId = "a", durationSeconds = -2 }
            };
            var totals = FurnitureGazeRecorder.CalculateTotals(known, intervals);
            Near(totals[0].totalLookingSeconds, 4, "Totals rebuild from all valid segments, ignoring a stale cached total.");
            Expect(totals[0].lookCount == 2, "Repeated visits to the same ID accumulate once each.");
            Near(totals[1].totalLookingSeconds, 0.5, "Identical furniture names with different IDs remain separate.");
            Expect(totals[2].totalLookingSeconds == 0 && totals[2].lookCount == 0, "Unseen furniture stays in the totals list.");
            Expect(totals.Count == 4 && totals[3].totalLookingSeconds == 3, "Segments-only IDs are recovered in old recordings.");
            Near(known[0].totalLookingSeconds, 999, "Rebuilding does not mutate the source recording.");
            var segmentsOnly = FurnitureGazeRecorder.CalculateTotals(null, intervals);
            Expect(segmentsOnly.Count == 3 && segmentsOnly[0].totalLookingSeconds == 4, "A segments-only recording can be summarized.");
        }

        private static void CheckInterruptions()
        {
            var recorder = new FurnitureGazeRecorder();
            recorder.Begin(Anchors, 0, 0.25, 100);
            recorder.Sample(0, "chair_a", true);
            recorder.Sample(0.1, "chair_a", true);
            recorder.Sample(0.2, "chair_a", false);
            Expect(!recorder.summaries[0].isLooking, "Tracking loss immediately clears isLooking.");
            Near(recorder.summaries[0].totalLookingSeconds, 0.1, "No time is guessed after the last valid observation.");
            Expect(!recorder.Sample(10, "chair_a", true), "Tracking recovery starts a new trajectory segment.");
            recorder.Sample(10.1, "chair_a", true);
            recorder.Suspend(10.2, "application_paused");
            recorder.Sample(20, "chair_a", true);
            recorder.Sample(20.1, "chair_a", true);
            Expect(!recorder.Sample(30, "chair_a", true), "A long frame gap breaks continuity even without a pause callback.");
            recorder.Sample(30.1, "chair_a", true);
            recorder.End(30.2, false, true);
            Near(recorder.summaries[0].totalLookingSeconds, 0.4, "Tracking loss, suspension and long gaps are excluded.");
            Expect(recorder.summaries[0].lookCount == 4, "Each recovery creates a distinct visit.");
            Expect(recorder.segments[1].endReason == "application_paused" && recorder.segments[2].endReason == "sample_gap", "Interruption reasons are exported.");
            var total = recorder.summaries[0].totalLookingSeconds;
            recorder.End(40, true, true);
            recorder.Sample(41, "chair_a", true);
            Near(recorder.summaries[0].totalLookingSeconds, total, "End is idempotent; post-test frames cannot add time.");
            CheckInvariants(recorder);
        }

        private static void CheckInvariants(FurnitureGazeRecorder recorder)
        {
            foreach (var summary in recorder.summaries)
                Near(summary.totalLookingSeconds, recorder.segments.Where(s => s.anchorId == summary.anchorId).Sum(s => s.durationSeconds),
                    "Summary equals the sum of its segments: " + summary.anchorId);
            Expect(recorder.summaries.Sum(s => s.totalLookingSeconds) <= recorder.info.validTrackingSeconds + 0.000001,
                "No duplicate time across furniture.");
            for (var i = 0; i < recorder.segments.Count; i++)
            {
                var segment = recorder.segments[i];
                Near(segment.durationSeconds, segment.endSeconds - segment.startSeconds, "Segment endpoints agree with duration.");
                if (i > 0) Expect(recorder.segments[i - 1].endSeconds <= segment.startSeconds, "Segments do not overlap.");
            }
        }

        private static void CheckRayAndUi()
        {
            var originalScene = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var root = new GameObject("Gaze physics fixture") { hideFlags = HideFlags.HideAndDontSave };
            SceneManager.MoveGameObjectToScene(root, scene);
            // Edit-mode scenes share Physics.defaultPhysicsScene. Keep the fixture far
            // from the user's room, and restore the original active scene afterwards.
            root.transform.position = new Vector3(5000, 5000, 5000);
            try
            {
                GameObject Cube(string name, Vector3 position, Vector3 scale)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = name;
                    go.transform.SetParent(root.transform);
                    go.transform.localPosition = position;
                    go.transform.localScale = scale;
                    return go;
                }
                var first = Cube("Unassigned nearest furniture", new Vector3(0, 0, 3), Vector3.one);
                var part = Cube("Additional collider on same furniture", new Vector3(0, 0, 3.7f), Vector3.one * 0.2f);
                part.transform.SetParent(first.transform, true);
                var second = Cube("Far furniture", new Vector3(0, 0, 5), Vector3.one);
                var roots = new Dictionary<string, Transform> { ["chair_a"] = first.transform, ["chair_b"] = second.transform };
                var caster = new FurnitureGazeRaycaster(scene.GetPhysicsScene());
                caster.Register(roots);
                var ray = new Ray(root.transform.position, Vector3.forward);
                Physics.SyncTransforms();
                Expect(caster.FindTarget(ray, 100, null, out _) == "chair_a", "The nearest furniture wins without assignment or proximity gating.");
                first.GetComponent<Collider>().enabled = false;
                Expect(caster.FindTarget(ray, 100, null, out _) == "chair_a", "A child collider maps to the same furniture ID.");
                first.GetComponent<Collider>().enabled = true;
                var wall = Cube("Wall", new Vector3(0, 0, 1), new Vector3(2, 2, 0.1f));
                Physics.SyncTransforms();
                Expect(caster.FindTarget(ray, 100, null, out _) == null, "A wall blocks furniture behind it.");
                wall.GetComponent<Collider>().isTrigger = true;
                Expect(caster.FindTarget(ray, 100, null, out _) == "chair_a", "Unrelated triggers do not hide furniture.");
                first.GetComponent<Collider>().isTrigger = true;
                Expect(caster.FindTarget(ray, 100, null, out _) == "chair_a", "Registered furniture triggers are supported without changing global physics settings.");
                UnityEngine.Object.DestroyImmediate(wall);
                Expect(caster.FindTarget(ray, 2, null, out _) == null, "Maximum ray distance is respected.");
                Expect(caster.FindTarget(new Ray(root.transform.position, Vector3.right), 100, null, out _) == null, "Empty space has no furniture target.");
                var hand = Cube("Headset or hand collider", new Vector3(0, 0, 1), Vector3.one * 0.1f);
                Physics.SyncTransforms();
                Expect(caster.FindTarget(ray, 100, hand.transform, out _) == "chair_a", "Player rig colliders are excluded.");
                UnityEngine.Object.DestroyImmediate(hand);

                for (var i = 0; i < 40; i++) Cube("Buffer growth fixture", new Vector3(0, 0, 6 + i), Vector3.one * 0.1f);
                Physics.SyncTransforms();
                Expect(caster.FindTarget(ray, 100, null, out _) == "chair_a", "A saturated hit buffer grows without losing nearest-target selection.");

                var panel = new GameObject("Visible HUD", typeof(RectTransform), typeof(Canvas), typeof(Image));
                panel.transform.SetParent(root.transform);
                panel.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var rect = (RectTransform)panel.transform;
                rect.localPosition = new Vector3(0, 0, 1);
                rect.sizeDelta = Vector2.one;
                var graphic = panel.GetComponent<Image>();
                graphic.raycastTarget = false;
                Canvas.ForceUpdateCanvases();
                Expect(caster.IsUiBlocking(ray, 2.5f, panel.transform, null), "Visible non-interactive HUD graphics block furniture gaze without colliders.");
                Expect(!caster.IsUiBlocking(ray, 0.5f, panel.transform, null), "UI behind the target does not block it.");
                graphic.color = Color.clear;
                Expect(!caster.IsUiBlocking(ray, 2.5f, panel.transform, null), "Transparent UI does not block gaze.");
                graphic.color = Color.white;
                panel.SetActive(false);
                Expect(!caster.IsUiBlocking(ray, 2.5f, panel.transform, null), "Inactive UI does not block gaze.");
                panel.SetActive(true);
                rect.rotation = Quaternion.Euler(0, 25, 0);
                Expect(caster.IsUiBlocking(ray, 2.5f, panel.transform, null), "Rotating world-space cards still block gaze.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                SceneManager.SetActiveScene(originalScene);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void CheckControllerLifecycle()
        {
            var root = new GameObject("Gaze controller fixture") { hideFlags = HideFlags.HideAndDontSave };
            root.SetActive(false); // Do not run the application's Awake or touch its session.
            var originalRoom = RoomSpecCatalog.CurrentRoom;
            try
            {
                var controller = root.AddComponent<MemoryPalaceExperimentController>();
                var type = typeof(MemoryPalaceExperimentController);
                void Set(string name, object value) => type.GetField(name, Private).SetValue(controller, value);
                object Call(string name, params object[] args) => type.GetMethod(name, Private).Invoke(controller, args);
                RoomSpecCatalog.SetCurrentRoom(new RoomSpecDefinition { roomId = "gaze_fixture", anchors = Anchors.ToList() });
                Set("enableVrStudyMode", true);
                Set("stage", ExperimentStage.Study);
                Set("studyAwaitingParticipantStart", false);
                var startEvents = 0;
                var endEvents = 0;
                var poseEvents = 0;
                controller.VrStudyRecordingStarted += room => { startEvents++; Expect(room.anchors.Count == 3, "BirdView receives all furniture at recording start."); };
                controller.VrStudyPoseSampled += sample => { poseEvents++; Expect(!sample.trackingValid && !sample.continuous, "Missing XR produces a break, never a fabricated trajectory sample."); };
                controller.VrStudyRecordingEnded += elapsed => endEvents++;
                Call("BeginVrStudyRecording");
                Expect(controller.FurnitureGazeSummaries.Count == 3 && startEvents == 1, "Controller exposes every furniture's live summary.");
                Call("LateUpdate");
                Expect(poseEvents == 1 && controller.FurnitureGazeSummaries.All(s => s.totalLookingSeconds == 0), "No headset cannot silently produce research gaze data.");
                Set("stage", ExperimentStage.Recall);
                Call("LateUpdate");
                Call("LateUpdate");
                Expect(endEvents == 1 && poseEvents == 1, "Leaving learning ends recording exactly once.");
                Set("enableFurnitureGazeRecording", false);
                Call("BeginVrStudyRecording");
                Expect(startEvents == 1, "Recording can be disabled without affecting experiment stages.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                RoomSpecCatalog.SetCurrentRoom(originalRoom);
            }
        }

        private static void Near(double actual, double expected, string message) => Expect(Math.Abs(actual - expected) < 0.000001, message + $" ({actual} vs {expected})");
        private static void Expect(bool pass, string message)
        {
            if (!pass) throw new InvalidOperationException("Furniture gaze: " + message);
            checks++;
        }
    }
}
