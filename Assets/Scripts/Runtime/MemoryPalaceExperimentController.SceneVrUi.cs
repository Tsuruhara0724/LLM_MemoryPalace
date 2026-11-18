using UnityEngine;
using UnityEngine.UI;
using Utility;

namespace MemPalaceLLM
{
    public sealed partial class MemoryPalaceExperimentController
    {
        [Header("VR General Study UI")]
        [SerializeField] private VrStudyHudView vrStudyHudPrefab;
        [SerializeField] private VrStudyStartGateView vrStudyStartGatePrefab;
        [SerializeField] private Vector3 vrGeneralUiHandOffset = new Vector3(-0.02f, 0.20f, 0.30f);
        [Tooltip("World width of the hand-mounted study HUD. The prefab canvas is 600 px wide, so 0.26 m keeps the original text size.")]
        [SerializeField] private float vrStudyHudWidthMeters = 0.26f;
        private VrStudyHudView vrStudyHud;
        private VrStudyStartGateView vrStudyStartGate;
        private FaceCamera vrStudyHudFacing;
        private FaceCamera vrStudyStartGateFacing;
        private FaceCamera vrRecallPanelFacing;
        private FaceCamera vrWordImageFacing;

        private FaceCamera MountVrGeneralPanel(RectTransform panel, float widthMeters, float extraHeight = 0f)
        {
            var canvas = panel.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = runtimeCamera;
            var anchor = panel.gameObject.AddComponent<FloatNearHand>();
            anchor.Attach(vrLeftControllerAnchor, runtimeCamera, vrGeneralUiHandOffset + Vector3.up * extraHeight);
            panel.localScale = Vector3.one * (widthMeters / panel.rect.width);
            var facing = panel.gameObject.AddComponent<FaceCamera>();
            facing.SetCamera(runtimeCamera);
            return facing;
        }

        private void UpdateVrGeneralPanelRayTargets()
        {
            var facing = PhysicalRoomHolding ? vrStudyStartGateFacing : stage == ExperimentStage.Recall || stage == ExperimentStage.Result
                ? vrRecallPanelFacing
                : studyAwaitingParticipantStart ? vrStudyStartGateFacing : vrStudyHudFacing;
            var generalPanelMoved = UpdateVrHandPanelPose(facing);
            var wordImageMoved = UpdateVrHandPanelPose(vrWordImageFacing);
            if (generalPanelMoved || wordImageMoved)
                Physics.SyncTransforms();
        }

        private static bool UpdateVrHandPanelPose(FaceCamera facing)
        {
            if (facing == null || !facing.isActiveAndEnabled) return false;
            facing.GetComponent<FloatNearHand>().UpdatePosition();
            facing.UpdateFacing();
            return true;
        }

        private void MountVrWordImageHud(GameObject root)
        {
            if (vrStudyWordImagePanel == null) return;
            var rect = (RectTransform)root.transform;
            root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            rect.sizeDelta = vrStudyWordImagePanel.rect.size;
            vrStudyWordImagePanel.anchoredPosition = Vector2.zero;
            vrWordImageFacing = MountVrGeneralPanel(rect, 0.22f, 0.19f);
        }

        private bool TryBuildVrStudyPanelFromSceneTemplate()
        {
            var template = editableSceneUi != null ? editableSceneUi.VrStudyPanelTemplate : null;
            if (template == null || runtimeCamera == null)
            {
                return false;
            }

            vrWorldUiRoot = new GameObject("VRStudyWorldUI").transform;
            var panel = Instantiate(template, vrWorldUiRoot, false);
            panel.name = "VRMnemonicPanel";
            vrStudyPanelRoot = panel.transform;
            SetTemplateCanvasCamera(panel, runtimeCamera);

            vrAudioProgressRoot = FindTemplateObject(panel, "VoiceProgressTrack");
            vrAudioProgressFill = FindTemplateComponent<Image>(panel, "VoiceProgressFill");
            vrAudioProgressInteractable = FindTemplateComponent<VrAudioProgressInteractable>(panel, "VoiceProgressTrack");
            vrAudioTimeText = FindTemplateComponent<Text>(panel, "VoiceProgressTime");
            vrProgressText = FindTemplateComponent<Text>(panel, "Progress");
            vrTitleText = FindTemplateComponent<Text>(panel, "Title");
            vrMeaningText = FindTemplateComponent<Text>(panel, "Meaning");
            vrAnchorText = FindTemplateComponent<Text>(panel, "Anchor");
            vrSubtitleText = FindTemplateComponent<Text>(panel, "VoiceSubtitle");
            vrCueText = FindTemplateComponent<Text>(panel, "Story");
            vrStoryText = null;
            vrPreviewHeaderText = FindTemplateComponent<Text>(panel, "PreviewHeader");
            vrPreviewImage = FindTemplateComponent<RawImage>(panel, "PreviewImage");
            vrPreviewInfoText = FindTemplateComponent<Text>(panel, "PreviewInfo");
            vrReplayVoiceButton = FindTemplateComponent<VrPanelButtonInteractable>(panel, "ReplayVoiceButton");
            vrRestartVoiceButton = FindTemplateComponent<VrPanelButtonInteractable>(panel, "RestartVoiceButton");
            vrGenerateButton = FindTemplateComponent<VrPanelButtonInteractable>(panel, "GenerateButton");
            vrCaptureButton = FindTemplateComponent<VrPanelButtonInteractable>(panel, "CaptureButton");
            vrPreviousImageButton = null;
            vrNextImageButton = null;
            vrAdvanceButton = null;
            vrActionText = FindTemplateComponent<Text>(panel, "Action");

            panel.SetActive(true);
            BuildVrStudyStartGate();
            BuildVrPersistentStudyHud();
            UpdateVrStudyPanelPose();
            Debug.Log("Memory Palace VR: using the Scene-authored study panel template.");
            return true;
        }

