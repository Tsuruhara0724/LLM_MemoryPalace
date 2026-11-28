using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace MemPalaceLLM
{
    /// <summary>Prefab-owned learning UI. Study state and action eligibility stay in the controller.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Canvas))]
    public sealed class VrStudyPanelView : MonoBehaviour
    {
        private const float MinimumViewerClearanceMeters = 0.25f;
        // Closer than FadeStart the card fades; by FadeEnd it is hidden and its buttons are off.
        public const float FadeStartMeters = 0.5f;
        private const float FadeEndMeters = 0.35f;
        private const float MinimumReadableAlpha = 0.5f;
        [SerializeField] private Text wordText;
        [SerializeField] private Text meaningText;
        [SerializeField] private Text storyText;
        [SerializeField] private Text statusText;
        [SerializeField] private RawImage wordImage;
        [SerializeField] private Button replayButton;
        [SerializeField] private Button pronounceButton;
        [SerializeField] private Button captureButton;
        [SerializeField] private Button nextButton;

        public Text WordText => wordText;
        public Text StoryText => storyText;
        public RawImage WordImage => wordImage;
        public VrPanelButtonInteractable Replay { get; private set; }
        public VrPanelButtonInteractable Pronounce { get; private set; }
        public VrPanelButtonInteractable Capture { get; private set; }
        public VrPanelButtonInteractable Next { get; private set; }

        /// <summary>False while the card is faded out because the viewer is too close; its buttons are then disabled.</summary>
        public bool IsReadable { get; private set; } = true;

        /// <summary>Horizontal distance from the viewer to the card's anchor, from the last PlaceAt.</summary>
        public float ViewerDistance { get; private set; } = float.PositiveInfinity;

        /// <summary>
        /// True while the card ignores depth because other furniture overlaps or hides it. Only this
        /// card does this, and only then: other study cards keep depth testing (see ConfigureStudyUiRenderer).
        /// </summary>
        public bool DrawsOnTop { get; private set; }

        private Action<VrPanelButtonInteractable> onAction;
        private CanvasGroup fadeGroup;
        private GameObject imageArea;
        private GameObject furnitureHeading;
        private Material onTopMaterial;
        private bool initialized;

        public void Initialize(Camera camera, Action<VrPanelButtonInteractable> actionHandler)
        {
            var canvas = GetComponent<Canvas>();
            canvas.worldCamera = camera;
            onAction = actionHandler;
            if (initialized) return;
            imageArea = wordImage.transform.parent.gameObject;
            furnitureHeading = transform.Find("LearningCard/Furniture")?.gameObject;
            Replay = Bind(replayButton, VrPanelButtonAction.ReplayVoice);
            Pronounce = Bind(pronounceButton, VrPanelButtonAction.PronounceWord);
            Capture = Bind(captureButton, VrPanelButtonAction.CaptureSnapshot);
            SetButton(captureButton, Capture, false, "Grip: capture view");
            Next = Bind(nextButton, VrPanelButtonAction.AdvanceVoiceRoute);
            initialized = true;
        }

        public void PlaceAt(Vector3 position, Vector3 viewerPosition)
        {
            // UGUI's visible side is local -Z. Turn only around the room's vertical axis.
            var awayFromViewer = Vector3.ProjectOnPlane(position - viewerPosition, Vector3.up);
            ViewerDistance = awayFromViewer.magnitude;
            ApplyViewerFade(ViewerDistance);
            if (awayFromViewer.sqrMagnitude < MinimumViewerClearanceMeters * MinimumViewerClearanceMeters)
            {
                // Keep the vertical panel plane clear of the headset, including when the
                // participant walks into or through its anchor. Re-evaluate from the original
                // furniture anchor each frame so the panel returns when they step away.
                if (awayFromViewer.sqrMagnitude < 0.000001f)
                    awayFromViewer = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
                if (awayFromViewer.sqrMagnitude < 0.000001f) awayFromViewer = Vector3.forward;
                awayFromViewer.Normalize();
                position.x = viewerPosition.x + awayFromViewer.x * MinimumViewerClearanceMeters;
                position.z = viewerPosition.z + awayFromViewer.z * MinimumViewerClearanceMeters;
            }
            transform.position = position;
            transform.rotation = Quaternion.LookRotation(awayFromViewer, Vector3.up);
        }

        /// <summary>Switch between normal depth-tested drawing and drawing over the room.</summary>
        public void SetDrawOnTop(bool onTop)
        {
            if (DrawsOnTop == onTop) return;
            if (onTop && onTopMaterial == null)
            {
                // The built-in UI shader reads its depth test from unity_GUIZTestMode.
                onTopMaterial = new Material(Canvas.GetDefaultCanvasMaterial()) { name = "VrStudyPanel (on top)" };
                onTopMaterial.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
            }
            // null restores each graphic's default, depth-tested material.
            foreach (var graphic in GetComponentsInChildren<Graphic>(true))
                graphic.material = onTop ? onTopMaterial : null;
            DrawsOnTop = onTop;
        }

        /// <summary>World-space corners of the card (bottom-left, top-left, top-right, bottom-right).</summary>
        public bool TryGetWorldCorners(Vector3[] corners)
        {
            if (corners == null || corners.Length < 4 || !(transform is RectTransform rect)) return false;
            rect.GetWorldCorners(corners);
            return true;
        }

        private void ApplyViewerFade(float viewerDistance)
        {
            if (fadeGroup == null && !TryGetComponent(out fadeGroup)) fadeGroup = gameObject.AddComponent<CanvasGroup>();
            var alpha = Mathf.InverseLerp(FadeEndMeters, FadeStartMeters, viewerDistance);
            fadeGroup.alpha = alpha;
            IsReadable = alpha >= MinimumReadableAlpha;
            fadeGroup.interactable = IsReadable;
            fadeGroup.blocksRaycasts = IsReadable;
        }

        private VrPanelButtonInteractable Bind(Button button, VrPanelButtonAction action)
        {
            // Existing Quest pointer selection uses colliders and this runtime adapter.
            // Keep it runtime-only: its class shares the controller's source file.
            var interactable = button.GetComponent<VrPanelButtonInteractable>();
            if (interactable == null) interactable = button.gameObject.AddComponent<VrPanelButtonInteractable>();
            interactable.Action = action;
            interactable.Background = button.GetComponent<Image>();
            interactable.Label = button.GetComponentInChildren<Text>(true);
            button.onClick.AddListener(() =>
            {
                if (interactable.Enabled) onAction?.Invoke(interactable);
            });
            return interactable;
        }

        public void SetContent(string word, string meaning, string story, Texture texture, string status)
        {
            wordText.text = word;
            meaningText.text = meaning;
            storyText.text = story;
            statusText.text = status;
            wordImage.texture = texture;
            if (texture != null)
                wordImage.GetComponent<AspectRatioFitter>().aspectRatio = (float)texture.width / Mathf.Max(1, texture.height);
        }

        public void SetControls(bool canReplay, bool canPronounce, bool isCapturing, bool canLeave,
            bool hasSnapshot, bool advanceRoute)
        {
            SetButton(replayButton, Replay, canReplay, "Replay voice");
            SetButton(pronounceButton, Pronounce, canPronounce, "Play word");
            SetButton(captureButton, Capture, false, isCapturing ? "Saving view..."
                : hasSnapshot ? "Grip: replace view" : "Grip: capture view");
            SetButton(nextButton, Next, canLeave, advanceRoute ? "Next furniture" : "Back to room");
        }

        public void SetFormalPresentation(bool full, string backLabel, bool canClose, bool canPronounce)
        {
            imageArea.SetActive(full);
            storyText.gameObject.SetActive(full);
            if (furnitureHeading != null) furnitureHeading.SetActive(false);
            HideButton(replayButton, Replay);
            HideButton(captureButton, Capture);
            if (full) HideButton(pronounceButton, Pronounce);
            else SetButton(pronounceButton, Pronounce, canPronounce, "Play word");
            SetButton(nextButton, Next, canClose, backLabel);
        }

        public void HideControls()
        {
            HideButton(replayButton, Replay);
            HideButton(pronounceButton, Pronounce);
            HideButton(captureButton, Capture);
            HideButton(nextButton, Next);
        }

        private static void HideButton(Button button, VrPanelButtonInteractable adapter)
        {
            adapter.Enabled = false;
            button.gameObject.SetActive(false);
        }

        private void SetButton(Button button, VrPanelButtonInteractable adapter, bool enabled, string label)
        {
            enabled &= IsReadable; // No clicking a faded-out card.
            button.gameObject.SetActive(true);
            button.interactable = enabled;
            adapter.Enabled = enabled;
            adapter.Label.text = label;
            adapter.Label.color = enabled ? Color.white : new Color(0.72f, 0.76f, 0.82f, 0.92f);
            adapter.Background.color = enabled
                ? new Color(0.18f, 0.22f, 0.28f, 0.96f)
                : new Color(0.11f, 0.14f, 0.18f, 0.85f);
        }

        private void OnDestroy()
        {
            onAction = null;
            if (onTopMaterial == null) return;
            if (Application.isPlaying) Destroy(onTopMaterial);
            else DestroyImmediate(onTopMaterial);
        }
    }
}
