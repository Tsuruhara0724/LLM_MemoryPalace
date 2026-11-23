using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;
using XRCommonUsages = UnityEngine.XR.CommonUsages;

namespace MemPalaceLLM
{
    public sealed partial class MemoryPalaceExperimentController
    {
        [Header("Vignette Test")]
        [Tooltip("Smallest angular opening. The test and formal study use the same Meta TunnelingEffect and feather settings.")]
        [SerializeField, Range(15f, 60f)] private float vignetteTestMinimumFov = 20f;
        [SerializeField] private string vignetteTestStatus = "Not running.";
        private const string VignetteTestRoomResource = "VignetteTest/test_room";
        private const string VignetteTestInstructions =
            "10 levels × 15 seconds × 2 rounds\n" +
            "Trigger: mark a comfortable level with enough view.\n" +
            "Mark ALL levels that feel acceptable.";
        private GameObject vignetteTestMenu;
        private GameObject vignetteTestPanel;
        private Text vignetteTestPanelText;
        private GameObject vignetteTestFlash;
        private Image vignetteTestFlashImage;
        private float vignetteTestFlashLeft;
        private bool vignetteTestActive;
        private bool vignetteTestTriggerHeld;
        private bool vignetteTestAHeld;
        private VignetteSweepDirection vignetteTestDirection;
        private VignetteTestSession vignetteTestSession;
        private RoomSpecDefinition vignetteTestPreviousRoom;
        private List<MnemonicItemData> vignetteTestPreviousItems;
        private VrStudyMovement vignetteTestPreviousMovement;
        private bool vignetteTestPreviousVoice;
        private bool vignetteTestPreviousAwaitingStart;
        private bool vignetteTestPreviousVrEnabled;
        private float vignetteTestPreviousFov;
        private string vignetteTestResultPath;
        private string vignetteTestSaveError;
        private int vignetteTestLastRound;
        private int vignetteTestLastLevel;

        private void AddVignetteTestEntryButton()
        {
            var source = editableSceneUi.Get<Button>("Setup_Researcher");
            if (source == null || source.transform.parent.Find("Setup_VignetteTest") != null) return;
            var button = Instantiate(source, source.transform.parent);
            button.name = "Setup_VignetteTest";
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition += Vector2.left * 300f;
            var text = button.GetComponentInChildren<Text>(true);
            text.name = "Setup_VignetteTestLabel";
            text.text = "Vignette Test";
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(OpenVignetteTestMenu);
            var hint = editableSceneUi.Get<RectTransform>("Setup_NextHint");
            if (hint != null) hint.sizeDelta = new Vector2(Mathf.Min(hint.sizeDelta.x, 440f), hint.sizeDelta.y);
        }

        private void OpenVignetteTestMenu()
        {
            if (stage != ExperimentStage.Setup || playSessionActive)
            {
                statusMessage = "Finish or leave the current study session before opening Vignette Test.";
                return;
            }
            if (vignetteTestMenu != null) return;
            var canvas = CreateVignetteCanvas("VignetteTestMenu", false);
            vignetteTestMenu = canvas.gameObject;
            var card = new GameObject("Card", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(canvas.transform, false);
            var rect = (RectTransform)card.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(920f, 520f);
            card.GetComponent<Image>().color = new Color(0.055f, 0.075f, 0.11f, 0.99f);
            VignetteText(card.transform, "Vignette Test", 34, new Vector2(0f, 194f), new Vector2(840f, 60f));
            VignetteText(card.transform, VignetteTestInstructions,
                21, new Vector2(0f, 70f), new Vector2(840f, 180f));
            VignetteMenuButton(card.transform, "Narrowing · Wide to small", new Vector2(-215f, -80f),
                () => BeginVignetteTest(VignetteSweepDirection.Narrowing));
            VignetteMenuButton(card.transform, "Widening · Small to wide", new Vector2(215f, -80f),
                () => BeginVignetteTest(VignetteSweepDirection.Widening));
            VignetteMenuButton(card.transform, "Back", new Vector2(0f, -170f), CloseVignetteTestMenu);
            if (editableSceneUi != null) editableSceneUi.SetInterfaceVisible(false);
        }

        private void CloseVignetteTestMenu()
        {
            if (vignetteTestMenu != null) Destroy(vignetteTestMenu);
            vignetteTestMenu = null;
            if (editableSceneUi != null) editableSceneUi.SetInterfaceVisible(true);
        }

        private Canvas CreateVignetteCanvas(string name, bool world)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = world ? RenderMode.WorldSpace : RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1800;
            if (!world)
            {
                root.AddComponent<GraphicRaycaster>();
                var scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }
            return canvas;
        }