        private bool TryBuildVrStudyStartGateFromPrefab()
        {
            var prefab = vrStudyStartGatePrefab != null ? vrStudyStartGatePrefab
                : Resources.Load<VrStudyStartGateView>("UI/VrStudyStartGate");
            if (prefab == null)
            {
                Debug.LogError("Missing study Ready prefab: Resources/UI/VrStudyStartGate.");
                return false;
            }
            vrStudyStartGate = Instantiate(prefab, vrWorldUiRoot, false);
            vrStudyStartGate.name = "VRStudyStartGate";
            vrStudyStartPanelRoot = vrStudyStartGate.transform;
            vrStudyStartGateFacing = MountVrGeneralPanel((RectTransform)vrStudyStartPanelRoot, 0.42f);
            vrStudyStartGate.Initialize(runtimeCamera,
                "Point at Start and press A, or aim at Start for one second.\n" + VrStudyMovementInstructions,
                VrRuntimeRevision, HandleVrPanelButtonPress);
            vrStartLearningButton = vrStudyStartGate.StartButton;
            vrStudyStartGate.gameObject.SetActive(studyAwaitingParticipantStart);
            if (studyAwaitingParticipantStart && vrStudyPanelRoot != null)
                vrStudyPanelRoot.gameObject.SetActive(false);
            return true;
        }

        private bool TryBuildVrPersistentHudFromPrefab()
        {
            var prefab = vrStudyHudPrefab != null ? vrStudyHudPrefab
                : Resources.Load<VrStudyHudView>("UI/VrStudyHud");
            if (prefab == null)
            {
                Debug.LogError("Missing persistent study HUD prefab: Resources/UI/VrStudyHud.");
                return false;
            }
            vrStudyHud = Instantiate(prefab, vrWorldUiRoot, false);
            vrStudyHud.name = "VRStudyPersistentHUD";
            vrStudyHudRoot = vrStudyHud.gameObject;
            vrStudyHudFacing = MountVrGeneralPanel((RectTransform)vrStudyHud.transform, vrStudyHudWidthMeters);
            vrStudyHud.Initialize(runtimeCamera, currentItems?.Count ?? 0, HandleVrPanelButtonPress);
            vrStudyHudTimerText = vrStudyHud.TimerText;
            vrStudyHudLearningControlsRoot = vrStudyHud.LearningControls;
            vrStudyHudLearningPhaseText = vrStudyHud.LearningPhaseText;
            vrStudyHudReplayButton = vrStudyHud.Replay;
            vrStudyHudRestartButton = vrStudyHud.Restart;
            vrStudyHudCaptureButton = vrStudyHud.Capture;
            vrStudyHudProgressRoot = vrStudyHud.ReviewProgress;
            vrStudyHudProgressText = vrStudyHud.ProgressText;
            vrStudyHudProgressFill = vrStudyHud.ProgressFill;
            vrStudyHudProgressInteractable = vrStudyHud.Progress;
            vrStudyHudFinishButton = vrStudyHud.Finish;
            vrStudyHudSubtitleRoot = vrStudyHud.SubtitleGroup;
            vrStudyHudSubtitleText = vrStudyHud.SubtitleText;
            vrStudyHudAdvanceButton = vrStudyHud.Advance;
            vrContextInstructionRoot = vrStudyHud.InstructionGroup.gameObject;
            vrContextInstructionGroup = vrStudyHud.InstructionGroup;
            vrContextInstructionIcon = vrStudyHud.InstructionIcon;
            vrContextInstructionTitle = vrStudyHud.InstructionTitle;
            vrContextInstructionBody = vrStudyHud.InstructionBody;
            BuildVrStudyWordImageHud();
            UpdateVrPersistentStudyHud();
            return true;
        }

