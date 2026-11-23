using System;
using System.Linq;
using System.Reflection;
using Oculus.Interaction;
using Oculus.Interaction.Locomotion;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MemPalaceLLM.Editor
{
    public static class VignetteTestChecks
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int checks;

        [MenuItem("Tools/Memory Palace/Check Vignette Test")]
        public static void Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Run outside Play Mode.");
            checks = 0;
            foreach (var direction in new[] { VignetteSweepDirection.Narrowing, VignetteSweepDirection.Widening })
            {
                var s = new VignetteTestSession(direction, 140f, 20f);
                Check(!s.Mark(), "Ready cannot record responses.");
                s.Start();
                var expected = direction == VignetteSweepDirection.Narrowing
                    ? Enumerable.Range(1, 10).ToArray() : Enumerable.Range(1, 10).Reverse().ToArray();
                for (var round = 1; round <= 2; round++)
                {
                    if (round == 2)
                    {
                        Check(s.State == VignetteTestPhase.Running, "Round two starts immediately, without a rest or countdown.");
                    }
                    for (var step = 0; step < 10; step++)
                    {
                        Check(s.round == round && s.Level == expected[step], "Both orders replay exactly the same ten levels.");
                        s.Tick(14f);
                        Check(s.Level == expected[step], "A level does not advance before 15 seconds.");
                        if (step == 3 || step == 5)
                        {
                            Check(s.Mark() && s.Mark(), "Every press is accepted for feedback, even a repeated level.");
                            Check(s.levelSeconds == 14f && s.Level == expected[step], "Marking neither changes the level nor resets its clock.");
                        }
                        s.Tick(1f);
                    }
                    Check(s.selectedLevels[round - 1].SequenceEqual(new[] { expected[3], expected[5] }),
                        "All acceptable levels are retained, without replacement, ranking or duplicate levels.");
                }
                Check(s.State == VignetteTestPhase.Complete && s.round == 2, "Exactly two rounds complete after twenty 15-second levels.");
                Check(s.selectedLevels.Sum(levels => levels.Count) == 4 && !s.Mark(), "All marked levels survive completion; completed tests reject new marks.");
                Check(s.fovLevels[0] == 140f && s.fovLevels[9] == 20f, "Level numbers always identify the same angular values.");
                for (var level = 1; level < 10; level++)
                    Check(Mathf.Approximately(s.fovLevels[level - 1] - s.fovLevels[level], 120f / 9f), "The angular apertures are evenly spaced.");

                var csv = (string)typeof(MemoryPalaceExperimentController).GetMethod("VignetteResultCsv", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { s, "P,\"demo\"" });
                var rows = csv.TrimEnd('\n').Split('\n');
                Check(rows.Length == 3 && rows[0] == "participant,direction,round,selected_levels,user_fov_degrees",
                    "Only a header and two simple per-round result rows are stored.");
                Check(rows[1].StartsWith("\"P,\"\"demo\"\"\"," + direction + ",1,") &&
                      rows[1].Contains(string.Join(";", s.selectedLevels[0])), "CSV escapes participant IDs and retains all selected levels.");
                s.Abort();
                Check(s.State == VignetteTestPhase.Complete, "Returning from completion does not change its state.");
            }
            var paused = new VignetteTestSession(VignetteSweepDirection.Narrowing, 140f, 20f);
            paused.Start();
            paused.Tick(6f);
            paused.Start();
            Check(paused.State == VignetteTestPhase.Running && paused.levelSeconds == 6f,
                "Pressing start again does not pause or reset an active test.");
            paused.Pause();
            paused.Tick(50f);
            Check(paused.levelSeconds == 6f && !paused.Mark(), "Pause freezes timing and suppresses marks.");
            paused.Resume();
            paused.Tick(2f);
            paused.Mark();
            paused.Abort();
            Check(paused.State == VignetteTestPhase.Aborted && paused.selectedLevels[0].SequenceEqual(new[] { 1 }) &&
                  paused.selectedLevels[1].Count == 0, "An early exit retains choices without inventing later responses.");
            Check(!paused.Mark(), "Aborted sessions reject new marks.");

            var host = new GameObject("Vignette checks");
            try
            {
                var controller = host.AddComponent<MemoryPalaceExperimentController>();
                var instructions = (string)controller.GetType().GetField("VignetteTestInstructions", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();
                var lines = instructions.Split('\n');
                Check(lines.Length == 3 && lines[0] == "10 levels × 15 seconds × 2 rounds" &&
                      lines[1].StartsWith("Trigger:") && lines[2].StartsWith("Mark ALL levels"),
                    "Instructions contain only the requested three lines.");
                var uiRoot = new GameObject("UI fixture", typeof(RectTransform), typeof(Canvas), typeof(MemoryPalaceSceneUiView));
                uiRoot.transform.SetParent(host.transform);
                var source = new GameObject("Setup_Researcher", typeof(RectTransform), typeof(Image), typeof(Button));
                source.transform.SetParent(uiRoot.transform, false);
                var label = new GameObject("Original label", typeof(RectTransform), typeof(Text));
                label.transform.SetParent(source.transform, false);
                label.GetComponent<Text>().text = "Researcher settings";
                var view = uiRoot.GetComponent<MemoryPalaceSceneUiView>();
                view.AssignSceneReferences(uiRoot.GetComponent<Canvas>(), uiRoot);
                controller.GetType().GetField("editableSceneUi", Private).SetValue(controller, view);
                var addEntry = controller.GetType().GetMethod("AddVignetteTestEntryButton", Private);
                addEntry.Invoke(controller, null);
                addEntry.Invoke(controller, null);
                Check(uiRoot.GetComponentsInChildren<Button>().Length == 2 &&
                      uiRoot.transform.Find("Setup_VignetteTest").GetComponentInChildren<Text>().text == "Vignette Test",
                    "The main page gets exactly one separate Vignette Test entry.");
                Check(label.GetComponent<Text>().text == "Researcher settings", "The existing researcher entry remains unchanged.");

                var edge = controller.GetType().GetMethod("VignettePressEdge", BindingFlags.Static | BindingFlags.NonPublic);
                var args = new object[] { true, false };
                Check((bool)edge.Invoke(null, args), "The trigger's down edge is accepted.");
                args[0] = true;
                Check(!(bool)edge.Invoke(null, args), "A held trigger does not repeat.");
                args[0] = false;
                edge.Invoke(null, args);
                args[0] = true;
                Check((bool)edge.Invoke(null, args), "Releasing then pressing creates a new mark.");

                var camera = new GameObject("Diagnostic camera").AddComponent<Camera>();
                camera.transform.SetParent(host.transform);
                camera.fieldOfView = 90f;
                camera.aspect = 1.2f;
                CheckCompletionPanel(controller, camera, host.transform);
                var max = (float)controller.GetType().GetMethod("CalculateFullVignetteFov", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { camera, 5f });
                Check(max > 120f && max < 150f, "The full-view endpoint covers image corners plus feather; it is not capped at 90.");
                var sample = Resources.Load<TextAsset>("VignetteTest/test_room");
                Check(sample != null, "The frozen room resource is available.");
                var room = JsonUtility.FromJson<RoomSpecDefinition>(sample.text);
                Check(room.anchors.Count == 12 && room.environmentPrimitives.Count == 324, "TEST01's room geometry remains intact.");
                Check(!sample.text.Contains("mnemonicItems") && !sample.text.Contains("storySession") &&
                      !sample.text.Contains("participantId"), "The room resource carries no study answers or participant identity.");

                var rigObject = new GameObject("Rig");
                rigObject.transform.SetParent(host.transform);
                var rig = rigObject.AddComponent<OVRCameraRig>();
                var chosen = new GameObject("Study mask").AddComponent<TunnelingEffect>();
                chosen.transform.SetParent(host.transform);
                var other = new GameObject("SDK mask").AddComponent<TunnelingEffect>();
                other.transform.SetParent(rig.transform);
                var driver = other.gameObject.AddComponent<LocomotionTunneling>();
                var wall = other.gameObject.AddComponent<WallPenetrationTunneling>();
                controller.GetType().GetField("metaCameraRig", Private).SetValue(controller, rig);
                controller.GetType().GetField("metaComfortVignette", Private).SetValue(controller, chosen);
                controller.GetType().GetMethod("AcquireExclusiveMetaVignette", Private).Invoke(controller, null);
                Check(chosen.enabled && !other.enabled && !driver.enabled && !wall.enabled,
                    "Only duplicate masks and their writers are suppressed; the study mask and Rig remain active.");
                controller.GetType().GetMethod("ReleaseExclusiveMetaVignette", Private).Invoke(controller, null);
                Check(other.enabled && driver.enabled && wall.enabled, "Cleanup restores the SDK component states.");
                other.enabled = false;
                driver.enabled = false;
                controller.GetType().GetMethod("AcquireExclusiveMetaVignette", Private).Invoke(controller, null);
                controller.GetType().GetMethod("ReleaseExclusiveMetaVignette", Private).Invoke(controller, null);
                Check(!other.enabled && !driver.enabled && wall.enabled, "Cleanup also preserves components initially disabled by the researcher.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
            Debug.Log($"VIGNETTE TEST CHECK PASSED: {checks}; synthetic offline fixtures, no result files or scene writes.");
        }

        private static void Check(bool pass, string message)
        {
            checks++;
            if (!pass) throw new InvalidOperationException(message);
        }

        private static void CheckCompletionPanel(MemoryPalaceExperimentController controller, Camera camera, Transform parent)
        {
            var type = controller.GetType();
            var session = new VignetteTestSession(VignetteSweepDirection.Narrowing, 140f, 20f);
            session.Start();
            for (var i = 0; i < 20; i++) session.Tick(15f);
            type.GetField("runtimeCamera", Private).SetValue(controller, camera);
            type.GetField("vignetteTestSession", Private).SetValue(controller, session);
            type.GetMethod("BuildVignetteTestHeadsetPanel", Private).Invoke(controller, null);
            var panel = (GameObject)type.GetField("vignetteTestPanel", Private).GetValue(controller);
            panel.transform.SetParent(parent, false);
            try
            {
                camera.transform.rotation = Quaternion.Euler(35f, 40f, 5f);
                type.GetMethod("UpdateVignetteTestPanel", Private).Invoke(controller, null);
                var text = panel.GetComponentInChildren<Text>().text;
                Check(panel.activeSelf && text.StartsWith("Vignette Test complete"), "Completion keeps a visible end message in VR.");
                Check(text.Contains("You can now remove the headset.") && !text.Contains("A: Start") && !text.Contains("Trigger:"),
                    "The end message replaces the test instructions without introducing new controller actions.");
                var direction = (panel.transform.position - camera.transform.position).normalized;
                Check(Vector3.Dot(direction, camera.transform.forward) > 0.999f,
                    "The end message stays centered even when the participant looks downward.");
                Check(panel.GetComponent<Canvas>().worldCamera == camera &&
                      ReferenceEquals(type.GetField("runtimeCamera", Private).GetValue(controller), camera),
                    "The completion UI preserves the same VR camera.");
                session.Start();
                session.Tick(15f);
                Check(session.State == VignetteTestPhase.Complete && !session.Mark(), "The completed test cannot restart or accept further marks.");
            }
            finally
            {
                type.GetField("vignetteTestPanel", Private).SetValue(controller, null);
                type.GetField("vignetteTestPanelText", Private).SetValue(controller, null);
                type.GetField("vignetteTestSession", Private).SetValue(controller, null);
                camera.transform.rotation = Quaternion.identity;
            }
        }

        public static void RunBatch()
        {
            try { Run(); EditorApplication.Exit(0); }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}