        private static Text VignetteText(Transform parent, string value, int size, Vector2 position, Vector2 dimensions)
        {
            var root = new GameObject("Text", typeof(RectTransform), typeof(Text));
            root.transform.SetParent(parent, false);
            var rect = (RectTransform)root.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            var text = root.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        private static void VignetteMenuButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            var root = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            root.transform.SetParent(parent, false);
            var rect = (RectTransform)root.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(400f, 64f);
            root.GetComponent<Image>().color = new Color(0.06f, 0.40f, 0.43f);
            root.GetComponent<Button>().onClick.AddListener(action);
            VignetteText(root.transform, label, 22, Vector2.zero, rect.sizeDelta - new Vector2(16f, 8f));
        }

        private void BeginVignetteTest(VignetteSweepDirection direction)
        {
            if (metaComfortVignette == null)
            {
                statusMessage = "Vignette Test requires the same Meta Comfort Vignette used by the formal study.";
                return;
            }
            var resource = Resources.Load<TextAsset>(VignetteTestRoomResource);
            if (resource == null)
            {
                statusMessage = "Vignette Test room geometry is missing.";
                return;
            }
            var room = JsonUtility.FromJson<RoomSpecDefinition>(resource.text);
            if (room?.anchors == null || room.anchors.Count == 0)
            {
                statusMessage = "Vignette Test room geometry is invalid.";
                return;
            }
            CloseVignetteTestMenu();
            vignetteTestPreviousRoom = RoomSpecCatalog.CurrentRoom;
            vignetteTestPreviousItems = currentItems;
            vignetteTestPreviousMovement = vrStudyMovement;
            vignetteTestPreviousVoice = enableVoiceGuidance;
            vignetteTestPreviousAwaitingStart = studyAwaitingParticipantStart;
            vignetteTestPreviousVrEnabled = enableVrStudyMode;
            vignetteTestPreviousFov = metaComfortVignette.UserFOV;
            vignetteTestDirection = direction;
            vignetteTestSession = null;
            vignetteTestResultPath = vignetteTestSaveError = null;
            vignetteTestLastLevel = vignetteTestLastRound = 0;
            vignetteTestTriggerHeld = vignetteTestAHeld = false;
            textToSpeech?.Stop();
            ClearVrStudyRuntime();
            RoomSpecCatalog.SetCurrentRoom(room);
            currentItems = new List<MnemonicItemData>();
            enableVoiceGuidance = false;
            vrStudyMovement = VrStudyMovement.ControllerSeated;
            stage = ExperimentStage.Study;
            studyAwaitingParticipantStart = true;
            vignetteTestActive = true;
            if (editableSceneUi != null) editableSceneUi.SetInterfaceVisible(false);
            BuildStudyRoom();
            SetStudyNavigationMode(true);
            ResetCameraForStudy();
            HideVrStudyUntilCalibrated();
            vignetteTestStatus = "Waiting for stable headset tracking. Esc: exit.";
        }