        private bool TryBuildVrWordImageHudFromSceneTemplate()
        {
            var template = editableSceneUi != null ? editableSceneUi.VrStudyWordImageHudTemplate : null;
            if (template == null || runtimeCamera == null || stage != ExperimentStage.Study)
            {
                return false;
            }

            var root = Instantiate(template);
            root.name = "VRStudyWordImageHUD";
            vrStudyWordImageHudRoot = root;
            vrStudyWordImagePanel = FindTemplateComponent<RectTransform>(root, "StableWordImagePanel");
            vrStudyWordImage = FindTemplateComponent<RawImage>(root, "WordImage");
            vrStudyWordImageLabel = FindTemplateComponent<Text>(root, "WordAndMeaning");
            vrStudyWordPronunciationButton = FindTemplateComponent<VrPanelButtonInteractable>(root, "PronounceWordButton");
            vrStudyWordImageAspect = FindTemplateComponent<AspectRatioFitter>(root, "WordImage");
            MountVrWordImageHud(root);
            root.SetActive(false);
            Debug.Log("Memory Palace VR: using the Scene-authored word-image HUD template.");
            return true;
        }

        private bool TryBuildVrRecallPanelFromSceneTemplate()
        {
            var template = editableSceneUi != null ? editableSceneUi.VrRecallPanelTemplate : null;
            if (template == null || runtimeCamera == null)
            {
                return false;
            }

            vrWorldUiRoot = new GameObject("VRRecallWorldUI").transform;
            var panel = Instantiate(template, vrWorldUiRoot, false);
            panel.name = "VRImmediatePostTestPanel";
            vrStudyPanelRoot = panel.transform;
            SetTemplateCanvasCamera(panel, runtimeCamera);
            vrRecallPanelFacing = MountVrGeneralPanel((RectTransform)panel.transform, 0.55f);
            vrProgressText = FindTemplateComponent<Text>(panel, "RecallProgress");
            vrTitleText = FindTemplateComponent<Text>(panel, "RecallTarget");
            vrMeaningText = FindTemplateComponent<Text>(panel, "RecallInstruction");
            vrAnchorText = FindTemplateComponent<Text>(panel, "RecallBlock");
            vrActionText = FindTemplateComponent<Text>(panel, "RecallFeedback");
            vrAdvanceButton = FindTemplateComponent<VrPanelButtonInteractable>(panel, "RecallAdvanceButton");
            vrRecognitionOptionButtons.Clear();
            vrRecognitionOptionImages.Clear();
            vrRecognitionOptionCaptions.Clear();
            for (var i = 0; i < 3; i++)
            {
                var option = FindTemplateObject(panel, $"RecognitionOption{i + 1}");
                if (option == null)
                {
                    continue;
                }
                vrRecognitionOptionButtons.Add(option.GetComponent<VrPanelButtonInteractable>());
                vrRecognitionOptionImages.Add(FindTemplateComponent<RawImage>(option, "OptionImage"));
                vrRecognitionOptionCaptions.Add(FindTemplateComponent<Text>(option, "OptionCaption"));
            }
            vrCueText = null;
            vrSubtitleText = null;
            vrStoryText = null;
            vrPreviewHeaderText = null;
            vrPreviewImage = null;
            vrPreviewInfoText = null;
            vrGenerateButton = null;
            vrPreviousImageButton = null;
            vrNextImageButton = null;
            vrCaptureButton = null;
            vrReplayVoiceButton = null;
            vrRestartVoiceButton = null;
            panel.SetActive(true);
            Debug.Log("Memory Palace VR: using the Scene-authored recall panel template.");
            return true;
        }

        private static GameObject FindTemplateObject(GameObject root, string objectName)
        {
            if (root == null)
            {
                return null;
            }
            var transforms = root.GetComponentsInChildren<Transform>(true);
            for (var i = 0; i < transforms.Length; i++)
            {
                if (transforms[i].name == objectName)
                {
                    return transforms[i].gameObject;
                }
            }
            return null;
        }

        private static T FindTemplateComponent<T>(GameObject root, string objectName) where T : Component
        {
            var target = FindTemplateObject(root, objectName);
            return target != null ? target.GetComponent<T>() : null;
        }

        private static void SetTemplateCanvasCamera(GameObject root, Camera camera)
        {
            var canvases = root.GetComponentsInChildren<Canvas>(true);
            for (var i = 0; i < canvases.Length; i++)
            {
                canvases[i].worldCamera = camera;
            }
        }
    }
}
