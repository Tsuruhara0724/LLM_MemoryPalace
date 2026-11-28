using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Utility;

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
                var hand = new GameObject("Tracked left controller").transform;
                hand.SetParent(root.transform);
                hand.position = new Vector3(-0.25f, -0.35f, 0.55f);
                controller = root.AddComponent<MemoryPalaceExperimentController>();
                Set(controller, "condition", ExperimentCondition.SelfRoomSelfStory);
                // These checks cover seated controller movement; standing is the default (VR-08).
                var movementField = typeof(MemoryPalaceExperimentController).GetField("vrStudyMovement", Private);
                movementField.SetValue(controller, Enum.Parse(movementField.FieldType, "ControllerSeated"));
                Set(controller, "runtimeCamera", camera);
                Set(controller, "vrLeftControllerAnchor", hand);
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
                Expect(hud.transform.parent == hand && gate.transform.parent == hand &&
                    hud.GetComponent<Canvas>().worldCamera == camera,
                    "HUD and Ready gate share the left controller while using the XR camera.");
                var oldGatePosition = gate.transform.position;
                var handMotion = new Vector3(0.05f, 0.03f, 0.04f);
                hand.position += handMotion;
                Expect(Vector3.Distance(gate.transform.position, oldGatePosition + handMotion) < 0.0001f,
                    "Ready position follows the hand.");
                var gateAnchor = gate.GetComponent<AnchorAtHand>();
                Expect(gateAnchor != null && hud.GetComponent<AnchorAtHand>() != null &&
                    gate.GetComponent("FaceCamera") == null && hud.GetComponent("FloatNearHand") == null,
                    "General panels use AnchorAtHand, with no camera-facing or head-yaw components.");
                var anchoredPosition = gate.transform.position;
                var anchoredRotation = gate.transform.rotation;
                camera.transform.position += Vector3.right * 0.2f;
                camera.transform.rotation = Quaternion.Euler(10f, 90f, 0f);
                Call(controller, "UpdateVrGeneralPanelRayTargets");
                gateAnchor.Apply();
                Expect(Vector3.Distance(gate.transform.position, anchoredPosition) < 0.0001f &&
                    Quaternion.Angle(gate.transform.rotation, anchoredRotation) < 0.01f,
                    "Moving or turning the head neither moves nor turns the hand-locked panel.");
                hand.rotation = Quaternion.Euler(40f, 65f, 30f);
                gateAnchor.Apply();
                var handOffset = (Vector3)Get(controller, "vrGeneralUiHandOffset");
                var handRotation = (Vector3)Get(controller, "vrGeneralUiHandRotation");
                Expect(handOffset == new Vector3(0f, -0.06f, 0.25f) && handRotation == new Vector3(70f, 0f, 0f),
                    "New controller instances use the Quest-tuned hand offset (0, -0.06, 0.25) and tilt (70, 0, 0).");
                Expect(Vector3.Distance(gate.transform.position, hand.TransformPoint(handOffset)) < 0.0001f,
                    "The offset is in the controller's space, so turning the hand carries the panel around it.");
                Expect(Quaternion.Angle(gate.transform.rotation, hand.rotation * Quaternion.Euler(handRotation)) < 0.01f,
                    "The panel keeps its fixed tilt relative to the controller when the hand turns.");
                var wordImageHud = (GameObject)Get(controller, "vrStudyWordImageHudRoot");
                Expect(wordImageHud.transform.parent == hand &&
                    wordImageHud.GetComponent<Canvas>().renderMode == RenderMode.WorldSpace,
                    "The legacy word image is a world-space hand panel.");
                hand.gameObject.SetActive(false);
                Expect(gate.gameObject.activeSelf && !gate.gameObject.activeInHierarchy,
                    "Tracking loss hides the gate without clearing Ready state.");
                hand.gameObject.SetActive(true);
                Expect(gate.gameObject.activeInHierarchy, "Tracking recovery shows the same gate.");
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
                Expect(!hud.Replay.Enabled && !hud.Capture.Enabled && !hud.Capture.GetComponent<Button>().interactable,
                    "No-voice/no-selection state disables unavailable actions, including both paths to the Grip hint.");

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
                Phase(controller, "WaitingForTargetView");
                Call(controller, "UpdateVrPersistentStudyHud");
                Expect(hud.LearningControls.activeSelf && !hud.ReviewProgress.activeSelf && !hud.Progress.Enabled,
                    "The Spanish-word round keeps review navigation and missing-snapshot controls locked.");
                Expect(hud.TimerText.text.Contains("Round 2/2") && hud.LearningPhaseText.text.Contains("Spanish word"),
                    "The HUD clearly identifies the second required learning round.");
                Set(controller, "voiceRouteSpanishPassCompleted", true);
                Phase(controller, "Complete");
                Call(controller, "UpdateVrPersistentStudyHud");
                Expect(hud.ReviewProgress.activeSelf && !hud.LearningControls.activeSelf && hud.Progress.Enabled,
                    "Review exposes the route progress interaction.");
                Expect(Mathf.Approximately(hud.ProgressFill.rectTransform.sizeDelta.x, hud.ProgressWidth), "Completed route fills the authored progress width.");
                Expect(hud.Finish.Action == VrPanelButtonAction.CaptureSnapshot && !hud.Finish.Enabled,
                    "Missing snapshots still prevent finishing without a selected target.");
                Expect(hud.Progress.transform.childCount == 2, "A two-word test route has one fill and one dynamic separator, not baked eight-word gaps.");
                hand.rotation = Quaternion.identity;
                hud.GetComponent<AnchorAtHand>().Apply();
                Canvas.ForceUpdateCanvases();
                Physics.SyncTransforms();
                var track = (RectTransform)hud.Progress.transform;
                var target = track.TransformPoint(track.rect.center);
                var ray = new Ray(camera.transform.position, target - camera.transform.position);
                Expect(ReferenceEquals(Call(controller, "FindVrAudioProgress", ray, 8f, Vector3.zero), hud.Progress), "Controller ray can select the prefab progress track.");

                var item = ((List<MnemonicItemData>)Get(controller, "currentItems"))[0];
                Set(controller, "selectedStudyItem", item);
                Call(controller, "UpdateVrPersistentStudyHud");
                Expect(!hud.Finish.Enabled && !hud.Finish.GetComponent<Button>().interactable && hud.Finish.Label.text.Contains("Grip"),
                    "Even with a selected item, the missing-snapshot review prompt is Grip-only.");
                Set(controller, "selectedStudyItem", null);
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
                hud.Finish.Action = VrPanelButtonAction.FinishLearning;
                hud.Finish.Enabled = true;
                hud.Finish.GetComponent<Button>().onClick.Invoke();
                Expect(actions == 1 && lastAction == VrPanelButtonAction.FinishLearning,
                    "Rebinding does not duplicate listeners and uses the current Finish action.");
                hud.Finish.Enabled = false;
                hud.Finish.GetComponent<Button>().onClick.Invoke();
                Expect(actions == 1, "Disabled UI action does not dispatch.");
                gate.gameObject.SetActive(true);
                gate.Initialize(camera, "Ready check", "test", button => { actions++; lastAction = button.Action; });
                gate.StartButton.GetComponent<Button>().onClick.Invoke();
                Expect(actions == 2 && lastAction == VrPanelButtonAction.StartLearning, "Ready UI event dispatches the start action once.");
                CheckRoomLightingProfiles(controller, root.transform);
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

        // PC views (Setup, Builder) keep the darker 2026-11-17 lighting; the headset view gets the
        // earlier bright lighting back (sun 2, 1.1 fill light, the scene's own ambient).
        private static void CheckRoomLightingProfiles(MemoryPalaceExperimentController controller, Transform fixtureRoot)
        {
            var savedMode = RenderSettings.ambientMode;
            var savedLight = RenderSettings.ambientLight;
            var savedProbe = RenderSettings.ambientProbe;
            var sun = new GameObject("Lighting check sun").AddComponent<Light>();
            sun.transform.SetParent(fixtureRoot);
            sun.type = LightType.Directional;
            sun.intensity = 1f;
            try
            {
                RenderSettings.ambientMode = AmbientMode.Skybox;
                Set(controller, "runtimeLight", sun);
                Set(controller, "enableVrStudyMode", false);
                Set(controller, "stage", ExperimentStage.Setup);
                Call(controller, "ApplyRoomLighting");
                var pcAmbient = (Color)Get(controller, "roomAmbientColor");
                Expect(Mathf.Approximately(sun.intensity, 1f) && RenderSettings.ambientMode == AmbientMode.Flat &&
                       RenderSettings.ambientLight == pcAmbient && Get(controller, "headsetFillLight") == null,
                    "Setup on the PC keeps the darker lighting: scene sun, flat grey ambient, no fill light.");

                Set(controller, "enableVrStudyMode", true);
                Set(controller, "stage", ExperimentStage.Study);
                Call(controller, "ApplyRoomLighting");
                var fill = (Light)Get(controller, "headsetFillLight");
                Expect(Mathf.Approximately(sun.intensity, 2f) && RenderSettings.ambientMode == AmbientMode.Skybox &&
                       fill != null && fill.enabled && Mathf.Approximately(fill.intensity, 1.1f),
                    "The headset study room gets the earlier bright lighting: sun 2, 1.1 fill light, scene skybox ambient.");

                Set(controller, "headsetRoomSunIntensity", 1.6f);
                Call(controller, "ApplyRoomLighting");
                Expect(Mathf.Approximately(sun.intensity, 1.6f), "Headset sun intensity can be tuned live.");

                Set(controller, "enableVrStudyMode", false);
                Set(controller, "stage", ExperimentStage.RoomBuilder);
                Call(controller, "ApplyRoomLighting");
                Expect(Mathf.Approximately(sun.intensity, 1f) && RenderSettings.ambientMode == AmbientMode.Flat && !fill.enabled,
                    "Leaving the headset restores the PC lighting and turns the fill light off.");
                UnityEngine.Object.DestroyImmediate(fill.gameObject);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(sun.gameObject);
                RenderSettings.ambientMode = savedMode;
                RenderSettings.ambientLight = savedLight;
                RenderSettings.ambientProbe = savedProbe;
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