        private bool UpdateVignetteTest()
        {
            if (vignetteTestMenu != null) return true;
            if (!vignetteTestActive) return false;
            ReadInputSystemQuestButtons(out var trigger, out var a, out _);
            var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            trigger |= GetXrButton(right, XRCommonUsages.triggerButton) || GetXrButton(left, XRCommonUsages.triggerButton) ||
                       GetXrAxisPressed(right, XRCommonUsages.trigger) || GetXrAxisPressed(left, XRCommonUsages.trigger);
            a |= GetXrButton(right, XRCommonUsages.primaryButton);
            var triggerDown = VignettePressEdge(trigger, ref vignetteTestTriggerHeld);
            var aDown = VignettePressEdge(a, ref vignetteTestAHeld);
            if (Keyboard.current != null)
            {
                aDown |= Keyboard.current.spaceKey.wasPressedThisFrame;
                if (Keyboard.current.escapeKey.wasPressedThisFrame) { ExitVignetteTest(); return true; }
            }
            UpdateVrViewHeightOffset();
            if (!IsXrDisplayRunning())
            {
                vignetteTestSession?.Pause();
                UpdateVrComfortVignette(false);
                vignetteTestStatus = vignetteTestSession?.State == VignetteTestPhase.Complete
                    ? "Vignette Test complete. Esc: return to main page."
                    : "Waiting for the headset. Esc: exit.";
                return true;
            }
            UpdateVrHeadPose();
            if (!vrHeadTrackingActive || vrRigRoot == null)
            {
                vignetteTestSession?.Pause();
                UpdateVrComfortVignette(false);
                return true;
            }
            if (vignetteTestSession == null)
            {
                AcquireExclusiveMetaVignette();
                metaComfortVignette.InjectCenterEyeCamera(runtimeCamera);
                vignetteTestSession = new VignetteTestSession(vignetteTestDirection,
                    CalculateFullVignetteFov(runtimeCamera, metaComfortVignette.ExtraFeatheredFOV),
                    Mathf.Max(Mathf.Clamp(vignetteTestMinimumFov, 15f, 60f),
                        2f * metaComfortVignette.ExtraFeatheredFOV + 1f));
                metaComfortVignette.UserFOV = vignetteTestSession.CurrentFov;
                BuildVignetteTestHeadsetPanel();
            }
            var session = vignetteTestSession;
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            var headsetPresent = !head.TryGetFeatureValue(XRCommonUsages.userPresence, out var present) || present;
            if (!headsetPresent)
                session.Pause();
            else if (session.State == VignetteTestPhase.Paused)
                session.Resume();
            if (aDown && headsetPresent && session.State == VignetteTestPhase.Ready)
            {
                session.Start();
                SaveVignetteTestResult();
            }
            vrMovementActiveThisFrame = false;
            vrControllerMoveInputActive = false;
            if (session.State == VignetteTestPhase.Running)
            {
                // Exactly the formal study's movement, collision, turn, fade, and mask renderer.
                HandleVrLocomotion();
                if (triggerDown && session.Mark())
                {
                    vignetteTestFlashLeft = 0.24f;
                    SaveVignetteTestResult();
                }
                session.Tick(Time.unscaledDeltaTime);
                if (session.State == VignetteTestPhase.Complete)
                {
                    SaveVignetteTestResult();
                    vignetteTestFlashLeft = 0f;
                }
            }
            else
            {
                UpdateVrComfortVignette(false);
            }
            if (session.round != vignetteTestLastRound || session.Level != vignetteTestLastLevel)
            {
                metaComfortVignette.UserFOV = session.CurrentFov;
                vignetteTestLastRound = session.round;
                vignetteTestLastLevel = session.Level;
                Debug.Log($"Vignette Test: {session.direction}, round {session.round}/2, level {session.Level}/10, User FOV {session.CurrentFov:F2} degrees.");
            }
            if (session.State != VignetteTestPhase.Running) UpdateVrComfortVignette(false);
            UpdateVignetteTestPanel();
            UpdateVignetteTestFlash();
            return true;
        }

        private static bool VignettePressEdge(bool held, ref bool previous)
        {
            var pressed = held && !previous;
            previous = held;
            return pressed;
        }

