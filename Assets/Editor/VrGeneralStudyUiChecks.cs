using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MemPalaceLLM.Editor
{
    public static class VrGeneralStudyUiChecks
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int checks;

        [MenuItem("Tools/Memory Palace/Check General VR Study UI")]
        public static void Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Run outside Play Mode.");
            checks = 0;
            var root = new GameObject("General study UI checks") { hideFlags = HideFlags.HideAndDontSave };
            MemoryPalaceExperimentController controller = null;
            try
            {
                var cameraRoot = new GameObject("HUD check camera", typeof(Camera));
                cameraRoot.transform.SetParent(root.transform);
                var camera = cameraRoot.GetComponent<Camera>();
                camera.enabled = false;
                controller = root.AddComponent<MemoryPalaceExperimentController>();
                Set(controller, "runtimeCamera", camera);
                Set(controller, "vrWorldUiRoot", root.transform);
                Set(controller, "stage", ExperimentStage.Study);
                Set(controller, "enableVrStudyMode", true);
                Set(controller, "vrHeadTrackingActive", true);
                Set(controller, "studyAwaitingParticipantStart", true);
                Set(controller, "enableVoiceGuidance", false);
                Set(controller, "currentItems", new List<MnemonicItemData>
                {
                    new MnemonicItemData { word = "estrella", meaning = "star", anchorId = "check_desk", anchorLabel = "Desk" },
                    new MnemonicItemData { word = "espejo", meaning = "mirror", anchorId = "check_chair", anchorLabel = "Chair" }
                });
                Call(controller, "BuildVrPersistentStudyHud");
                Call(controller, "BuildVrStudyStartGate");
                var hud = (VrStudyHudView)Get(controller, "vrStudyHud");
                var gate = (VrStudyStartGateView)Get(controller, "vrStudyStartGate");
                Expect(hud != null && gate != null, "Default Resources prefabs work without scene templates or Inspector assignments.");
                Expect(hud.transform.parent == camera.transform && hud.GetComponent<Canvas>().worldCamera == camera,
                    "HUD keeps the existing camera-relative pose and camera binding.");
                Expect(gate.gameObject.activeSelf && !hud.gameObject.activeSelf, "Ready is visible and the study HUD is hidden before Start.");
                Expect(gate.StartButton.Action == VrPanelButtonAction.StartLearning, "Ready button maps to the existing start action.");
                Call(controller, "BuildVrPersistentStudyHud");
                Call(controller, "BuildVrStudyStartGate");
                Expect(ReferenceEquals(Get(controller, "vrStudyHud"), hud) && ReferenceEquals(Get(controller, "vrStudyStartGate"), gate),
                    "Repeated build requests reuse the current panels.");
                Set(controller, "studyAwaitingParticipantStart", false);
                gate.gameObject.SetActive(false);
                Call(controller, "UpdateVrPersistentStudyHud");
                Expect(hud.gameObject.activeSelf && hud.LearningControls.activeSelf && !hud.ReviewProgress.activeSelf,
                    "Learning shows route controls and hides review controls.");
                Expect(hud.TimerText.text.Contains("Unlearned 2") && hud.TimerText.text.Contains("Snapshots 0"),
                    "Timer and counts reflect the current session.");
                Expect(!hud.Replay.Enabled && !hud.Capture.Enabled, "No-voice/no-selection state disables unavailable actions.");

                Set(controller, "enableVoiceGuidance", true);
                Set(controller, "currentVoiceSubtitle", "Walk to the next furniture.");
                Phase(controller, "GuidingToAnchor");
                Set(controller, "contextInstructionKey", "check_next");
                Set(controller, "contextInstructionTitle", "Next furniture");
                Set(controller, "contextInstructionBody", "Walk to the desk.");
                Set(controller, "contextInstructionShownAt", Time.unscaledTime - 1f);
                Call(controller, "UpdateVrPersistentStudyHud");
                Expect(hud.SubtitleGroup.activeSelf && hud.SubtitleText.text == "Walk to the next furniture.", "Narration subtitle reaches the prefab view.");
                Expect(hud.InstructionGroup.gameObject.activeSelf && hud.InstructionTitle.text == "Next furniture" && hud.InstructionBody.text == "Walk to the desk.",
                    "Next-step instructions reach the prefab view.");

                Set(controller, "voiceRouteInitialPassCompleted", true);
                Phase(controller, "Complete");
                Call(controller, "UpdateVrPersistentStudyHud");
                Expect(hud.ReviewProgress.activeSelf && !hud.LearningControls.activeSelf && hud.Progress.Enabled,
                    "Review exposes the route progress interaction.");
                Expect(Mathf.Approximately(hud.ProgressFill.rectTransform.sizeDelta.x, hud.ProgressWidth), "Completed route fills the authored progress width.");
                Expect(hud.Finish.Action == VrPanelButtonAction.CaptureSnapshot && !hud.Finish.Enabled,
                    "Missing snapshots still prevent finishing without a selected target.");
                Expect(hud.Progress.transform.childCount == 2, "A two-word test route has one fill and one dynamic separator, not baked eight-word gaps.");
                Canvas.ForceUpdateCanvases();
                Physics.SyncTransforms();
                var track = (RectTransform)hud.Progress.transform;
                var target = track.TransformPoint(track.rect.center);
                var ray = new Ray(camera.transform.position, target - camera.transform.position);
                Expect(ReferenceEquals(Call(controller, "FindVrAudioProgress", ray, 8f, Vector3.zero), hud.Progress), "Controller ray can select the prefab progress track.");

                var item = ((List<MnemonicItemData>)Get(controller, "currentItems"))[0];
                Set(controller, "vrFocusedStudyItem", item);
                Call(controller, "UpdateVrPersistentStudyHud");
                Expect(!hud.gameObject.activeSelf && !hud.Progress.Enabled, "Furniture focus hides general UI and disables its progress interaction.");
                Set(controller, "vrFocusedStudyItem", null);
                Call(controller, "UpdateVrPersistentStudyHud");
                Expect(hud.gameObject.activeSelf, "Closing furniture focus restores the general HUD.");

                var actions = 0;
                var lastAction = VrPanelButtonAction.StartLearning;
                hud.Initialize(camera, 2, button => { actions++; lastAction = button.Action; });
                hud.Initialize(camera, 2, button => { actions++; lastAction = button.Action; });
                hud.Finish.Enabled = true;
                hud.Finish.GetComponent<Button>().onClick.Invoke();
                Expect(actions == 1 && lastAction == VrPanelButtonAction.CaptureSnapshot,
                    "Rebinding does not duplicate listeners and uses the current Finish/Capture action.");
                hud.Finish.Enabled = false;
                hud.Finish.GetComponent<Button>().onClick.Invoke();
                Expect(actions == 1, "Disabled UI action does not dispatch.");
                gate.gameObject.SetActive(true);
                gate.Initialize(camera, "Ready check", "test", button => { actions++; lastAction = button.Action; });
                gate.StartButton.GetComponent<Button>().onClick.Invoke();
                Expect(actions == 2 && lastAction == VrPanelButtonAction.StartLearning, "Ready UI event dispatches the start action once.");
                Debug.Log("GENERAL VR STUDY UI CHECK PASSED: " + checks + "; prefab binding, readiness, learning/review, instructions, ray progress, and UI actions; no XR/network/scene writes.");
            }
            finally
            {
                if (controller != null)
                {
                    var wordHud = Get(controller, "vrStudyWordImageHudRoot") as GameObject;
                    if (wordHud != null) UnityEngine.Object.DestroyImmediate(wordHud);
                }
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static object Get(object target, string name) => target.GetType().GetField(name, Private).GetValue(target);
        private static void Set(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
        private static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Private | BindingFlags.Static).Invoke(target, args);
        private static void Phase(object target, string name)
        {
            var field = target.GetType().GetField("voiceRoutePhase", Private);
            field.SetValue(target, Enum.Parse(field.FieldType, name));
        }
        private static void Expect(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            checks++;
        }
    }
}
