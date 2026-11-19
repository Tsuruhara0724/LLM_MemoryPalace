using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml;
using UnityEditor;
using UnityEngine;

namespace MemPalaceLLM.Editor
{
    public static class BirdViewChecks
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int checks;

        [MenuItem("Tools/Memory Palace/Check BirdView Recording")]
        public static void Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Run BirdView checks outside Play Mode.");
            checks = 0;
            CheckSampling();
            CheckLayout();
            CheckDrawingAndExport();
            CheckDisplayFiltering();
            CheckLearningRounds();
            CheckWindowImport();
            CheckLifecycle();
            Debug.Log("BIRDVIEW CHECKS PASSED: " + checks + " assertions; sampling, continuity, layout, direction, export and lifecycle fixtures.");
        }

        private static void CheckSampling()
        {
            var recorder = new BirdViewRecorder();
            recorder.Observe(0, Vector3.zero, Vector3.forward, true, "ready", null);
            Expect(recorder.Data.samples.Count == 0, "No capture outside a recording.");
            recorder.Begin(new BirdViewRecording(), 100, 0.1, 0.25, 1.5f);
            for (var i = 0; i <= 100; i++)
                recorder.Observe(100 + i * 0.01, new Vector3(i * 0.01f, 1.6f, 0), Vector3.back, true, "ready", null);
            Expect(recorder.Data.samples.Count == 11, "100 frame observations produce 10 Hz samples, including the start.");
            Near(recorder.Data.totalDistanceMeters, 1, "Path distance uses world X/Z metres.");
            Near(recorder.Data.validTrackingSeconds, 1, "Valid observation time is independent of export cadence.");
            var last = recorder.Data.samples.Last();
            Expect(last.movementDirection == Vector2.right && last.headForward == Vector3.back, "Movement direction comes from displacement, independently of gaze.");
            recorder.MarkLearningStart(101);
            recorder.Observe(101.02, new Vector3(1, 1.6f, 0), Vector3.left, true, "learning", "desk");
            Expect(recorder.Data.samples.Last().phase == "learning", "A phase change is persisted even between scheduled samples.");
            Expect(recorder.Data.samples.Last().movementDirection == Vector2.zero, "Turning in place is not movement.");
            recorder.Observe(101.05, new Vector3(1.1f, 1.6f, 0), Vector3.forward, true, "learning", "desk");
            recorder.Suspend(101.06, "application_paused", "learning");
            Expect(!recorder.Data.samples.Last().trackingValid, "Suspension records an explicit break.");
            Near(recorder.Data.samples[recorder.Data.samples.Count - 2].elapsedSeconds, 1.05, "The last valid position is flushed before a pause.");
            var distance = recorder.Data.totalDistanceMeters;
            recorder.Observe(110, new Vector3(4, 1.6f, 4), Vector3.forward, true, "learning", null);
            Near(recorder.Data.totalDistanceMeters, distance, "Recovery does not add distance across the gap.");
            var segment = recorder.Data.samples.Last().segmentId;
            recorder.Observe(110.02, new Vector3(8, 1.6f, 4), Vector3.forward, true, "learning", null);
            Expect(recorder.Data.samples.Last().segmentId == segment + 1 && recorder.Data.samples.Last().breakReason == "position_jump", "Teleport-like displacement starts a new path.");
            Near(recorder.Data.totalDistanceMeters, distance, "Position jumps are excluded from walking distance.");
            recorder.Observe(112, new Vector3(8, 1.6f, 4.2f), Vector3.forward, true, "review", null);
            Expect(recorder.Data.samples.Last().breakReason == "sample_gap", "Long observation gaps are not connected.");
            recorder.MarkLearningEnd(112.1);
            recorder.Observe(112.1, new Vector3(8, 1.6f, 4.3f), Vector3.forward, true, "recall", null);
            recorder.Observe(112.2, new Vector3(float.NaN, 1, 0), Vector3.forward, true, "recall", null);
            Expect(!recorder.Data.samples.Last().trackingValid, "Non-finite poses cannot contaminate the map.");
            var count = recorder.Data.samples.Count;
            recorder.Observe(112.3, Vector3.zero, Vector3.forward, false, "recall", null);
            Expect(recorder.Data.samples.Count == count, "Repeated invalid frames do not inflate the recording.");
            recorder.End(113, true);
            recorder.End(120, true);
            Near(recorder.Data.durationSeconds, 13, "Stopping is idempotent and preserves the VR duration.");
            Near(recorder.Data.learningStartSeconds, 1, "Gaze-to-trajectory time alignment has an explicit learning offset.");
            Near(recorder.Data.learningEndSeconds, 12.1, "The end of learning remains separate from the end of VR.");
            Expect(recorder.Data.completed && recorder.Data.samples.Any(s => s.phase == "recall"), "Recording covers VR assessment after learning.");
            var snapshot = recorder.Snapshot();
            recorder.Begin(new BirdViewRecording(), 200, 0.1, 0.25, 1.5f);
            Expect(recorder.Data.samples.Count == 0 && snapshot.samples.Count > 0 && snapshot.completed, "Reset does not mutate a prior export.");
        }

        private static void CheckLayout()
        {
            var root = new GameObject("BirdView layout fixture") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                root.transform.SetPositionAndRotation(new Vector3(3, 0, 4), Quaternion.Euler(0, 90, 0));
                var model = GameObject.CreatePrimitive(PrimitiveType.Cube);
                model.transform.SetParent(root.transform, false);
                model.transform.localScale = new Vector3(2, 1, 1);
                var footprint = BirdViewLayout.FurnitureFootprint(root.transform);
                Near(footprint.Max(p => p.x) - footprint.Min(p => p.x), 1, "Rotated furniture uses the actual model width.");
                Near(footprint.Max(p => p.y) - footprint.Min(p => p.y), 2, "Rotated furniture uses the actual model depth.");
                Near(footprint.Average(p => p.x), 3, "Furniture world position is retained.");
                Near(footprint.Average(p => p.y), 4, "World Z projects to the second 2D coordinate.");
                var room = DemoRoom();
                room.anchors[0].scale = Vector3.one * 50; // Deliberately wrong JSON scale: use rendered geometry.
                var layout = BirdViewLayout.Capture(room, new Dictionary<string, Transform> { [room.anchors[0].id] = root.transform });
                var furniture = layout.layout.First(i => i.kind == "furniture");
                Near(furniture.vertices.Max(p => p.x) - furniture.vertices.Min(p => p.x), 1, "Renderer geometry wins over a prefab's nominal anchor scale.");
                Expect(layout.layout.Count(i => i.kind == "furniture") == room.anchors.Count, "Unassigned furniture is included.");
                Expect(layout.layout.All(i => i.id != "ceiling") && layout.layout.Any(i => i.kind == "floor"), "Ceilings do not obscure the top-down room plan.");
                var tilted = BirdViewLayout.ProjectBounds(new Bounds(Vector3.zero, Vector3.one), Matrix4x4.Rotate(Quaternion.Euler(20, 35, 10)));
                Expect(tilted.Length >= 4 && tilted.Length <= 6, "Tilted furniture produces a finite projected convex hull.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void CheckDrawingAndExport()
        {
            var data = DemoRecording();
            var canvas = new SpyCanvas();
            BirdViewDrawing.Draw(canvas, data, 1200, 900);
            Expect(canvas.circles == 2 && canvas.labels.Contains("START") && canvas.labels.Contains("END"), "Map contains circular user and start markers with labels.");
            Expect(canvas.routeSegments == 2, "Tracking gaps create separate polylines.");
            Expect(canvas.routeWidth == 2.5f && canvas.movementArrows > 0, "Route uses readable thicker lines and movement arrows.");
            var early = new SpyCanvas();
            BirdViewDrawing.Draw(early, data, 1200, 900, 0.5);
            Expect(!early.labels.Contains("END") && early.routeSegments < canvas.routeSegments, "Replay hides future route samples.");
            var empty = new SpyCanvas();
            BirdViewDrawing.Draw(empty, new BirdViewRecording(), 620, 500);
            Expect(empty.labels.Contains("Waiting for a valid headset position"), "No-data sessions render a clear empty state.");

            var export = new ExperimentSessionExport { participantId = "test", sessionId = "A<&B", birdView = data };
            var oldCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
                var svg = BirdViewDrawing.BuildSvg(data, export.sessionId);
                new XmlDocument().LoadXml(svg);
                Expect(svg.Contains("A&lt;&amp;B") && !svg.Contains("NaN"), "SVG is valid XML with escaped session text and finite geometry.");
                var csv = BirdViewRecorder.BuildCsv(export);
                var rows = csv.TrimEnd().Split('\n');
                Expect(rows.All(row => row.Split(',').Length == 18), "Valid and invalid CSV rows have the same field count, including learning_round.");
                Expect(csv.Contains("0.100000") && rows.Length == data.samples.Count + 1, "CSV is invariant and includes interruption markers.");
                var json = JsonUtility.ToJson(export);
                var restored = JsonUtility.FromJson<ExperimentSessionExport>(json);
                Expect(restored.birdView.samples.Count == data.samples.Count && restored.birdView.layout.Count == data.layout.Count, "JSON round-trip retains trajectory and room plan.");
            }
            finally { CultureInfo.CurrentCulture = oldCulture; }
        }

        private static void CheckDisplayFiltering()
        {
            var raw = new List<Vector2>();
            for (var i = 0; i <= 100; i++) raw.Add(new Vector2(i * 0.03f, i % 2 == 0 ? 0 : 0.02f));
            var simplified = BirdViewDrawing.SimplifyPath(raw, BirdViewDrawing.DisplayToleranceMeters);
            Expect(simplified.Count == 2 && raw.Count == 101, "Small headset wobble is removed only in the display.");
            Expect(simplified[0] == raw[0] && simplified.Last() == raw.Last(), "Simplification preserves both endpoints.");
            var turn = BirdViewDrawing.SimplifyPath(new[] { Vector2.zero, Vector2.right, Vector2.right * 2,
                new Vector2(2, 1), new Vector2(2, 2) }, 0.08f);
            Expect(turn.Count == 3 && turn[1] == Vector2.right * 2, "Meaningful corners remain in the simplified path.");
            var data = DemoRecording();
            var before = JsonUtility.ToJson(data);
            var clean = new SpyCanvas();
            var all = new SpyCanvas();
            var recent = new SpyCanvas();
            BirdViewDrawing.Draw(clean, data, 1200, 900);
            BirdViewDrawing.Draw(all, data, 1200, 900, double.PositiveInfinity,
                new BirdViewDisplayOptions { simplifyPath = false });
            BirdViewDrawing.Draw(recent, data, 1200, 900, double.PositiveInfinity,
                new BirdViewDisplayOptions { recentSeconds = 1, showArrows = false });
            Expect(clean.routePoints < all.routePoints, "Clean view reduces rendered points compared to raw mode.");
            Expect(recent.routeSegments == 1 && recent.routePoints < all.routePoints, "Recent-time view hides older routes without connecting separate segments.");
            Expect(recent.movementArrows == 0, "Direction arrows can be hidden.");
            Expect(clean.movementArrows <= 5, "Direction arrows are sparse for a short room traversal.");
            Expect(clean.labels.Contains("FURNITURE") && clean.labels.Contains("1  Desk"), "Furniture labels are in a numbered key by default.");
            Expect(JsonUtility.ToJson(data) == before, "Display options never change original trajectory or research distance.");
        }

        private static void CheckLearningRounds()
        {
            var recorder = new BirdViewRecorder();
            recorder.Begin(new BirdViewRecording(), 0, .1, .25, 1.5f, true);
            recorder.Observe(0, Vector3.zero, Vector3.forward, true, "learning", null, 1);
            recorder.Observe(.05, Vector3.right * .05f, Vector3.forward, true, "learning", null, 1);
            recorder.Observe(.06, Vector3.right * .06f, Vector3.forward, true, "learning", null, 2);
            Expect(recorder.Data.samples.Count == 3 && recorder.Data.samples[1].learningRound == 1 &&
                recorder.Data.samples[2].learningRound == 2, "Round changes preserve both boundary samples even between recording ticks.");
            Near(recorder.Data.samples[1].elapsedSeconds, .05, "The last first-round sample is retained.");
            Near(recorder.Data.totalDistanceMeters, .06, "Labelling a new round does not discard continuous raw distance.");
            var json = JsonUtility.ToJson(recorder.Snapshot());
            var restored = JsonUtility.FromJson<BirdViewRecording>(json);
            Expect(restored.recordsLearningRounds && restored.samples.Last().learningRound == 2, "Round labels survive JSON export and import.");
            var csv = BirdViewRecorder.BuildCsv(new ExperimentSessionExport { birdView = restored });
            Expect(csv.Split('\n')[0].EndsWith(",learning_round") && csv.TrimEnd().EndsWith(",2"), "CSV includes an explicit round column.");

            var data = BirdViewLayout.Capture(DemoRoom(), null);
            data.started = data.completed = data.recordsLearningRounds = true;
            data.durationSeconds = 7;
            var rounds = new[] { 1, 1, 2, 2, 0, 0, 1, 1 };
            for (var i = 0; i < rounds.Length; i++) data.samples.Add(new BirdViewSample
            { elapsedSeconds = i, trackingValid = true, segmentId = 0, position = new Vector3(i, 1.6f, 0),
                learningRound = rounds[i], phase = rounds[i] == 0 ? "review" : "learning" });
            var before = JsonUtility.ToJson(data);
            var all = new SpyCanvas();
            var first = new SpyCanvas();
            var second = new SpyCanvas();
            var firstOptions = new BirdViewDisplayOptions { roundFilter = BirdViewRoundFilter.Round1 };
            var secondOptions = new BirdViewDisplayOptions { roundFilter = BirdViewRoundFilter.Round2 };
            BirdViewDrawing.Draw(all, data, 1200, 900);
            BirdViewDrawing.Draw(first, data, 1200, 900, double.PositiveInfinity, firstOptions);
            BirdViewDrawing.Draw(second, data, 1200, 900, double.PositiveInfinity, secondOptions);
            Expect(all.routeColors.Contains(BirdViewDrawing.RoundOneColor) && all.routeColors.Contains(BirdViewDrawing.RoundTwoColor) &&
                all.routeColors.Contains(BirdViewDrawing.OtherPhaseColor), "Total view distinguishes both rounds from other phases.");
            Expect(first.routeColors.Count == 2 && first.routeColors.All(c => c == BirdViewDrawing.RoundOneColor),
                "Round-one filtering hides round two and review, without joining across omitted samples.");
            Expect(second.routeColors.Count == 1 && second.routeColors[0] == BirdViewDrawing.RoundTwoColor,
                "Round-two filtering renders only its orange path.");
            Expect(first.labels.Contains("START R1") && second.labels.Contains("START R2") && second.labels.Contains("LAST R2"),
                "Filtered markers belong to the selected round, not the whole session.");
            Near(BirdViewDrawing.DisplayedDistance(data, double.PositiveInfinity, firstOptions), 2, "Round-one distance does not include hidden connecting paths.");
            Near(BirdViewDrawing.DisplayedDistance(data, double.PositiveInfinity, secondOptions), 1, "Round-two distance uses only its samples.");
            var early = new SpyCanvas();
            BirdViewDrawing.Draw(early, data, 1200, 900, 1, secondOptions);
            Expect(early.routeColors.Count == 0 && early.circles == 0, "Replay cannot expose the second round before it starts.");
            var recent = new SpyCanvas();
            BirdViewDrawing.Draw(recent, data, 1200, 900, double.PositiveInfinity,
                new BirdViewDisplayOptions { roundFilter = BirdViewRoundFilter.Round1, recentSeconds = 1 });
            Expect(recent.routeColors.Count == 1, "Round selection composes with the recent-time window.");
            Expect(JsonUtility.ToJson(data) == before, "Round filters and colours never modify research samples.");
            var svg = BirdViewDrawing.BuildSvg(data, "two-round fixture", double.PositiveInfinity, secondOptions);
            var document = new XmlDocument(); document.LoadXml(svg);
            var ns = new XmlNamespaceManager(document.NameTable); ns.AddNamespace("s", "http://www.w3.org/2000/svg");
            var svgRoutes = document.SelectNodes("//s:polyline[@stroke-width='2.5']", ns).Cast<XmlNode>()
                .Where(n => new[] { BirdViewDrawing.RoundOneColor, BirdViewDrawing.RoundTwoColor, BirdViewDrawing.OtherPhaseColor }.Contains(n.Attributes["stroke"].Value));
            Expect(svgRoutes.Any() && svgRoutes.All(n => n.Attributes["stroke"].Value == BirdViewDrawing.RoundTwoColor),
                "SVG export respects the selected round, including its colour.");
            var legacy = JsonUtility.FromJson<BirdViewRecording>("{\"schemaVersion\":1,\"started\":true,\"samples\":[]}");
            var legacyCanvas = new SpyCanvas();
            BirdViewDrawing.Draw(legacyCanvas, legacy, 1200, 900, double.PositiveInfinity, firstOptions);
            Expect(!BirdViewDrawing.HasRoundLabels(legacy) && legacyCanvas.labels.Contains("Round labels unavailable in this recording"),
                "Old archives are not assigned guessed round boundaries.");
        }

        private static void CheckWindowImport()
        {
            var path = Path.Combine(Path.GetTempPath(), "birdview-check-" + Guid.NewGuid().ToString("N") + ".json");
            var window = ScriptableObject.CreateInstance<BirdViewWindow>();
            var restored = ScriptableObject.CreateInstance<BirdViewWindow>();
            try
            {
                var recording = DemoRecording();
                File.WriteAllText(path, JsonUtility.ToJson(new ExperimentSessionExport { sessionId = "synthetic-import", birdView = recording,
                    furnitureGazeSegments = new List<FurnitureGazeSegment> {
                        new() { anchorId = "chair", durationSeconds = 1.2 }, new() { anchorId = "chair", durationSeconds = 0.8 }
                    } }));
                window.LoadRecording(path);
                var dataField = typeof(BirdViewWindow).GetField("cached", Private);
                var imported = (BirdViewRecording)dataField.GetValue(window);
                Expect(imported.samples.Count == recording.samples.Count, "The window loads a complete exported session JSON.");
                Expect(!(bool)typeof(BirdViewWindow).GetField("followLive", Private).GetValue(window), "Import switches to replay instead of replacing data with the live session.");
                var totalsField = typeof(BirdViewWindow).GetField("gazeTotals", Private);
                var totals = (List<FurnitureGazeSummary>)totalsField.GetValue(window);
                Expect(totals.Count == 5 && totals.Find(row => row.anchorId == "chair").totalLookingSeconds == 2,
                    "The table rebuilds total gaze from imported segments and includes unseen furniture.");
                Expect(totals.Find(row => row.anchorId == "chair").furnitureLabel == "Chair",
                    "A segments-only import recovers furniture names from the plan.");
                EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(window), restored);
                var recovered = (BirdViewRecording)dataField.GetValue(restored);
                Expect(recovered.started && recovered.samples.Count == recording.samples.Count, "Loaded trajectories survive Editor window serialization.");
                Expect(((List<FurnitureGazeSummary>)totalsField.GetValue(restored)).Find(row => row.anchorId == "chair").totalLookingSeconds == 2,
                    "Imported totals survive Editor window serialization.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(window);
                UnityEngine.Object.DestroyImmediate(restored);
                if (File.Exists(path)) File.Delete(path);
            }
        }

        private static void CheckLifecycle()
        {
            var root = new GameObject("BirdView controller fixture") { hideFlags = HideFlags.HideAndDontSave };
            root.SetActive(false);
            var originalRoom = RoomSpecCatalog.CurrentRoom;
            try
            {
                var controller = root.AddComponent<MemoryPalaceExperimentController>();
                var type = typeof(MemoryPalaceExperimentController);
                // These checks cover seated controller movement; standing is the default (VR-08).
                var movementField = type.GetField("vrStudyMovement", Private);
                movementField.SetValue(controller, Enum.Parse(movementField.FieldType, "ControllerSeated"));
                void Set(string name, object value) => type.GetField(name, Private).SetValue(controller, value);
                object Call(string name, params object[] arguments) => type.GetMethod(name, Private).Invoke(controller, arguments);
                RoomSpecCatalog.SetCurrentRoom(DemoRoom());
                Set("roomRoot", root.transform);
                Set("enableVrStudyMode", true);
                Set("stage", ExperimentStage.Study);
                Set("studyAwaitingParticipantStart", true);
                Set("enableFurnitureGazeRecording", false);
                Call("EnsureBirdViewRecording", Time.realtimeSinceStartupAsDouble);
                Expect(controller.IsBirdViewRecording && controller.BirdViewData.learningStartSeconds < 0, "BirdView starts before Start Learning, independently of gaze recording.");
                var data = controller.BirdViewData;
                Call("LateUpdate");
                Expect(data.samples.Count == 1 && data.samples[0].phase == "ready" && !data.samples[0].trackingValid, "Waiting without XR does not fabricate an origin point.");
                var recorder = (BirdViewRecorder)type.GetField("birdViewRecorder", Private).GetValue(controller);
                recorder.Observe(Time.realtimeSinceStartupAsDouble, Vector3.one, Vector3.forward, true, "ready", null);
                Call("OnApplicationFocus", false);
                Expect(data.samples.Last().trackingValid && (bool)type.GetField("researchApplicationFocused", Private).GetValue(controller),
                    "Moving Editor focus to BirdView does not interrupt an otherwise valid headset recording.");
                Set("studyAwaitingParticipantStart", false);
                Set("enableVoiceGuidance", true);
                Expect((int)Call("BirdViewLearningRound") == 1, "Runtime labels the furniture-cue pass as round one.");
                Set("voiceRouteInitialPassCompleted", true);
                Expect((int)Call("BirdViewLearningRound") == 2, "Runtime labels the Spanish-word pass as round two.");
                Set("voiceRouteSpanishPassCompleted", true);
                Expect((int)Call("BirdViewLearningRound") == 0, "Review and missing-snapshot work are outside the two required rounds.");
                Set("voiceRouteInitialPassCompleted", false); Set("voiceRouteSpanishPassCompleted", false);
                Call("BeginVrStudyRecording");
                Expect(ReferenceEquals(data, controller.BirdViewData) && data.learningStartSeconds >= 0, "Start Learning preserves readiness trajectory and marks the shared clock.");
                Call("EndVrStudyRecording", true);
                Set("stage", ExperimentStage.Recall);
                Call("LateUpdate");
                Expect(controller.IsBirdViewRecording && data.learningEndSeconds >= 0, "Leaving learning does not stop the VR trajectory.");
                Call("SuspendVrStudyRecording", "vr_runtime_cleared");
                Call("EnsureBirdViewRecording", Time.realtimeSinceStartupAsDouble);
                Expect(ReferenceEquals(data, controller.BirdViewData), "VR rig reinitialization cannot erase previous trajectory.");
                Call("EndBirdViewRecording", true);
                Expect(!controller.IsBirdViewRecording && data.completed, "VR completion finalizes the trajectory.");
                Call("EnsureBirdViewRecording", Time.realtimeSinceStartupAsDouble);
                Expect(!controller.IsBirdViewRecording, "Finished sessions cannot silently restart.");
                Set("birdViewRecorder", new BirdViewRecorder());
                Set("vignetteTestActive", true);
                Call("EnsureBirdViewRecording", Time.realtimeSinceStartupAsDouble);
                Expect(!controller.BirdViewData.started, "The unrelated vignette experiment is excluded.");
                Set("roomRoot", null); // The controller does not own this test fixture.
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                RoomSpecCatalog.SetCurrentRoom(originalRoom);
            }
        }

        public static RoomSpecDefinition DemoRoom() => new()
        {
            roomId = "synthetic_birdview_demo", roomName = "Synthetic room — BirdView preview",
            environmentPrimitives = new List<RoomPrimitiveDefinition>
            {
                new() { id = "floor", label = "Floor", position = Vector3.zero, scale = new Vector3(8, 0.1f, 6) },
                new() { id = "wall_back", position = new Vector3(0, 1.5f, 3), scale = new Vector3(8, 3, 0.15f) },
                new() { id = "wall_left", position = new Vector3(-4, 1.5f, 0), scale = new Vector3(0.15f, 3, 6) },
                new() { id = "ceiling", position = new Vector3(0, 3, 0), scale = new Vector3(8, 0.1f, 6) }
            },
            anchors = new List<AnchorDefinition>
            {
                new() { id = "desk", label = "Desk", position = new Vector3(-2.7f, 0.5f, 1.8f), scale = new Vector3(1.5f, 1, 0.8f) },
                new() { id = "chair", label = "Chair", position = new Vector3(-2.4f, 0.4f, 0.6f), scale = new Vector3(0.6f, 1, 0.6f), rotationEuler = new Vector3(0, 25, 0) },
                new() { id = "shelf", label = "Bookshelf", position = new Vector3(2.3f, 1, 2.3f), scale = new Vector3(2, 2, 0.5f) },
                new() { id = "sofa", label = "Sofa", position = new Vector3(2.7f, 0.5f, -0.5f), scale = new Vector3(2, 1, 0.9f), rotationEuler = new Vector3(0, 90, 0) },
                new() { id = "table", label = "Table", position = new Vector3(0.6f, 0.5f, -0.5f), scale = new Vector3(1, 1, 1.2f) }
            }
        };

        public static BirdViewRecording DemoRecording()
        {
            var recorder = new BirdViewRecorder();
            recorder.Begin(BirdViewLayout.Capture(DemoRoom(), null), 0, 0.1, 0.25, 1.5f);
            var points = new[] { new Vector3(-2.5f, 1.6f, -2.2f), new Vector3(-1.3f, 1.6f, -0.6f),
                new Vector3(-1.1f, 1.6f, 1.4f), new Vector3(0.7f, 1.6f, 1.6f), new Vector3(1.4f, 1.6f, 0.6f) };
            var time = 0.0;
            for (var i = 0; i < points.Length - 1; i++)
                for (var step = 0; step < 20; step++)
                {
                    recorder.Observe(time, Vector3.Lerp(points[i], points[i + 1], step / 20f), Vector3.forward, true, "learning", null);
                    time += 0.1;
                }
            recorder.Suspend(time, "tracking_unavailable", "learning");
            time += 2;
            for (var i = 0; i < 20; i++)
            {
                recorder.Observe(time, new Vector3(1.7f - i * 0.025f, 1.6f, -1.4f - i * 0.03f), Vector3.right, true, "recall", null);
                time += 0.1;
            }
            recorder.End(time, true);
            return recorder.Snapshot();
        }

        public static string WritePreview(string folder)
        {
            Directory.CreateDirectory(folder);
            var export = new ExperimentSessionExport { participantId = "SYNTHETIC", sessionId = "birdview-preview", birdView = DemoRecording() };
            File.WriteAllText(Path.Combine(folder, "birdview-preview.svg"), BirdViewDrawing.BuildSvg(export.birdView, export.sessionId));
            File.WriteAllText(Path.Combine(folder, "birdview-preview.json"), JsonUtility.ToJson(export, true));
            return Path.Combine(folder, "birdview-preview.svg");
        }

        private sealed class SpyCanvas : IBirdViewCanvas
        {
            public int circles, routeSegments, movementArrows, routePoints;
            public float routeWidth;
            public readonly List<string> labels = new();
            public readonly List<string> routeColors = new();
            public void Polygon(Vector2[] points, string fill, string stroke, float width) { }
            public void Circle(Vector2 center, float radius, string fill, string stroke, float width) => circles++;
            public void Text(Vector2 point, string text, string color, int size, bool centered = false) => labels.Add(text);
            public void Line(Vector2[] points, string color, float width)
            {
                if (width == 2.5f && (color == BirdViewDrawing.RoundOneColor || color == BirdViewDrawing.RoundTwoColor || color == BirdViewDrawing.OtherPhaseColor))
                    routeColors.Add(color);
                if (color == "#2563eb" && width == 2.5f) { routeSegments++; routeWidth = width; routePoints += points.Length; }
                if (color == "#2563eb" && width == 2f && points.Length == 3) movementArrows++;
            }
        }

        private static void Near(double actual, double expected, string message) => Expect(Math.Abs(actual - expected) < 0.00001, message + $" ({actual} vs {expected})");
        private static void Expect(bool pass, string message)
        {
            if (!pass) throw new InvalidOperationException("BirdView: " + message);
            checks++;
        }
    }
}