        private static float CalculateFullVignetteFov(Camera camera, float feather)
        {
            var halfAngle = Mathf.Atan(Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * 0.5f) *
                                      Mathf.Sqrt(1f + camera.aspect * camera.aspect)) * Mathf.Rad2Deg;
            if (camera.stereoEnabled)
            {
                halfAngle = 0f;
                foreach (var eye in new[] { Camera.StereoscopicEye.Left, Camera.StereoscopicEye.Right })
                {
                    var inverseProjection = camera.GetStereoProjectionMatrix(eye).inverse;
                    var inverseView = camera.GetStereoViewMatrix(eye).inverse;
                    foreach (var x in new[] { -1f, 1f })
                    foreach (var y in new[] { -1f, 1f })
                    {
                        var view = inverseProjection.MultiplyPoint(new Vector3(x, y, 1f));
                        var world = inverseView.MultiplyVector(view).normalized;
                        var dot = Mathf.Clamp(Mathf.Abs(Vector3.Dot(camera.transform.forward, world)), 0f, 1f);
                        halfAngle = Mathf.Max(halfAngle, Mathf.Acos(dot) * Mathf.Rad2Deg);
                    }
                }
            }
            // Covers every eye-image corner including the feather, rather than using 360
            // and wasting several levels above the headset's visible range.
            return Mathf.Clamp(2f * halfAngle + 2f * feather + 4f, 85f, 179f);
        }

        private void BuildVignetteTestHeadsetPanel()
        {
            var canvas = CreateVignetteCanvas("VignetteTestReady", true);
            vignetteTestPanel = canvas.gameObject;
            canvas.worldCamera = runtimeCamera;
            var rect = (RectTransform)canvas.transform;
            rect.sizeDelta = new Vector2(760f, 330f);
            rect.localScale = Vector3.one * 0.0011f;
            canvas.gameObject.AddComponent<Image>().color = new Color(0.035f, 0.05f, 0.07f, 0.96f);
            vignetteTestPanelText = VignetteText(rect, "", 26, Vector2.zero, new Vector2(720f, 300f));
        }

        private void UpdateVignetteTestPanel()
        {
            var s = vignetteTestSession;
            var running = s.State == VignetteTestPhase.Running;
            vignetteTestStatus = $"{s.direction} | Round {s.round}/2 | Level {s.Level}/10 | FOV {s.CurrentFov:F2} | {Mathf.Max(0f, 15f - s.levelSeconds):F1}s | {s.State}";
            if (vignetteTestPanel == null) return;
            vignetteTestPanel.SetActive(!running);
            if (running) return;
            var complete = s.State == VignetteTestPhase.Complete;
            var forward = complete ? runtimeCamera.transform.forward :
                Vector3.ProjectOnPlane(runtimeCamera.transform.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.1f) forward = Vector3.forward;
            vignetteTestPanel.transform.SetPositionAndRotation(runtimeCamera.transform.position + forward * 1.2f,
                Quaternion.LookRotation(forward, complete ? runtimeCamera.transform.up : Vector3.up));
            vignetteTestPanelText.text = (complete
                ? "Vignette Test complete\n\nThank you.\nYou can now remove the headset."
                : VignetteTestInstructions + "\n\n" +
                  (s.State == VignetteTestPhase.Ready ? "A: Start" : "Waiting for headset tracking…")) +
                (string.IsNullOrEmpty(vignetteTestSaveError) ? "" : "\nResult save failed: ask the researcher.");
        }

        private void UpdateVignetteTestFlash()
        {
            if (vignetteTestFlashLeft <= 0f)
            {
                if (vignetteTestFlash != null) vignetteTestFlash.SetActive(false);
                return;
            }
            if (vignetteTestFlash == null)
            {
                var canvas = CreateVignetteCanvas("VignetteTestConfirmation", true);
                vignetteTestFlash = canvas.gameObject;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = runtimeCamera;
                canvas.planeDistance = Mathf.Max(0.09f, runtimeCamera.nearClipPlane + 0.01f);
                var image = new GameObject("Flash", typeof(RectTransform), typeof(Image));
                image.transform.SetParent(canvas.transform, false);
                var rect = (RectTransform)image.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                vignetteTestFlashImage = image.GetComponent<Image>();
                vignetteTestFlashImage.raycastTarget = false;
            }
            vignetteTestFlash.SetActive(true);
            vignetteTestFlashImage.color = new Color(1f, 1f, 1f, 0.40f * Mathf.Clamp01(vignetteTestFlashLeft / 0.24f));
            vignetteTestFlashLeft -= Time.unscaledDeltaTime;
        }

