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
