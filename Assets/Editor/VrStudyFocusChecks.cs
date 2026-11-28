using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Oculus.Interaction;
using Oculus.Interaction.Locomotion;

namespace MemPalaceLLM.Editor
{
    public static class VrStudyFocusChecks
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int checks;
        private static bool exportPreview;

        [MenuItem("Tools/Memory Palace/Check VR Click-to-Learn")]
        public static void Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Run outside Play Mode.");
            checks = 0;
            var originalRoom = RoomSpecCatalog.CurrentRoom;
            var root = new GameObject("VR focus check") { hideFlags = HideFlags.HideAndDontSave };
            var rig = new GameObject("VR focus check rig") { hideFlags = HideFlags.HideAndDontSave };
            var cameraObject = new GameObject("VR focus check camera", typeof(Camera));
            cameraObject.transform.SetParent(rig.transform, false);
            var camera = cameraObject.GetComponent<Camera>();
            camera.enabled = false;
            camera.transform.position = new Vector3(0f, 1.55f, 0f);
            var poseDriver = cameraObject.AddComponent<TrackedPoseDriver>();
            MemoryPalaceExperimentController controller = null;
            var image = new Texture2D(24, 24);
            try
            {
                controller = root.AddComponent<MemoryPalaceExperimentController>();
                Set(controller, "condition", ExperimentCondition.SelfRoomSelfStory);
                UseSeatedMovement(controller); // These checks cover seated controller movement; standing is the default (VR-08).
                Set(controller, "stage", ExperimentStage.Study);
                Set(controller, "enableVrStudyMode", true);
                Set(controller, "vrHeadTrackingActive", true);
                Set(controller, "enableVoiceGuidance", false);
                Set(controller, "runtimeCamera", camera);
                Set(controller, "vrRigRoot", rig.transform);
                Set(controller, "vrTrackedPoseDriver", poseDriver);
                Phase(controller, "Disabled");
                var first = new MnemonicItemData { word = "estrella", meaning = "star", anchorId = "focus_desk", anchorLabel = "Desk", mnemonic = "You see a bright estrella (star) beside your notebook." };
                var second = new MnemonicItemData { word = "espejo", meaning = "mirror", anchorId = "focus_chair", anchorLabel = "Chair" };
                Set(controller, "currentItems", new List<MnemonicItemData> { first, second });
                RoomSpecCatalog.SetCurrentRoom(new RoomSpecDefinition
                {
                    roomId = "focus_check", roomName = "Focus check",
                    anchors = new List<AnchorDefinition>
                    {
                        new AnchorDefinition { id = first.anchorId, label = "Desk", position = new Vector3(0f, 0f, 1.5f), scale = Vector3.one },
                        new AnchorDefinition { id = second.anchorId, label = "Chair", position = new Vector3(1.5f, 0f, 1.5f), scale = Vector3.one },
                        new AnchorDefinition { id = "focus_wall_unit", label = "Cooling unit", modelKey = "air_conditioner", position = new Vector3(0f, 2.25f, 1.5f), scale = Vector3.one }
                    }
                });
                var points = (Dictionary<string, Vector3>)Get(controller, "studyItemRevealPoints");
                points[first.word] = new Vector3(0f, 1.55f, 1.5f);
                points[second.word] = new Vector3(1.5f, 1.55f, 1.5f);
                var pictures = (Dictionary<string, Texture2D>)Get(controller, "mnemonicImageCues");
                pictures[first.word] = pictures[second.word] = image;
                var furniture = GameObject.CreatePrimitive(PrimitiveType.Cube);
                furniture.name = "Clickable furniture";
                furniture.transform.SetParent(root.transform);
                furniture.transform.position = new Vector3(0f, 1.1f, 1.5f);
                furniture.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
                var furnitureRoots = (Dictionary<string, Transform>)Get(controller, "studyFurnitureRoots");
                furnitureRoots[first.anchorId] = furniture.transform;
                var marker = new GameObject("Old world marker");
                marker.transform.SetParent(root.transform);
                ((Dictionary<string, Transform>)Get(controller, "studyItemTargets"))[first.word] = marker.transform;

                Expect(Bool(controller, "UsesVrClickToStudy"), "VR story mode uses manual selection.");
                Call(controller, "UpdateStudyItemMarkerVisibility");
                Expect(Get(controller, "selectedStudyItem") == null && !Bool(controller, "IsVrStudyFocusActive"), "Gaze/proximity alone does not start learning.");
                Expect((string)Get(controller, "highlightedStudyAnchorId") == first.anchorId, "Nearby looked-at furniture retains its highlight.");
                Expect(!marker.activeSelf && Get(controller, "vrFocusedStudyHud") == null, "Searching reveals neither a world word image nor a learning card.");
                Call(controller, "TryAutoInspectVisibleStudyMarker", first);
                Expect(Get(controller, "selectedStudyItem") == null, "Legacy auto-inspect cannot bypass the click.");

                Physics.SyncTransforms();
                var ray = new Ray(camera.transform.position, Vector3.forward);
                var rayArguments = new object[] { ray, 8f, Vector3.zero };
                Expect(ReferenceEquals(Call(controller, "FindVrStudyFurniture", rayArguments), first), "Controller ray hits the actual furniture model, not its hidden marker.");
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.SetParent(root.transform);
                wall.transform.position = new Vector3(0f, 1.55f, 0.6f);
                wall.transform.localScale = new Vector3(1f, 1f, 0.1f);
                Physics.SyncTransforms();
                Expect(Call(controller, "FindVrStudyFurniture", rayArguments) == null, "A solid wall blocks selection through it.");
                UnityEngine.Object.DestroyImmediate(wall);
                camera.transform.position = new Vector3(0f, 1.55f, -5f);
                Expect(!Bool(controller, "IsVrStudyFurnitureEligible", first), "Furniture outside the existing 2.2m reach cannot open the card.");
                camera.transform.position = new Vector3(0f, 1.55f, 0f);
                Set(controller, "enableVoiceGuidance", true);
                Set(controller, "voiceRouteIndex", 0);
                Phase(controller, "WaitingForTargetView");
                Expect(!Bool(controller, "IsVrStudyFurnitureEligible", second), "The first spoken pass cannot jump to a different route item.");

                var originalPosition = camera.transform.position;
                var originalRotation = camera.transform.rotation;
                CheckVirtualControllerRouting(controller, false);
                Expect(Bool(controller, "IsVrStudyFocusItem", first) && ReferenceEquals(Get(controller, "selectedStudyItem"), first), "Explicit selection pins the clicked target.");
                Expect(camera.transform.position == originalPosition && camera.transform.rotation == originalRotation && poseDriver.enabled, "Entering learning does not move/rotate the camera or disable native pose tracking.");
                CheckJoystickNavigation(controller);
                rig.transform.position = Vector3.zero;
                Call(controller, "SelectStudyItem", second, "Must be ignored");
                camera.transform.rotation = Quaternion.Euler(0f, 135f, 0f);
                Call(controller, "UpdateStudyItemMarkerVisibility");
                Call(controller, "UpdateSelectedStudyItemVisibility");
                Expect(ReferenceEquals(Get(controller, "selectedStudyItem"), first) && !Bool(controller, "ShouldHideSelectedStudyItem"), "Turning the head cannot replace or hide the pinned word.");
                camera.transform.rotation = originalRotation;
                Set(controller, "vrPhysicalWalkingGain", 8f);
                Set(controller, "vrPhysicalWalkingInitialized", true);
                Set(controller, "vrPreviousPhysicalHeadLocalPosition", camera.transform.localPosition);
                Set(controller, "vrPhysicalWalkingFrame", -1);
                var rigPosition = rig.transform.position;
                Call(controller, "ApplyVrPhysicalWalkingGain", camera.transform.localPosition + new Vector3(0.1f, 0f, 0.1f), Quaternion.Euler(0f, 10f, 0f));
                Expect(Vector3.Distance(rig.transform.position, rigPosition) > 0.01f && poseDriver.enabled, "Configured walking gain remains active during furniture learning without disabling native tracking.");
                Expect((Vector3)Get(controller, "vrPreviousPhysicalHeadLocalPosition") == camera.transform.localPosition + new Vector3(0.1f, 0f, 0.1f), "Walking continues updating its physical tracking samples.");
                rig.transform.position = rigPosition;
                CheckStandingWalkIgnoresWalls(controller, rig.transform, camera.transform, root.transform);
                CheckStandingBlocksMetaStickLocomotion(controller, root.transform);

                Phase(controller, "PlayingStorySegment");
                Expect(!Bool(controller, "CanLeaveVrStudyFocus"), "Next remains disabled during narration.");
                Call(controller, "AdvanceVoiceRouteAfterStorySegment", true);
                Expect(Bool(controller, "IsVrStudyFocusActive") && (int)Get(controller, "voiceRouteIndex") == 0, "Direct legacy advance cannot skip the current focused narration.");
                Call(controller, "UpdateVrStudyFocusHud");
                var hud = (GameObject)Get(controller, "vrFocusedStudyHud");
                Expect(hud != null && hud.activeSelf && hud.GetComponent<Canvas>().renderMode == RenderMode.WorldSpace, "Learning uses a world-space canvas.");
                var rect = (RectTransform)hud.transform;
                var bounds = furniture.GetComponent<Renderer>().bounds;
                var cardPosition = rect.position;
                var headToCard = Vector3.ProjectOnPlane(cardPosition - originalPosition, Vector3.up);
                var headToFurniture = Vector3.ProjectOnPlane(bounds.center - originalPosition, Vector3.up);
                Expect(headToCard.magnitude >= 0.4999f && headToCard.magnitude <= 1.0001f &&
                       Vector3.Angle(headToCard, headToFurniture) < 0.5f &&
                       cardPosition.z <= bounds.min.z &&
                       Mathf.Approximately(cardPosition.y, originalPosition.y),
                    "The card opens 0.5-1 m from the head, toward and in front of the furniture, at the eye height sampled on entry.");
                var panelView = (VrStudyPanelView)Get(controller, "vrStudyPanel");
                Expect(panelView != null && panelView.IsReadable, "The card is readable at its opening distance.");
                var airConditionerItem = new MnemonicItemData { word = "burbuja", anchorId = "focus_wall_unit" };
                points[airConditionerItem.word] = points[first.word];
                furnitureRoots[airConditionerItem.anchorId] = furniture.transform;
                var airConditionerCardPosition = (Vector3)Call(controller, "GetVrStudyPanelPosition", airConditionerItem);
                Expect(Vector3.Distance(airConditionerCardPosition, cardPosition) < 0.0001f,
                    "Air conditioner cards use the same eye height as other furniture.");
                furnitureRoots.Remove(airConditionerItem.anchorId);
                points.Remove(airConditionerItem.word);
                var cardRotation = rect.rotation;
                camera.transform.SetPositionAndRotation(originalPosition + Vector3.right + Vector3.up * 0.2f, Quaternion.Euler(0f, 135f, 0f));
                Call(controller, "UpdateVrStudyFocusHud");
                Expect(rect.position == cardPosition && Quaternion.Angle(cardRotation, rect.rotation) > 1f,
                    "The card turns toward the viewer without following later head translation or height changes.");
                foreach (var approach in new[] { Vector3.back * 0.1f, Vector3.right * 0.1f, Vector3.forward * 0.05f, Vector3.zero })
                {
                    camera.transform.position = cardPosition + approach;
                    Call(controller, "UpdateVrStudyFocusHud");
                    var planeDistance = Mathf.Abs(Vector3.Dot(camera.transform.position - rect.position, rect.forward));
                    Expect(planeDistance >= 0.2499f && Mathf.Approximately(rect.position.y, cardPosition.y),
                        "The panel plane stays at least 0.25 m from the headset, including overlap and crossing its anchor.");
                    Expect((Vector3)Get(controller, "vrFocusedStudyPanelPosition") == cardPosition,
                        "Clearance adjustments do not overwrite the furniture anchor.");
                    Expect(!panelView.IsReadable && !panelView.Next.Enabled && !panelView.Replay.Enabled &&
                           panelView.GetComponent<CanvasGroup>().alpha < 0.01f,
                        "A card closer than 0.35 m is faded out and its buttons are disabled.");
                }
                camera.transform.SetPositionAndRotation(originalPosition, originalRotation);
                Call(controller, "UpdateVrStudyFocusHud");
                Expect(rect.position == cardPosition, "Stepping away restores the original furniture-anchored position.");
                Expect(panelView.IsReadable && panelView.GetComponent<CanvasGroup>().alpha > 0.99f,
                    "Stepping back to the opening distance fades the card back in.");
                var view = (VrStudyPanelView)Get(controller, "vrStudyPanel");
                Expect(view != null && view.WordText.text == first.word && view.StoryText.text.Contains("estrella"), "Prefab view displays the clicked word and story.");
                Expect(Resources.Load<VrStudyPanelView>("UI/VrStudyPanel") != null, "The bundled prefab supports scenes without a custom Inspector override.");
                var capture = view.Capture.GetComponent<Button>();
                Expect(!view.Capture.Enabled && !capture.interactable && view.Capture.Label.text.Contains("Grip"),
                    "The world-anchored capture slot is an inert Grip hint for both ray and Unity UI input.");
                capture.onClick.Invoke();
                Call(controller, "HandleVrPanelButtonPress", view.Capture);
                Expect(!(bool)Get(controller, "isCapturingSnapshot"), "The capture hint cannot start a snapshot.");
                var next = view.Next;
                Expect(!next.Enabled && !next.GetComponent<Button>().interactable, "Both ray and UI Next buttons follow narration readiness.");
                next.GetComponent<Button>().onClick.Invoke();
                Expect((int)Get(controller, "voiceRouteIndex") == 0 && Bool(controller, "IsVrStudyFocusActive"), "Disabled UI Next cannot skip narration.");
                Phase(controller, "WaitingForStoryAdvance");
                Call(controller, "UpdateVrStudyFocusHud");
                Expect(next.Enabled && next.Label.text == "Next furniture", "Narration completion enables an explicit next-furniture action.");
                Physics.SyncTransforms();
                var nextRect = (RectTransform)next.transform;
                var nextRay = new Ray(originalPosition, nextRect.TransformPoint(nextRect.rect.center) - originalPosition);
                Expect(ReferenceEquals(Call(controller, "FindVrPanelButton", new object[] { nextRay, 8f, Vector3.zero }), next),
                    "The controller ray selects the world-space Next button.");
                var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                blocker.transform.SetParent(root.transform);
                blocker.transform.position = Vector3.Lerp(originalPosition, nextRect.TransformPoint(nextRect.rect.center), 0.5f);
                blocker.transform.localScale = Vector3.one * 0.2f;
                Physics.SyncTransforms();
                Expect(Call(controller, "FindVrPanelButton", new object[] { nextRay, 8f, Vector3.zero }) == null,
                    "Opaque room geometry blocks the ray to the learning card.");
                UnityEngine.Object.DestroyImmediate(blocker);
                CheckDrawOnTopWhenFurnitureObscuresCard(controller, view, furnitureRoots, root.transform,
                    first.anchorId, furniture.transform, nextRay);
                if (exportPreview) SavePreview(controller, camera, hud, view.WordImage);
                Set(controller, "isCapturingSnapshot", true);
                Expect(!Bool(controller, "CanLeaveVrStudyFocus"), "Snapshot saving cannot race a change to another word.");
                Set(controller, "isCapturingSnapshot", false);

                var clicks = new object[] { true, false, false };
                Call(controller, "ReadVrStudyClickEdges", clicks);
                Expect((bool)clicks[0], "A trigger press produces one click.");
                clicks = new object[] { true, false, false };
                Call(controller, "ReadVrStudyClickEdges", clicks);
                Expect(!(bool)clicks[0], "Holding the trigger does not auto-click again.");
                Call(controller, "ReadVrStudyClickEdges", new object[] { false, false, false });
                clicks = new object[] { true, true, true };
                Call(controller, "ReadVrStudyClickEdges", clicks);
                Expect((bool)clicks[0] && (bool)clicks[1] && (bool)clicks[2], "Released trigger/A/grip can be pressed again.");
                clicks = new object[] { true, true, true };
                Call(controller, "ReadVrStudyClickEdges", clicks);
                Expect(!(bool)clicks[0] && !(bool)clicks[1] && !(bool)clicks[2], "No held controller input repeats.");
                CheckPointerPressMapping();

                CheckVirtualControllerRouting(controller, true);
                Expect(!Bool(controller, "IsVrStudyFocusActive") && !hud.activeSelf && (int)Get(controller, "voiceRouteIndex") == 1, "Next releases the card and advances to the next furniture.");
                CheckJoystickNavigation(controller);
                rig.transform.position = rigPosition;
                Set(controller, "enableVoiceGuidance", false);
                Phase(controller, "Disabled");
                Call(controller, "SelectStudyItem", second, "No-voice check");
                Expect(Bool(controller, "CanLeaveVrStudyFocus"), "No-voice/debug sessions have a usable return action.");
                Call(controller, "ContinueFromVrStudyFocus");
                Expect(!Bool(controller, "IsVrStudyFocusActive"), "No-voice return cannot trap the participant.");
                Call(controller, "SelectStudyItem", first, "Tracking check");
                Set(controller, "vrHeadTrackingActive", false);
                Call(controller, "UpdateVrStudyFocusHud");
                Expect(!hud.activeSelf && Bool(controller, "IsVrStudyFocusActive"), "Tracking loss hides the card without replacing its selected word.");
                Set(controller, "vrHeadTrackingActive", true);
                Call(controller, "UpdateVrStudyFocusHud");
                Expect(hud.activeSelf && Bool(controller, "IsVrStudyFocusItem", first), "Tracking recovery restores the same learning card.");
                Phase(controller, "Error");
                Expect(Bool(controller, "CanLeaveVrStudyFocus"), "Audio failures expose a safe return path.");
                Call(controller, "EndVrStudyFocus", "Checks complete");
                Set(controller, "enableVrStudyMode", false);
                Expect(!Bool(controller, "UsesVrClickToStudy"), "Desktop study keeps its existing interaction mode.");
                Debug.Log("VR CLICK-TO-LEARN CHECK PASSED: " + checks + "; no Play Mode, no XR initialization, no scene/package writes.");
            }
            finally
            {
                if (controller != null)
                {
                    DestroyField(controller, "vrFocusedStudyHud");
                    DestroyField(controller, "studyFurnitureOutlineRoot");
                    DestroyField(controller, "studyFurnitureOutlineMaterial");
                    Set(controller, "vrFocusedStudyItem", null);
                    Set(controller, "vrTrackedPoseDriver", null);
                }
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(rig);
                UnityEngine.Object.DestroyImmediate(image);
                RoomSpecCatalog.SetCurrentRoom(originalRoom);
            }
        }

        // Pilot case: an AC behind a bookshelf. The card draws over the room only while other furniture
        // overlaps or hides it; walls and the clicked furniture keep normal depth testing.
        private static void CheckDrawOnTopWhenFurnitureObscuresCard(MemoryPalaceExperimentController controller,
            VrStudyPanelView view, Dictionary<string, Transform> furnitureRoots, Transform fixtureRoot,
            string clickedAnchorId, Transform clickedFurniture, Ray nextRay)
        {
            const string shelfId = "focus_bookshelf";
            var next = view.Next;
            var cardPosition = view.transform.position;
            bool AllDefault() => view.GetComponentsInChildren<Graphic>(true).All(g => g.material == g.defaultMaterial);
            bool AllOnTop() => view.GetComponentsInChildren<Graphic>(true).All(g =>
                g.material != g.defaultMaterial && g.material.GetInt("unity_GUIZTestMode") == (int)CompareFunction.Always);
            void Refresh()
            {
                Physics.SyncTransforms();
                Call(controller, "UpdateVrStudyFocusHud");
            }

            Refresh();
            Expect(!view.DrawsOnTop && AllDefault() && Get(controller, "vrStudyPanelBlockingAnchorId") == null,
                "With no other furniture in the way, the card keeps depth-tested drawing.");

            // Within 0.5 m the card also draws on top, while the existing fade still applies.
            var viewerHead = ((Camera)Get(controller, "runtimeCamera")).transform;
            var headPosition = viewerHead.position;
            var towardHead = Vector3.ProjectOnPlane(headPosition - cardPosition, Vector3.up).normalized;
            viewerHead.position = new Vector3(cardPosition.x, headPosition.y, cardPosition.z) + towardHead * 0.45f;
            Refresh();
            Expect(view.DrawsOnTop && AllOnTop() && view.ViewerDistance < 0.5f && view.IsReadable &&
                   view.GetComponent<CanvasGroup>().alpha < 0.99f,
                "Within 0.5 m the card draws on top and still fades.");
            viewerHead.position = headPosition;
            Refresh();
            Expect(!view.DrawsOnTop && AllDefault() && Get(controller, "vrStudyPanelBlockingAnchorId") == null,
                "Stepping back beyond 0.5 m restores depth-tested drawing.");

            var shelf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shelf.name = "Bookshelf";
            shelf.transform.SetParent(fixtureRoot);
            shelf.transform.position = cardPosition + Vector3.forward * 0.05f;
            shelf.transform.localScale = new Vector3(1.4f, 0.5f, 0.3f);
            furnitureRoots[shelfId] = shelf.transform;
            try
            {
                Refresh();
                Expect(view.DrawsOnTop && AllOnTop() && (string)Get(controller, "vrStudyPanelBlockingAnchorId") == shelfId,
                    "Other furniture overlapping the card switches it to drawing on top.");
                Expect(ReferenceEquals(Call(controller, "FindVrPanelButton", new object[] { nextRay, 8f, Vector3.zero }), next),
                    "Card buttons drawn on top stay clickable through the overlapping furniture.");
                CheckPointerFollowsCardOnTop(controller, view, nextRay);

                furnitureRoots[clickedAnchorId] = shelf.transform;
                furnitureRoots.Remove(shelfId);
                Refresh();
                Expect(!view.DrawsOnTop && AllDefault(), "The clicked furniture itself does not switch the card on top.");
                furnitureRoots[clickedAnchorId] = clickedFurniture;
                furnitureRoots[shelfId] = shelf.transform;

                var head = nextRay.origin;
                shelf.transform.position = Vector3.Lerp(head, cardPosition, 0.5f);
                shelf.transform.localScale = new Vector3(1.4f, 1f, 0.1f);
                Refresh();
                Expect(view.DrawsOnTop && AllOnTop(), "Other furniture between the head and the card switches it on top.");

                furnitureRoots.Remove(shelfId);
                Refresh();
                Expect(!view.DrawsOnTop && AllDefault() && Get(controller, "vrStudyPanelBlockingAnchorId") == null,
                    "A wall or other non-furniture object does not switch the card on top.");
                Expect(Call(controller, "FindVrPanelButton", new object[] { nextRay, 8f, Vector3.zero }) == null,
                    "A non-furniture object in front still blocks clicks on a normally drawn card.");
            }
            finally
            {
                furnitureRoots[clickedAnchorId] = clickedFurniture;
                furnitureRoots.Remove(shelfId);
                UnityEngine.Object.DestroyImmediate(shelf);
            }
            Refresh();
            Expect(!view.DrawsOnTop && AllDefault(), "Removing the furniture restores normal drawing.");
        }

        // The on-top card ignores depth and would paint over the pointer's blue sphere and line, so they
        // switch to an on-top material drawn after the card, and back when the card draws normally.
        private static void CheckPointerFollowsCardOnTop(MemoryPalaceExperimentController controller, VrStudyPanelView view, Ray ray)
        {
            var line = new GameObject("Pointer check line").AddComponent<LineRenderer>();
            line.positionCount = 2;
            var normalLineMaterial = new Material(Shader.Find("Sprites/Default"));
            line.sharedMaterial = normalLineMaterial;
            var reticle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var reticleRenderer = reticle.GetComponent<Renderer>();
            var normalReticleMaterial = reticleRenderer.sharedMaterial;
            Set(controller, "vrPointerLine", line);
            Set(controller, "vrPointerReticle", reticle);
            try
            {
                bool OnTop(Material m) => m != null && m.GetInt("unity_GUIZTestMode") == (int)CompareFunction.Always &&
                                          m.renderQueue >= (int)RenderQueue.Overlay;
                Expect(view.DrawsOnTop, "Pointer check starts with the card drawn on top.");
                Call(controller, "UpdateVrPointerVisual", ray.origin, ray.GetPoint(1f), true);
                Expect(OnTop(line.sharedMaterial) && OnTop(reticleRenderer.sharedMaterial),
                    "While the card is on top, the pointer line and sphere draw on top of it.");
                view.SetDrawOnTop(false);
                Call(controller, "UpdateVrPointerVisual", ray.origin, ray.GetPoint(1f), true);
                Expect(line.sharedMaterial == normalLineMaterial && reticleRenderer.sharedMaterial == normalReticleMaterial,
                    "When the card draws normally, the pointer gets its normal depth-tested materials back.");
                view.SetDrawOnTop(true);
            }
            finally
            {
                Set(controller, "vrPointerLine", null);
                Set(controller, "vrPointerReticle", null);
                UnityEngine.Object.DestroyImmediate(line.gameObject);
                UnityEngine.Object.DestroyImmediate(reticle);
                UnityEngine.Object.DestroyImmediate(normalLineMaterial);
            }
        }

        private static void CheckPointerPressMapping()
        {
            var method = typeof(MemoryPalaceExperimentController).GetMethod("ResolveVrPointerPress", Private | BindingFlags.Static);
            for (var mask = 0; mask < 16; mask++)
            {
                var trigger = (mask & 1) != 0;
                var primary = (mask & 2) != 0;
                var grip = (mask & 4) != 0;
                var editorSelect = (mask & 8) != 0;
                var expected = grip ? "Capture" : trigger ? "Next" : primary || editorSelect ? "Select" : "None";
                Expect(method.Invoke(null, new object[] { trigger, primary, grip, editorSelect }).ToString() == expected,
                    "Selection, capture and Next stay exclusive for press combination " + mask);
            }
        }

        private static void CheckVirtualControllerRouting(MemoryPalaceExperimentController controller, bool checkNext)
        {
            var inputManager = typeof(InputSystem).GetField("s_Manager", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            var editModeUpdates = inputManager.GetType().GetProperty("runPlayerUpdatesInEditMode");
            var previousUpdates = (bool)editModeUpdates.GetValue(inputManager);
            var right = InputSystem.AddDevice("OculusTouchController");
            var left = InputSystem.AddDevice("OculusTouchController");
            try
            {
                editModeUpdates.SetValue(inputManager, true);
                InputSystem.SetDeviceUsage(right, UnityEngine.InputSystem.CommonUsages.RightHand);
                InputSystem.SetDeviceUsage(left, UnityEngine.InputSystem.CommonUsages.LeftHand);
                var read = typeof(MemoryPalaceExperimentController).GetMethod("ReadInputSystemQuestButtons", Private | BindingFlags.Static);
                void Button(UnityEngine.InputSystem.InputDevice device, string control, float value)
                {
                    using (StateEvent.From(device, out var inputEvent))
                    {
                        device.GetChildControl<AxisControl>(control).WriteValueIntoEvent(value, inputEvent);
                        InputSystem.QueueEvent(inputEvent);
                    }
                    InputSystem.Update();
                }
                void CheckButtons(bool trigger, bool primary, bool grip, string message)
                {
                    var values = new object[] { false, false, false };
                    read.Invoke(null, values);
                    Expect((bool)values[0] == trigger && (bool)values[1] == primary && (bool)values[2] == grip, message);
                }
                void Handle() => Call(controller, "HandleVrPointer");
                Call(controller, "ReadVrStudyClickEdges", new object[] { false, false, false });
                Set(controller, "nextVrActionTime", 0f);
                if (checkNext)
                {
                    Call(controller, "UpdateVrFurnitureFocusMode");
                    Phase(controller, "PlayingStorySegment");
                    Button(right, "trigger", 1f);
                    Handle();
                    Expect((int)Get(controller, "voiceRouteIndex") == 0, "The main trigger cannot interrupt narration.");
                    Phase(controller, "WaitingForStoryAdvance");
                    Handle();
                    Expect((int)Get(controller, "voiceRouteIndex") == 0, "A held trigger cannot auto-advance when narration ends.");
                    Button(right, "trigger", 0f);
                    Handle();
                    Button(left, "trigger", 1f);
                    Handle();
                    return;
                }

                Button(left, "primaryButton", 1f);
                CheckButtons(false, false, false, "Left X does not select or capture.");
                Handle();
                Expect(!Bool(controller, "IsVrStudyFocusActive"), "X cannot open nearby furniture.");
                Button(left, "primaryButton", 0f);
                Handle();
                foreach (var device in new[] { left, right })
                {
                    Button(device, "trigger", 1f);
                    CheckButtons(true, false, false, "Either trigger supplies only Next.");
                    Handle();
                    Expect(!Bool(controller, "IsVrStudyFocusActive"), "Trigger cannot select furniture while searching.");
                    Button(device, "trigger", 0f);
                    Handle();
                    Button(device, "grip", 1f);
                    CheckButtons(false, false, true, "Either Grip supplies only capture.");
                    Handle();
                    Expect(!Bool(controller, "IsVrStudyFocusActive") && !(bool)Get(controller, "isCapturingSnapshot"),
                        "Grip without a selected word does not select or capture.");
                    Button(device, "grip", 0f);
                    Handle();
                }
                Button(right, "primaryButton", 1f);
                CheckButtons(false, true, false, "Right A supplies only selection.");
                Handle();
                Expect(Bool(controller, "IsVrStudyFocusActive") && !(bool)Get(controller, "isCapturingSnapshot"),
                    "A opens nearby furniture via the actual pointer handler without capturing.");
            }
            finally
            {
                InputSystem.RemoveDevice(right);
                InputSystem.RemoveDevice(left);
                editModeUpdates.SetValue(inputManager, previousUpdates);
                typeof(InputSystem).GetMethod("Update", BindingFlags.Static | BindingFlags.NonPublic,
                    null, new[] { typeof(InputUpdateType) }, null).Invoke(null, new object[] { InputUpdateType.Editor });
                Call(controller, "ReadVrStudyClickEdges", new object[] { false, false, false });
            }
        }

        // VR-06: tracked head movement into or through a virtual wall must never push the rig,
        // otherwise the virtual room drifts away from the physical floor calibration.
        private static void UseSeatedMovement(MemoryPalaceExperimentController controller)
        {
            var field = typeof(MemoryPalaceExperimentController).GetField("vrStudyMovement", Private);
            field.SetValue(controller, Enum.Parse(field.FieldType, "ControllerSeated"));
        }

        // Standing mode is calibrated to the physical floor: Meta's own stick turn/slide groups must be off
        // there and restored afterwards, while seated mode keeps them.
        private static void CheckStandingBlocksMetaStickLocomotion(MemoryPalaceExperimentController controller, Transform fixtureRoot)
        {
            var movementField = typeof(MemoryPalaceExperimentController).GetField("vrStudyMovement", Private);
            var originalMovement = movementField.GetValue(controller);
            var rigRoot = new GameObject("Meta rig check").transform;
            rigRoot.SetParent(fixtureRoot);
            GameObject Child(string name, bool active)
            {
                var child = new GameObject(name);
                child.transform.SetParent(rigRoot);
                child.SetActive(active);
                return child;
            }
            var rightSticks = Child("LocomotionControllerInteractorGroup", true);
            var leftSticks = Child("LocomotionControllerInteractorGroup", true);
            var gestures = Child("MicroGesturesLocomotionHandInteractorGroup", false);
            var rays = Child("ControllerRayInteractor", true);
            var rightInteractor = rightSticks.AddComponent<BestSelectInteractorGroup>();
            var leftInteractor = leftSticks.AddComponent<BestSelectInteractorGroup>();
            LocomotionEventsConnection Connection(GameObject target)
            {
                var connection = target.AddComponent<LocomotionEventsConnection>();
                connection.InjectHandlers(new List<ILocomotionEventHandler>());
                connection.InjectOptionalBroadcasters(new List<ILocomotionEventBroadcaster>());
                typeof(LocomotionEventsConnection).GetMethod("Start", Private).Invoke(connection, null);
                return connection;
            }
            var rightConnection = Connection(rightSticks);
            var leftConnection = Connection(leftSticks);
            var gestureConnection = Connection(gestures);
            gestureConnection.enabled = false;
            var forwarded = 0;
            rightConnection.WhenLocomotionPerformed += _ => forwarded++;
            leftConnection.WhenLocomotionPerformed += _ => forwarded++;
            var rayButton = rays.AddComponent<Button>();
            var buttonClicks = 0;
            rayButton.onClick.AddListener(() => buttonClicks++);
            // Reproduce the real SDK writer, which runs after the experiment's Update.
            var sdkGate = Child("ScrollLocomotionGate", true);
            var activeState = sdkGate.AddComponent<GameObjectActiveState>();
            activeState.InjectSourceGameObject(rigRoot.gameObject);
            var tracker = sdkGate.AddComponent<ActiveStateTracker>();
            tracker.InjectActiveState(activeState);
            tracker.InjectOptionalGameObjects(new List<GameObject> { rightSticks, leftSticks });
            tracker.InjectOptionalMonoBehaviours(new List<MonoBehaviour>());
            typeof(ActiveStateTracker).GetMethod("Start", Private).Invoke(tracker, null);
            // Start initially hides the dependents. Capture their intended original active state.
            rightSticks.SetActive(true);
            leftSticks.SetActive(true);
            try
            {
                movementField.SetValue(controller, Enum.Parse(movementField.FieldType, "PhysicalStanding"));
                Expect(Bool(controller, "get_UsesFixedPhysicalRoom"), "Standing VR mode uses the calibrated physical room.");
                Call(controller, "SetMetaStickLocomotionBlocked", rigRoot, true);
                Expect(!rightSticks.activeSelf && !leftSticks.activeSelf && !gestures.activeSelf && rays.activeSelf,
                    "Standing mode switches off Meta's stick and gesture locomotion groups, not other interactors.");
                Expect(!rightInteractor.enabled && !leftInteractor.enabled && !rightConnection.enabled && !leftConnection.enabled,
                    "Standing mode also disables locomotion processing and event forwarding.");
                typeof(ActiveStateTracker).GetMethod("Update", Private).Invoke(tracker, null);
                Expect(rightSticks.activeSelf && leftSticks.activeSelf,
                    "The real SDK tracker can reactivate both locomotion GameObjects after the experiment Update.");
                rightConnection.HandleLocomotionEvent(new LocomotionEvent(1, Vector3.forward, LocomotionEvent.TranslationType.Velocity));
                leftConnection.HandleLocomotionEvent(new LocomotionEvent(2, Quaternion.Euler(0, 30, 0), LocomotionEvent.RotationType.Relative));
                Expect(forwarded == 0 && !rightInteractor.enabled && !leftInteractor.enabled,
                    "Neither movement nor turning is forwarded even in the SDK reactivation interval.");
                Call(controller, "SetMetaStickLocomotionBlocked", rigRoot, true);
                Expect(!rightSticks.activeSelf && !leftSticks.activeSelf,
                    "Subsequent standing frames reassert the block rather than returning on a cached flag.");
                rayButton.onClick.Invoke();
                Expect(rays.activeSelf && rayButton.enabled && rayButton.interactable && buttonClicks == 1 && tracker.enabled,
                    "Ray/button interaction and the SDK scroll gate remain enabled during the locomotion block.");
                Call(controller, "SetMetaStickLocomotionBlocked", rigRoot, false);
                Expect(rightSticks.activeSelf && leftSticks.activeSelf && !gestures.activeSelf,
                    "Leaving standing mode restores each group's original active state.");
                Expect(rightInteractor.enabled && leftInteractor.enabled && rightConnection.enabled && leftConnection.enabled && !gestureConnection.enabled,
                    "Leaving standing mode restores original enabled states, including originally disabled components.");
                rightConnection.HandleLocomotionEvent(new LocomotionEvent(1, Vector3.forward, LocomotionEvent.TranslationType.Velocity));
                leftConnection.HandleLocomotionEvent(new LocomotionEvent(2, Quaternion.Euler(0, 30, 0), LocomotionEvent.RotationType.Relative));
                Expect(forwarded == 2, "Restored seated locomotion forwards movement and turning again.");
                movementField.SetValue(controller, Enum.Parse(movementField.FieldType, "ControllerSeated"));
                Expect(!Bool(controller, "get_UsesFixedPhysicalRoom"), "Seated mode keeps Meta's stick locomotion.");
                Call(controller, "SetMetaStickLocomotionBlocked", rigRoot, true);
                Call(controller, "OnDisable");
                Expect(rightSticks.activeSelf && leftSticks.activeSelf && rightConnection.enabled && leftConnection.enabled,
                    "Disabling the experiment releases its SDK locomotion overrides.");
                Call(controller, "SetMetaStickLocomotionBlocked", rigRoot, true);
                var replacementRig = Child("ReplacementRig", true);
                var replacementGroup = new GameObject("LocomotionControllerInteractorGroup");
                replacementGroup.transform.SetParent(replacementRig.transform, false);
                var replacementConnection = Connection(replacementGroup);
                Call(controller, "SetMetaStickLocomotionBlocked", replacementRig.transform, true);
                Expect(rightSticks.activeSelf && rightConnection.enabled && !replacementGroup.activeSelf && !replacementConnection.enabled,
                    "Replacing the rig restores the old rig and blocks the new rig even when the mode is unchanged.");
                Call(controller, "SetMetaStickLocomotionBlocked", null, false);
                Expect(replacementGroup.activeSelf && replacementConnection.enabled,
                    "The replacement rig also regains its original locomotion state on release.");
            }
            finally
            {
                Call(controller, "SetMetaStickLocomotionBlocked", rigRoot, false);
                movementField.SetValue(controller, originalMovement);
                UnityEngine.Object.DestroyImmediate(rigRoot.gameObject);
            }
        }

        private static void CheckStandingWalkIgnoresWalls(MemoryPalaceExperimentController controller, Transform rig, Transform head, Transform fixtureRoot)
        {
            var movementField = typeof(MemoryPalaceExperimentController).GetField("vrStudyMovement", Private);
            var originalMovement = movementField.GetValue(controller);
            var originalRoomRoot = Get(controller, "roomRoot");
            var originalGain = Get(controller, "vrPhysicalWalkingGain");
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var roomRoot = originalRoomRoot as Transform;
                if (roomRoot == null)
                {
                    roomRoot = fixtureRoot;
                    Set(controller, "roomRoot", roomRoot);
                }

                wall.name = "VR-06 check wall";
                wall.transform.SetParent(roomRoot, true);
                // Start beyond any room footprint: the former footprint clamp pushed the rig
                // back here even when no extra (gain) movement was requested.
                var outside = new Vector3(20f, 0f, 0f);
                wall.transform.position = head.position + outside + new Vector3(0.25f, 0f, 0f);
                wall.transform.localScale = new Vector3(0.1f, 3f, 3f);
                Physics.SyncTransforms();
                var rigPosition = rig.position;

                foreach (var movement in new[] { 2, 1 })
                {
                    movementField.SetValue(controller, Enum.ToObject(movementField.FieldType, movement));
                    Set(controller, "vrPhysicalWalkingGain", movement == 2 ? 8f : 1f);
                    Set(controller, "vrPhysicalWalkingInitialized", true);
                    Set(controller, "vrPreviousPhysicalHeadLocalPosition", head.localPosition + outside);
                    Set(controller, "vrPreviousPhysicalHeadLocalRotation", head.localRotation);
                    Set(controller, "vrPhysicalWalkingFrame", -1);
                    Call(controller, "ApplyVrPhysicalWalkingGain", head.localPosition + outside + new Vector3(0.5f, 0f, 0f), head.localRotation);
                    Expect(rig.position == rigPosition,
                        movement == 2
                            ? "Standing 1:1 walking through a virtual wall leaves the rig and room calibration unchanged."
                            : "Seated 1x tracked movement through a virtual wall leaves the rig unchanged.");
                    rig.position = rigPosition;
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(wall);
                movementField.SetValue(controller, originalMovement);
                Set(controller, "roomRoot", originalRoomRoot);
                Set(controller, "vrPhysicalWalkingGain", originalGain);
                Physics.SyncTransforms();
            }
        }

        private static void CheckJoystickNavigation(MemoryPalaceExperimentController controller)
        {
            var originalGamepad = Gamepad.current;
            var originalAction = Get(controller, "vrMoveAction");
            var inputManager = typeof(InputSystem).GetField("s_Manager", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            var editModeUpdates = inputManager.GetType().GetProperty("runPlayerUpdatesInEditMode");
            var originalEditModeUpdates = (bool)editModeUpdates.GetValue(inputManager);
            // OpenXR's DPad device can shadow the built-in Dpad control layout
            // (layout names are case-insensitive). Keep this fixture independent
            // of enabled XR features without replacing either global layout.
            const string dpadLayout = "MemoryPalaceCheckDpadControl";
            const string gamepadLayout = "MemoryPalaceCheckGamepad";
            Gamepad gamepad = null;
            InputAction moveAction = null;
            try
            {
                InputSystem.RegisterLayout<DpadControl>(dpadLayout);
                InputSystem.RegisterLayout(@"{
                    ""name"": ""MemoryPalaceCheckGamepad"",
                    ""extend"": ""Gamepad"",
                    ""controls"": [{ ""name"": ""dpad"", ""layout"": ""MemoryPalaceCheckDpadControl"" }]
                }");
                gamepad = (Gamepad)InputSystem.AddDevice(gamepadLayout);
                moveAction = new InputAction("Regression movement", InputActionType.Value, gamepad.leftStick.path, expectedControlType: "Vector2");
                editModeUpdates.SetValue(inputManager, true);
                moveAction.Enable();
                Set(controller, "vrMoveAction", moveAction);
                InputSystem.QueueStateEvent(gamepad, new GamepadState { leftStick = Vector2.up });
                InputSystem.Update();
                Expect(moveAction.ReadValue<Vector2>().y > 0.9f, "The simulated joystick supplies forward movement.");
                Call(controller, "HandleVrLocomotion");
                Expect((bool)Get(controller, "vrControllerMoveInputActive"),
                    "Joystick navigation remains available during furniture focus and after closing it.");
            }
            finally
            {
                Set(controller, "vrMoveAction", originalAction);
                moveAction?.Dispose();
                if (gamepad != null) InputSystem.RemoveDevice(gamepad);
                InputSystem.RemoveLayout(gamepadLayout);
                InputSystem.RemoveLayout(dpadLayout);
                originalGamepad?.MakeCurrent();
                editModeUpdates.SetValue(inputManager, originalEditModeUpdates);
                typeof(InputSystem).GetMethod("Update", BindingFlags.Static | BindingFlags.NonPublic,
                    null, new[] { typeof(InputUpdateType) }, null).Invoke(null, new object[] { InputUpdateType.Editor });
            }
        }

        private static void SavePreview(MemoryPalaceExperimentController controller, Camera camera, GameObject hud, RawImage wordImage)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                throw new InvalidOperationException("Preview rendering requires a graphics device, not -nographics.");
            var target = new RenderTexture(1440, 1280, 24);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var previousTexture = wordImage.texture;
            var previousRotation = camera.transform.rotation;
            var photo = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            var occluder = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var material = new Material(Shader.Find("Unlit/Color"));
            try
            {
                var resource = Resources.Load<Texture2D>("WordImages/estrella");
                if (resource != null) wordImage.texture = resource;
                material.color = new Color(0.8f, 0.82f, 0.84f);
                occluder.GetComponent<Renderer>().sharedMaterial = material;
                camera.transform.LookAt(hud.transform.position);
                occluder.transform.position = hud.transform.position + camera.transform.forward;
                occluder.transform.localScale = new Vector3(10f, 10f, 0.1f);
                camera.targetTexture = target;
                camera.aspect = (float)target.width / target.height;
                camera.stereoTargetEye = StereoTargetEyeMask.None;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                photo.ReadPixels(new Rect(0f, 0f, target.width, target.height), 0, 0);
                photo.Apply();
                var card = (RectTransform)hud.transform.Find("LearningCard");
                var sample = camera.WorldToViewportPoint(card.TransformPoint(new Vector3(card.rect.xMin + 10f, 0f, 0f)));
                var color = photo.GetPixel(Mathf.Clamp((int)(sample.x * target.width), 0, target.width - 1),
                    Mathf.Clamp((int)(sample.y * target.height), 0, target.height - 1));
                Expect(color.r < 0.3f && color.g < 0.3f && color.b < 0.35f,
                    "Actual render shows the world-space learning card in front of geometry behind it. Sample=" + color);
                var path = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../vr-click-study-preview.png"));
                System.IO.File.WriteAllBytes(path, photo.EncodeToPNG());
                Debug.Log("VR FOCUS PREVIEW SAVED: " + path);
                var cleanSnapshot = (Texture2D)Call(controller, "CaptureCurrentCameraSnapshot", target.width, target.height);
                try
                {
                    var cleanPixel = cleanSnapshot.GetPixel((int)(sample.x * target.width), (int)(sample.y * target.height));
                    Expect(cleanPixel.r > 0.45f && cleanPixel.g > 0.45f && cleanPixel.b > 0.45f,
                        "The actual snapshot renderer omits the world-space learning card. Sample=" + cleanPixel);
                    Expect(hud.activeSelf && hud.GetComponent<Canvas>().enabled,
                        "The learning card is restored after clean snapshot capture.");
                }
                finally { UnityEngine.Object.DestroyImmediate(cleanSnapshot); }
            }
            finally
            {
                camera.targetTexture = previousTarget;
                camera.transform.rotation = previousRotation;
                RenderTexture.active = previousActive;
                wordImage.texture = previousTexture;
                UnityEngine.Object.DestroyImmediate(occluder);
                UnityEngine.Object.DestroyImmediate(material);
                UnityEngine.Object.DestroyImmediate(photo);
                UnityEngine.Object.DestroyImmediate(target);
            }
        }

        private static FieldInfo Field(string name) => typeof(MemoryPalaceExperimentController).GetField(name, Private);
        private static object Get(object target, string name) => Field(name).GetValue(target);
        private static void Set(object target, string name, object value) => Field(name).SetValue(target, value);
        private static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Private | BindingFlags.Static).Invoke(target, args);
        private static bool Bool(object target, string name, params object[] args) => (bool)Call(target, name, args);
        private static void Phase(object target, string name) => Set(target, "voiceRoutePhase", Enum.Parse(Field("voiceRoutePhase").FieldType, name));
        private static void DestroyField(object target, string name)
        {
            var value = Get(target, name) as UnityEngine.Object;
            if (value != null) UnityEngine.Object.DestroyImmediate(value);
            Set(target, name, null);
        }
        private static void Expect(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            checks++;
        }
        public static void RunBatch()
        {
            try
            {
                Run();
                ParticipantStoryEnglishChecks.Run();
                BuilderDeleteShortcutChecks.Run();
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
        public static void RunPreviewBatch()
        {
            exportPreview = true;
            RunBatch();
        }
    }
}