        private void SaveVignetteTestResult()
        {
            if (vignetteTestSession == null || !vignetteTestSession.Started) return;
            try
            {
                var root = Application.isEditor ? Path.GetFullPath(Path.Combine(Application.dataPath, "..")) : Application.persistentDataPath;
                var folder = Path.Combine(root, "VignetteTestResults");
                Directory.CreateDirectory(folder);
                vignetteTestResultPath = Path.Combine(folder, "vignette_" + vignetteTestSession.id + ".csv");
                File.WriteAllText(vignetteTestResultPath, VignetteResultCsv(vignetteTestSession, participantId), new UTF8Encoding(false));
                vignetteTestSaveError = null;
            }
            catch (Exception error)
            {
                vignetteTestSaveError = error.GetType().Name;
                Debug.LogError("Vignette Test result could not be saved: " + error.Message);
            }
        }

        private static string VignetteResultCsv(VignetteTestSession session, string participant)
        {
            var csv = new StringBuilder("participant,direction,round,selected_levels,user_fov_degrees\n");
            for (var round = 0; round < VignetteTestSession.RoundCount; round++)
            {
                var levels = session.selectedLevels[round];
                var fovs = levels.ConvertAll(level => session.fovLevels[level - 1].ToString("F2", CultureInfo.InvariantCulture));
                csv.Append('"').Append((participant ?? "").Replace("\"", "\"\"")).Append("\",")
                    .Append(session.direction).Append(',').Append(round + 1).Append(',')
                    .Append(string.Join(";", levels)).Append(',').Append(string.Join(";", fovs)).Append('\n');
            }
            return csv.ToString();
        }

        private void ExitVignetteTest()
        {
            vignetteTestSession?.Abort();
            SaveVignetteTestResult();
            ClearVrStudyRuntime();
            if (metaComfortVignette != null) metaComfortVignette.UserFOV = vignetteTestPreviousFov;
            if (vignetteTestPanel != null) Destroy(vignetteTestPanel);
            if (vignetteTestFlash != null) Destroy(vignetteTestFlash);
            vignetteTestPanel = vignetteTestFlash = null;
            vignetteTestFlashLeft = 0f;
            vignetteTestActive = false;
            RoomSpecCatalog.SetCurrentRoom(vignetteTestPreviousRoom);
            currentItems = vignetteTestPreviousItems;
            vrStudyMovement = vignetteTestPreviousMovement;
            enableVoiceGuidance = vignetteTestPreviousVoice;
            studyAwaitingParticipantStart = vignetteTestPreviousAwaitingStart;
            SetStudyNavigationMode(false);
            enableVrStudyMode = vignetteTestPreviousVrEnabled;
            stage = ExperimentStage.Setup;
            BuildStudyRoom();
            MoveCameraToOverview();
            if (editableSceneUi != null) editableSceneUi.SetInterfaceVisible(true);
            statusMessage = string.IsNullOrEmpty(vignetteTestSaveError)
                ? (vignetteTestResultPath == null ? "Vignette Test closed." : "Vignette Test saved: " + vignetteTestResultPath)
                : "Vignette Test closed; results could not be saved.";
        }

        private void CleanupVignetteTestOnDestroy()
        {
            if (vignetteTestActive)
            {
                vignetteTestSession?.Abort();
                SaveVignetteTestResult();
                if (metaComfortVignette != null) metaComfortVignette.UserFOV = vignetteTestPreviousFov;
                RoomSpecCatalog.SetCurrentRoom(vignetteTestPreviousRoom);
            }
            if (vignetteTestMenu != null) Destroy(vignetteTestMenu);
            if (vignetteTestPanel != null) Destroy(vignetteTestPanel);
            if (vignetteTestFlash != null) Destroy(vignetteTestFlash);
        }

        private bool DrawVignetteTestOperatorUi()
        {
            if (vignetteTestMenu != null) return true;
            if (vignetteTestActive)
            {
                if (!IsXrDisplayRunning())
                    GUI.Label(new Rect(30f, 30f, Screen.width - 60f, 90f), vignetteTestStatus + "\nConnect Quest Link. Esc: exit.");
                return true;
            }
            if (stage == ExperimentStage.Setup && !IsEditableSceneUiActive())
            {
                if (GUI.Button(new Rect(Screen.width - 210f, 12f, 190f, 42f), "Vignette Test"))
                    OpenVignetteTestMenu();
            }
            return false;
        }
    }
}
