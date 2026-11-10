using System;
using UnityEngine;
using UnityEngine.UI;

namespace MemPalaceLLM
{
    /// <summary>Editable persistent study HUD. The controller supplies phase and route state.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Canvas))]
    public sealed class VrStudyHudView : MonoBehaviour
    {
        [SerializeField] private Text timerText;
        [SerializeField] private GameObject learningControls;
        [SerializeField] private Text learningPhaseText;
        [SerializeField] private Button replayButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button captureButton;
        [SerializeField] private GameObject reviewProgress;
        [SerializeField] private Text progressText;
        [SerializeField] private Image progressFill;
        [SerializeField] private RectTransform progressTrack;
        [SerializeField] private Button finishButton;
        [SerializeField] private GameObject subtitleGroup;
        [SerializeField] private Text subtitleText;
        [SerializeField] private Button advanceButton;
        [SerializeField] private CanvasGroup instructionGroup;
        [SerializeField] private Text instructionIcon;
        [SerializeField] private Text instructionTitle;
        [SerializeField] private Text instructionBody;

        public Text TimerText => timerText;
        public GameObject LearningControls => learningControls;
        public Text LearningPhaseText => learningPhaseText;
        public GameObject ReviewProgress => reviewProgress;
        public Text ProgressText => progressText;
        public Image ProgressFill => progressFill;
        public float ProgressWidth => progressTrack.rect.width;
        public GameObject SubtitleGroup => subtitleGroup;
        public Text SubtitleText => subtitleText;
        public CanvasGroup InstructionGroup => instructionGroup;
        public Text InstructionIcon => instructionIcon;
        public Text InstructionTitle => instructionTitle;
        public Text InstructionBody => instructionBody;
        public VrPanelButtonInteractable Replay { get; private set; }
        public VrPanelButtonInteractable Restart { get; private set; }
        public VrPanelButtonInteractable Capture { get; private set; }
        public VrPanelButtonInteractable Finish { get; private set; }
        public VrPanelButtonInteractable Advance { get; private set; }
        public VrAudioProgressInteractable Progress { get; private set; }
        private Action<VrPanelButtonInteractable> onAction;
        private bool initialized;

        public void Initialize(Camera camera, int segmentCount, Action<VrPanelButtonInteractable> actionHandler)
        {
            GetComponent<Canvas>().worldCamera = camera;
            onAction = actionHandler;
            if (initialized) return;
            Replay = VrStudyUiBindings.Bind(replayButton, VrPanelButtonAction.ReplayVoice, Dispatch);
            Restart = VrStudyUiBindings.Bind(restartButton, VrPanelButtonAction.RestartVoiceRoute, Dispatch);
            Capture = VrStudyUiBindings.Bind(captureButton, VrPanelButtonAction.CaptureSnapshot, Dispatch);
            Capture.Enabled = false;
            captureButton.interactable = false;
            Finish = VrStudyUiBindings.Bind(finishButton, VrPanelButtonAction.FinishLearning, Dispatch);
            Advance = VrStudyUiBindings.Bind(advanceButton, VrPanelButtonAction.AdvanceVoiceRoute, Dispatch);
            Progress = progressTrack.gameObject.AddComponent<VrAudioProgressInteractable>();
            Progress.Width = ProgressWidth;
            Progress.Enabled = false;
            // Only the number of route separators depends on the session content.
            for (var i = 1; i < Mathf.Max(1, segmentCount); i++)
            {
                var separator = new GameObject("ReviewSegmentGap_" + i, typeof(RectTransform), typeof(Image));
                separator.transform.SetParent(progressTrack, false);
                var image = separator.GetComponent<Image>();
                image.color = new Color(0.025f, 0.035f, 0.055f, 1f);
                image.raycastTarget = false;
                var rect = (RectTransform)separator.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(ProgressWidth * i / segmentCount, 0f);
                rect.sizeDelta = new Vector2(4f, progressTrack.rect.height);
            }
            initialized = true;
        }

        private void Dispatch(VrPanelButtonInteractable button) => onAction?.Invoke(button);
        private void OnDestroy() => onAction = null;
    }
}
