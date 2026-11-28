using System;
using UnityEngine;
using UnityEngine.UI;

namespace MemPalaceLLM
{
    [DisallowMultipleComponent, RequireComponent(typeof(Canvas))]
    public sealed class VrStudyStartGateView : MonoBehaviour
    {
        [SerializeField] private Text instructionText;
        [SerializeField] private Text revisionText;
        [SerializeField] private Button startButton;
        public VrPanelButtonInteractable StartButton { get; private set; }
        private Action<VrPanelButtonInteractable> onAction;
        private VrPanelButtonInteractable calibrateButton;
        private VrPanelButtonInteractable resetCalibrationButton;
        private Text physicalTitle;

        public void SetPhysicalEntry(string instruction, bool ready, bool resume,
            bool needsCalibration, string captureLabel, bool canCapture, bool restoringSavedRoom = false)
        {
            if (calibrateButton == null)
            {
                ((RectTransform)transform).sizeDelta = new Vector2(620, 540);
                instructionText.rectTransform.anchoredPosition = new Vector2(38, -96);
                instructionText.rectTransform.sizeDelta = new Vector2(544, 240);
                instructionText.fontSize = 18;
                startButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(110, -352);
                revisionText.rectTransform.anchoredPosition = new Vector2(420, -510);
                calibrateButton = CloneEntryButton("CalibrateRoomButton", VrPanelButtonAction.CalibrateRoom, 40);
                resetCalibrationButton = CloneEntryButton("ResetRoomCalibrationButton", VrPanelButtonAction.ResetRoomCalibration, 330);
                resetCalibrationButton.Label.text = "Recalibrate room";
                foreach (var label in GetComponentsInChildren<Text>(true))
                    if (label.name == "ReadyTitle") physicalTitle = label;
            }
            startButton.gameObject.SetActive(true);
            StartButton.Action = VrPanelButtonAction.StartLearning;
            if (physicalTitle != null)
                physicalTitle.text = restoringSavedRoom ? "Restore classroom" : needsCalibration ? "Calibrate room" : ready ? "Ready to begin?" : "Find a clear position";
            instructionText.text = instruction;
            StartButton.Enabled = ready;
            startButton.interactable = ready;
            StartButton.Label.text = resume ? "RESUME LEARNING HERE" : "START LEARNING HERE";
            StartButton.Background.color = ready ? new Color(0.12f, 0.5f, 0.3f, 1) : new Color(0.25f, 0.28f, 0.3f, 1);
            calibrateButton.gameObject.SetActive(needsCalibration);
            calibrateButton.Enabled = canCapture;
            calibrateButton.GetComponent<Button>().interactable = canCapture;
            calibrateButton.Label.text = captureLabel;
        }

        public void ShowStudyTransition(string title, string instruction, string continueLabel = null)
        {
            var titleText = physicalTitle != null ? physicalTitle : transform.Find("ReadyTitle")?.GetComponent<Text>();
            if (titleText != null) titleText.text = title;
            instructionText.text = instruction;
            var canContinue = !string.IsNullOrEmpty(continueLabel);
            StartButton.Enabled = canContinue;
            if (canContinue)
            {
                StartButton.Action = VrPanelButtonAction.StartFormalStudy;
                StartButton.Label.text = continueLabel;
                startButton.interactable = true;
            }
            startButton.gameObject.SetActive(canContinue);
            if (calibrateButton != null) calibrateButton.gameObject.SetActive(false);
            if (resetCalibrationButton != null) resetCalibrationButton.gameObject.SetActive(false);
        }

        private VrPanelButtonInteractable CloneEntryButton(string name, VrPanelButtonAction action, float x)
        {
            var button = Instantiate(startButton, startButton.transform.parent, false);
            button.name = name;
            button.onClick.RemoveAllListeners();
            var rect = button.GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(x, -432);
            rect.sizeDelta = new Vector2(250, 60);
            return VrStudyUiBindings.Bind(button, action, Dispatch);
        }

        public void SetPhysicalPointerHover(VrPanelButtonInteractable hovered)
        {
            SetColor(StartButton, new Color(0.12f, 0.5f, 0.3f, 1));
            SetColor(calibrateButton, new Color(0.18f, 0.3f, 0.45f, 1));
            SetColor(resetCalibrationButton, new Color(0.18f, 0.22f, 0.28f, 1));
            void SetColor(VrPanelButtonInteractable button, Color normal)
            {
                if (button == null || button.Background == null) return;
                button.Background.color = !button.Enabled ? new Color(0.2f, 0.22f, 0.24f, 1)
                    : button == hovered ? Color.Lerp(normal, Color.white, 0.22f) : normal;
            }
        }

        public void Initialize(Camera camera, string instruction, string revision,
            Action<VrPanelButtonInteractable> actionHandler)
        {
            GetComponent<Canvas>().worldCamera = camera;
            instructionText.text = instruction;
            revisionText.text = revision;
            onAction = actionHandler;
            if (StartButton == null)
                StartButton = VrStudyUiBindings.Bind(startButton, VrPanelButtonAction.StartLearning, Dispatch);
        }

        private void Dispatch(VrPanelButtonInteractable button) => onAction?.Invoke(button);
        private void OnDestroy() => onAction = null;
    }
}
