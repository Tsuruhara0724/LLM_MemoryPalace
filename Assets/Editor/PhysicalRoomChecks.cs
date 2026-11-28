using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MemPalaceLLM.Editor
{
    public static class PhysicalRoomChecks
    {
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        private static int checks;

        [MenuItem("Tools/Memory Palace/Check Fixed Room and Ghost Entry")]
        public static void Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Run outside Play Mode.");
            checks = 0;
            CheckMapping();
            CheckUsableWalkingArea();
            CheckFloors();
            CheckController();
            CheckBuiltRoom();
            Debug.Log($"PHYSICAL ROOM CHECKS PASSED: {checks}; rigid mapping, floor holes, obstacle clearance, no teleport, START gates, recovery and ghost rendering. No headset acceptance implied.");
        }

        private static void Expect(bool value, string message)
        { checks++; if (!value) throw new InvalidOperationException(message); }

        private static void CheckMapping()
        {
            foreach (float yaw in new[] { 0f, 37f, -89f, 179f })
            {
                var rotation = Quaternion.Euler(0, yaw, 0);
                var offset = new Vector3(-7, 0, 13);
                Vector3 Raw(Vector3 p) => offset + rotation * p;
                var calibration = new FixedRoomCalibration();
                Expect(calibration.TryCalibrate(Raw(new Vector3(.5f, 1.6f, .5f)), Raw(new Vector3(11.5f, 1.7f, .5f)),
                    Raw(new Vector3(.5f, 1.5f, 5.5f)), new Vector2(12, 6), .5f, .15f, out _), "Translated/rotated markers must calibrate.");
                foreach (var p in new[] { new Vector3(1, 1.2f, 1), new Vector3(6, 1.8f, 3), new Vector3(11, .8f, 5) })
                    Expect(Vector3.Distance(calibration.ToRoom(Raw(p)), p) < 0.0001f, "Arbitrary entry points and real eye heights must map without a spawn offset.");
                Expect(Mathf.Abs(Vector3.Distance(calibration.ToRoom(Raw(Vector3.one)), calibration.ToRoom(Raw(Vector3.one + Vector3.right))) - 1) < 0.0001f,
                    "One real meter remains one virtual meter.");
            }
            var c = new FixedRoomCalibration();
            Expect(!c.TryCalibrate(new(.5f, 1, .5f), new(9, 1, .5f), new(.5f, 1, 5.5f), new(12, 6), .5f, .15f, out _),
                "Wrong length must fail instead of fitting a scale factor.");
            Expect(!c.TryCalibrate(new(.5f, 1, .5f), new(11.5f, 1, .5f), new(.5f, 1, -4.5f), new(12, 6), .5f, .15f, out _),
                "Wrong side / mirrored C must fail.");
            Expect(!c.TryCalibrate(new(float.NaN, 1, 0), Vector3.one, Vector3.zero, new(12, 6), .5f, .15f, out _), "Invalid tracking cannot calibrate.");

            // Two-point (A, B) controller calibration with the optional C check, in the 10.5 x 5 m room.
            var size = new Vector2(10.5f, 5f);
            var turn = Quaternion.Euler(0, 61, 0);
            var shift = new Vector3(3, 0, -2);
            Vector3 Floor(Vector3 p) => shift + turn * p + Vector3.up * .05f; // Controller resting on the floor.
            var two = new FixedRoomCalibration();
            Expect(two.TryCalibrate(Floor(new(.5f, 0, .5f)), Floor(new(10f, 0, .5f)), size, .5f, .15f, out _) &&
                   two.verificationError < 0, "A and B alone calibrate; C is optional.");
            Expect(Vector3.Distance(two.ToRoom(Floor(new(6, 0, 3))), new Vector3(6, 0, 3)) < .06f,
                "Two-point calibration maps the room 1:1.");
            Expect(two.TryVerifyMarkerC(Floor(new(.5f, 0, 4.5f)), size, .5f, .15f, out _) && two.valid && two.verificationError < .01f,
                "A correct C keeps the calibration.");
            Expect(!two.TryVerifyMarkerC(Floor(new(.5f, 0, -3.5f)), size, .5f, .15f, out var cError) && !two.valid &&
                   cError.Contains("off by"), "C on the wrong side of A-B invalidates the calibration and reports the error.");
            Expect(!two.TryCalibrate(Floor(new(.5f, 0, .5f)), Floor(new(11.5f, 0, .5f)), size, .5f, .15f, out var abError) &&
                   abError.Contains("measured 11.00 m") && abError.Contains("expected 9.50 m"), "A-B errors report measured and expected distances.");
            Expect(!FixedRoomCalibration.InsideSafeRoom(new(.2f, 3), new(12, 6), .5f), "Measured-room margin remains enforced during ghost entry.");
        }

        private static void CheckUsableWalkingArea()
        {
            var size = new Vector2(10.5f, 5);
            foreach (var yaw in new[] { 0f, 37f, -92f })
            {
                var rotation = Quaternion.Euler(0, yaw, 0);
                var offset = new Vector3(8, 0, -4);
                Vector3 Raw(Vector3 p) => offset + rotation * p;
                var calibration = new FixedRoomCalibration();
                Expect(calibration.TryCalibrate(Raw(new(0, 1.6f, 0)), Raw(new(10.5f, 1.6f, 0)),
                    Raw(new(0, 1.6f, 5)), size, 0, .15f, out _), "Usable-area corner markers accept AB=10.5 m and AC=5 m.");
                var a = calibration.ToRoom(Raw(new(3, 1.6f, 2)));
                var b = calibration.ToRoom(Raw(new(4, 1.6f, 2)));
                Expect(Vector3.Distance(a, new Vector3(3, 1.6f, 2)) < .0001f &&
                    Mathf.Abs(Vector3.Distance(a, b) - 1) < .0001f, "Corner calibration retains the measured position and 1:1 distance.");
                Expect(!calibration.TryCalibrate(Raw(Vector3.zero), Raw(new(11, 0, 0)), Raw(new(0, 0, 5)),
                    size, 0, .15f, out _), "The old 11 m span cannot silently rescale the new area.");
                Expect(!calibration.TryCalibrate(Raw(Vector3.zero), Raw(new(10.5f, 0, 0)), Raw(new(0, 0, -5)),
                    size, 0, .15f, out _), "Corner calibration still rejects mirrored C.");
            }
            var root = new GameObject("Usable walking area checks") { hideFlags = HideFlags.HideAndDontSave };
            root.SetActive(false);
            try
            {
                var controller = root.AddComponent<MemoryPalaceExperimentController>();
                object Get(string name) => controller.GetType().GetField(name, Private).GetValue(controller);
                object Call(string name, params object[] args) => controller.GetType().GetMethod(name, Private).Invoke(controller, args);
                Expect((float)Get("selfRoomPhysicalLengthMeters") == 10.5f && (float)Get("selfRoomPhysicalWidthMeters") == 5 &&
                    (float)Get("physicalMarkerInset") == 0 && (float)Get("selfRoomVirtualMetersPerPhysicalMeter") == 1,
                    "Controller defaults use the measured area, zero corner inset and unit scale.");
                object[] bounds = { 0, 0, 0, 0 }; Call("GetSelfRoomBuildAreaCellBounds", bounds);
                var minX = (int)bounds[0]; var maxX = (int)bounds[1]; var minZ = (int)bounds[2]; var maxZ = (int)bounds[3];
                Expect(maxX - minX == 10 && maxZ - minZ == 5, "Whole one-metre floor tiles fit conservatively within 10.5 x 5 m.");
                Expect((bool)Call("IsGridCellInsideSelfRoomBuildArea", new Vector2Int(minX, minZ)) &&
                    !(bool)Call("IsGridCellInsideSelfRoomBuildArea", new Vector2Int(maxX, minZ)), "An eleventh tile cannot cross the measured length.");
                var room = (RoomSpecDefinition)Call("BuildRoomSpecFromGridLayout");
                Expect(room.hasPhysicalBuildArea && room.physicalBuildAreaSize == size &&
                    room.physicalBuildAreaOrigin == new Vector2(minX, minZ), "Exported room frame uses the same measured boundary as calibration.");
                Call("CreateSelfRoomBuildAreaBoundary", root.transform);
                var left = root.transform.Find("PhysicalBuildAreaLeft"); var right = root.transform.Find("PhysicalBuildAreaRight");
                var bottom = root.transform.Find("PhysicalBuildAreaBottom"); var top = root.transform.Find("PhysicalBuildAreaTop");
                Expect(Mathf.Abs(right.position.x - left.position.x - .32f - size.x) < .0001f &&
                    Mathf.Abs(top.position.z - bottom.position.z - .32f - size.y) < .0001f,
                    "Builder outline preserves the half-metre remainder instead of rounding the area down.");
                var profile = new SavedPhysicalRoom { roomSize = size, markerInset = 0,
                    anchorIds = new[] { Guid.NewGuid().ToString(), Guid.NewGuid().ToString(), Guid.NewGuid().ToString() } };
                Expect(profile.Matches(size, 0, out _), "A corner-marker profile supports zero inset.");
                Expect(!profile.Matches(new Vector2(12, 6), .5f, out _), "A profile from different dimensions cannot be reused.");
                Expect(!new FixedRoomCalibration().TryCalibrate(Vector3.zero, Vector3.right, Vector3.forward,
                    size, -.1f, .15f, out _), "Negative insets remain invalid.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void CheckFloors()
        {
            var floors = new List<Rect> { new(0, 0, 1, 1), new(1, 0, 1, 1) };
            Expect(FixedRoomCalibration.FloorCoversBody(floors, new(1, .5f), .3f), "Tile seams must not block entry.");
            Expect(!FixedRoomCalibration.FloorCoversBody(floors, new(.1f, .5f), .3f), "The whole body, not just its centre, must fit on the floor.");
            floors = new() { new(0, 0, 1, 3), new(1, 0, 2, 1), new(1, 2, 2, 1), new(2, 1, 1, 1) };
            Expect(!FixedRoomCalibration.FloorCoversBody(floors, new(1.5f, 1.5f), .3f), "An interior hole must not be mistaken for a room bounding box.");
            Expect(!FixedRoomCalibration.FloorCoversBody(floors, new(.85f, 1.5f), .3f), "A body overlapping a hole must fail even with its centre on a tile.");
            floors = new() { new(0, 0, .99f, 2), new(1.01f, 0, 1, 2) };
            Expect(!FixedRoomCalibration.FloorCoversBody(floors, new(1, 1), .3f), "Even a narrow uncovered gap must be detected.");
            Expect(!FixedRoomCalibration.FloorCoversBody(new List<Rect>(), Vector2.zero, .3f), "Missing floors block entry.");
        }

        private static void CheckController()
        {
            var root = new GameObject("Physical room checks") { hideFlags = HideFlags.HideAndDontSave };
            MemoryPalaceExperimentController controller = null;
            object Get(string name) => controller.GetType().GetField(name, Private).GetValue(controller);
            void Set(string name, object value) => controller.GetType().GetField(name, Private).SetValue(controller, value);
            object Call(string name, params object[] args) => controller.GetType().GetMethod(name, Private).Invoke(controller, args);
            GameObject Cube(string name, Vector3 position, Vector3 size, Transform parent)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); cube.name = name;
                cube.transform.SetParent(parent); cube.transform.position = position; cube.transform.localScale = size; return cube;
            }
            try
            {
                controller = root.AddComponent<MemoryPalaceExperimentController>();
                Set("condition", ExperimentCondition.SelfRoomSelfStory);
                Set("selfRoomPhysicalLengthMeters", 12f); Set("selfRoomPhysicalWidthMeters", 6f);
                Set("physicalMarkerInset", .5f); // Legacy configuration remains supported.
                Set("enableVrStudyMode", true);
                var movement = controller.GetType().GetField("vrStudyMovement", Private);
                movement.SetValue(controller, Enum.Parse(movement.FieldType, "PhysicalStanding"));
                Set("stage", ExperimentStage.Study); Set("studyAwaitingParticipantStart", true);
                var rig = new GameObject("Test rig").transform; rig.SetParent(root.transform);
                var camera = new GameObject("Test head", typeof(Camera)).GetComponent<Camera>(); camera.enabled = false;
                camera.transform.SetParent(rig); camera.transform.localPosition = new Vector3(4, 1.6f, 3);
                Set("runtimeCamera", camera); Set("vrRigRoot", rig);
                var room = new GameObject("Test room").transform; room.SetParent(root.transform); Set("roomRoot", room);
                var floor = Cube("floor", new Vector3(6, -.05f, 3), new Vector3(12, .1f, 6), room);
                var furniture = Cube("furniture", new Vector3(2, .5f, 2), Vector3.one, room);
                var wall = Cube("wall", new Vector3(7, 1, 3), new Vector3(.1f, 2, 6), room);
                var floorSet = (HashSet<Collider>)Get("physicalFloorColliders"); floorSet.Add(floor.GetComponent<Collider>());
                ((List<Rect>)Get("physicalFloors")).Add(new Rect(0, 0, 12, 6));
                Set("physicalGeometryReady", true); Set("physicalGeometryError", "");
                var calibration = new FixedRoomCalibration();
                calibration.TryCalibrate(new(.5f, 1.6f, .5f), new(11.5f, 1.6f, .5f), new(.5f, 1.6f, 5.5f), new(12, 6), .5f, .15f, out _);
                Set("physicalCalibration", calibration);
                Physics.SyncTransforms();
                bool Valid(Vector3 p) { object[] args = { p, p, null }; return (bool)Call("ValidatePhysicalStandingPosition", args); }
                Expect(Valid(new(4, 1.6f, 3)), "An arbitrary clear position must be valid without using the virtual door.");
                Expect(!Valid(new(2, 1.6f, 2)), "Furniture interior blocks START.");
                Expect(!Valid(new(7, 1.6f, 3)), "Wall interior blocks START.");
                Expect(!Valid(new(.2f, 1.6f, 3)), "Real classroom boundary blocks START.");
                ((List<Rect>)Get("physicalFloors")).Clear();
                ((List<Rect>)Get("physicalFloors")).Add(new Rect(0, 0, 3, 3));
                Expect(!Valid(new(4, 1.6f, 3)), "Missing room tiles block START even inside the physical classroom.");
                ((List<Rect>)Get("physicalFloors")).Add(new Rect(0, 0, 12, 6));
                furniture.GetComponent<Collider>().enabled = false;
                ((List<Bounds>)Get("physicalObstacleBounds")).Add(furniture.GetComponent<Renderer>().bounds);
                Expect(!Valid(new(2, 1.6f, 2)), "Furniture with missing physics remains excluded by its render bounds.");
                bool CurrentValid(Vector3 p) { object[] args = { p, p, null }; return (bool)Call("ValidatePhysicalCurrentPosition", args); }
                Expect(!CurrentValid(new(2, 1.6f, 2)) && !CurrentValid(new(7, 1.6f, 3)),
                    "Initial Ghost entry still rejects furniture and walls.");
                Set("studyAwaitingParticipantStart", false);
                var runningRigPosition = rig.position; var runningRigRotation = rig.rotation;
                foreach (var runningStage in new[] { ExperimentStage.Study, ExperimentStage.Recall })
                {
                    Set("stage", runningStage); Set("physicalRoomSessionActive", true);
                    Expect(CurrentValid(new(2, 1.6f, 2)) && CurrentValid(new(7, 1.6f, 3)),
                        "Started learning and recall allow virtual furniture/walls without a Ghost transition.");
                    Expect(!CurrentValid(new(.2f, 1.6f, 3)), "The physical-area margin still applies after START.");
                    ((List<Rect>)Get("physicalFloors")).Clear();
                    Expect(CurrentValid(new(4, 1.6f, 3)), "Missing virtual floor does not interrupt an active session within the real area.");
                    ((List<Rect>)Get("physicalFloors")).Add(new Rect(0, 0, 12, 6));
                }
                Expect(rig.position == runningRigPosition && rig.rotation == runningRigRotation && !(bool)Get("physicalLearningSuspended"),
                    "Virtual overlaps neither offset the rig nor suspend the active session.");
                Set("physicalLearningSuspended", true);
                Expect(!CurrentValid(new(2, 1.6f, 2)) && CurrentValid(new(4, 1.6f, 3)),
                    "Explicit recovery still requires a clear standing position.");
                Set("physicalLearningSuspended", false); Set("physicalRoomSessionActive", false);
                Set("stage", ExperimentStage.Study); Set("studyAwaitingParticipantStart", true);
                var before = rig.position; var yaw = rig.rotation;
                Call("ApplyVrPhysicalWalkingGain", new Vector3(20, 1.6f, 20), Quaternion.Euler(0, 90, 0));
                Call("SetRuntimeCameraPose", new Vector3(100, 2, 100), Quaternion.Euler(0, 180, 0));
                Call("MaintainVrStudyEyeHeight", new Vector3(4, 5, 3), UnityEngine.XR.TrackingOriginModeFlags.Floor, Time.unscaledTime);
                Expect(rig.position == before && rig.rotation == yaw, "Collision clamps, camera placement and eye-height correction cannot move a calibrated physical rig.");
                var physicalOrigin = new Vector3(-6, .03f, -3);
                var rawOffset = new Vector3(7, 0, -8);
                var rawRotation = Quaternion.Euler(0, 37, 0);
                Vector3 Raw(Vector3 p) => rawOffset + rawRotation * p;
                calibration.TryCalibrate(Raw(new(.5f, 1.6f, .5f)), Raw(new(11.5f, 1.6f, .5f)),
                    Raw(new(.5f, 1.6f, 5.5f)), new(12, 6), .5f, .15f, out _);
                Set("physicalVirtualOrigin", physicalOrigin);
                camera.transform.localPosition = Raw(new(4, 1.6f, 3));
                Call("ApplyPhysicalRoomMapping");
                Expect(Vector3.Distance(camera.transform.position, physicalOrigin + new Vector3(4, 1.6f, 3)) < .0001f,
                    "Applying calibration maps an arbitrary real head position to its actual room coordinate.");
                var mappedRig = rig.position;
                camera.transform.localPosition = Raw(new(5, 1.6f, 3));
                Expect(Vector3.Distance(camera.transform.position, physicalOrigin + new Vector3(5, 1.6f, 3)) < .0001f && rig.position == mappedRig,
                    "Real movement follows the fixed frame without moving the rig.");
                Expect((bool)Call("PhysicalMappingIntact"), "An applied rigid frame must validate.");
                rig.position += Vector3.down * .10144f;
                Expect(!(bool)Call("PhysicalMappingIntact"), "SDK origin-height drift reproduces the calibration integrity failure.");
                Call("MaintainPhysicalRoomFloorHeight");
                Expect((bool)Call("PhysicalMappingIntact") && Vector3.Distance(rig.position, mappedRig) < .0001f,
                    "Only origin Y drift is restored to the calibrated floor.");
                var crouched = camera.transform.localPosition - Vector3.up * .4f;
                camera.transform.localPosition = crouched;
                Call("MaintainVrStudyEyeHeight", crouched, UnityEngine.XR.TrackingOriginModeFlags.Floor, Time.unscaledTime);
                Expect(camera.transform.localPosition == crouched && Vector3.Distance(rig.position, mappedRig) < .0001f,
                    "Holding the floor does not cancel native crouching or change local head tracking.");
                camera.transform.localPosition += Vector3.up * .4f;
                rig.position += Vector3.right;
                var displaced = rig.position;
                Call("MaintainPhysicalRoomFloorHeight");
                Expect(rig.position == displaced, "Height maintenance cannot compensate a changed horizontal frame.");
                Expect(!(bool)Call("PhysicalMappingIntact"), "An unsolicited rig offset invalidates the frame.");
                rig.position = mappedRig; rig.rotation = Quaternion.Euler(0, 45, 0) * rig.rotation;
                var turned = rig.rotation;
                Call("MaintainPhysicalRoomFloorHeight");
                Expect(rig.rotation == turned && !(bool)Call("PhysicalMappingIntact"),
                    "Existing artificial turns still invalidate calibration; height maintenance does not undo them.");
                Set("physicalRoomSessionActive", true); Set("stage", ExperimentStage.Recall);
                var recallPosition = rig.position; var recallRotation = rig.rotation;
                Call("SetRuntimeCameraPose", Vector3.one * 100, Quaternion.Euler(0, 180, 0));
                Call("UpdateVrViewHeightOffset"); Call("HandleVrLocomotion");
                Expect(rig.position == recallPosition && rig.rotation == recallRotation,
                    "The immediate VR test also preserves the physical frame and ignores joystick/height offsets.");
                Call("InvalidatePhysicalCalibration", "synthetic post-test reference loss");
                Expect((bool)Get("physicalLearningSuspended"), "Origin loss in the VR post-test also requires explicit recovery.");
                Set("stage", ExperimentStage.Study); Set("physicalLearningSuspended", false); Set("physicalPauseStartedAt", -1f);
                calibration.TryCalibrate(new(.5f, 1.6f, .5f), new(11.5f, 1.6f, .5f), new(.5f, 1.6f, 5.5f), new(12, 6), .5f, .15f, out _);
                Set("physicalVirtualOrigin", Vector3.zero); rig.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                camera.transform.localPosition = new Vector3(4, 1.6f, 3);
                Call("BeginLearningAfterParticipantReady");
                Expect((bool)Get("studyAwaitingParticipantStart"), "Direct Start cannot bypass missing headset tracking, even with valid calibration.");
                Call("BeginSnapshotTest", true);
                Expect((ExperimentStage)Get("stage") == ExperimentStage.Study, "Direct post-test entry cannot bypass the physical entry gate.");
                Call("SetPhysicalGhost", true);
                Expect(furniture.GetComponent<Renderer>().forceRenderingOff && floor.GetComponent<Collider>().enabled,
                    "Ghost hides opaque meshes but retains floor and obstacle detection.");
                Call("SetPhysicalGhost", false);
                Expect(!furniture.GetComponent<Renderer>().forceRenderingOff, "Leaving ghost restores renderer visibility.");
                Set("studyAwaitingParticipantStart", false); Set("voiceRouteInitialPassCompleted", true);
                Set("voiceRouteSpanishPassCompleted", true); Set("studyStartTime", 1f);
                Call("InvalidatePhysicalCalibration", "synthetic origin change");
                Expect(!calibration.valid && (bool)Get("physicalLearningSuspended"), "A changed origin invalidates calibration and suspends learning.");
                Expect((bool)Get("voiceRouteInitialPassCompleted") && (bool)Get("voiceRouteSpanishPassCompleted"), "Recovery does not erase either completed round.");
                Set("physicalPauseStartedAt", 11f);
                Expect(Mathf.Abs((float)Call("GetStudyElapsedSeconds") - 10) < .05f, "Learning clock freezes at the start of a physical interruption.");
                // Session-long calibration: losing headset tracking pauses learning but keeps the calibration.
                calibration.TryCalibrate(new(.5f, 0, .5f), new(11.5f, 0, .5f), new(12, 6), .5f, .15f, out _);
                Set("physicalLearningSuspended", false); Set("physicalPauseStartedAt", -1f);
                Call("UpdatePhysicalRoomState");
                Expect(calibration.valid && (bool)Get("physicalLearningSuspended"),
                    "Lost headset tracking pauses learning without discarding the calibration.");
                Call("PreparePhysicalRoomEntry");
                Expect(calibration.valid && (bool)Get("physicalMappingReapplyPending") && !(bool)Get("physicalLearningSuspended"),
                    "A new study in the same session keeps the calibration and re-maps the new room.");
                Call("OnPhysicalRecentered");
                Expect(!calibration.valid && !(bool)Get("physicalMappingReapplyPending"), "A headset recenter discards the kept calibration.");
                Call("PreparePhysicalRoomEntry");
                Expect(!calibration.valid && ((List<Vector3>)Get("physicalCalibrationSamples")).Count == 0,
                    "Without a valid calibration, a new study starts a fresh A/B calibration.");
                var prefab = Resources.Load<VrStudyStartGateView>("UI/VrStudyStartGate");
                var gate = UnityEngine.Object.Instantiate(prefab, root.transform);
                gate.Initialize(camera, "test", "test", _ => { });
                gate.SetPhysicalEntry("Ghost test", false, false, true, "Record A", false);
                Expect(!gate.StartButton.Enabled && !gate.StartButton.GetComponent<Button>().interactable, "Disabled entry applies to both pointer and native UI buttons.");
                gate.SetPhysicalEntry("Ready", true, true, false, "Record C", true);
                Expect(gate.StartButton.Enabled && gate.StartButton.Label.text.Contains("RESUME"), "Recovery requires an explicit resume button.");
                Call("ClearPhysicalGhost");
                Set("stage", ExperimentStage.Setup); Set("vrRigRoot", null); Set("runtimeCamera", null);
            }
            finally { if (controller != null) controller.GetType().GetMethod("ClearPhysicalGhost", Private).Invoke(controller, null); UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void CheckBuiltRoom()
        {
            var previous = RoomSpecCatalog.CurrentRoom;
            var root = new GameObject("Built physical room checks") { hideFlags = HideFlags.HideAndDontSave };
            var controller = root.AddComponent<MemoryPalaceExperimentController>();
            object Get(string name) => controller.GetType().GetField(name, Private).GetValue(controller);
            void Set(string name, object value) => controller.GetType().GetField(name, Private).SetValue(controller, value);
            object Call(string name, params object[] args) => controller.GetType().GetMethod(name, Private).Invoke(controller, args);
            try
            {
                Set("selfRoomPhysicalLengthMeters", 12f); Set("selfRoomPhysicalWidthMeters", 6f);
                RoomSpecCatalog.ReloadResourceRoom();
                Set("currentItems", new List<MnemonicItemData>());
                Call("BuildStudyRoom");
                var room = (Transform)Get("roomRoot"); room.SetParent(root.transform);
                Physics.SyncTransforms();
                Call("EnsurePhysicalRoomGeometry");
                var origin = (Vector3)Get("physicalVirtualOrigin");
                Expect(string.IsNullOrEmpty((string)Get("physicalGeometryError")), "The shipped room must fit the physical classroom.");
                Expect(origin.y >= 0 && origin.y < .1f, "Ceiling and border geometry cannot become the calibrated ground.");
                var floors = (HashSet<Collider>)Get("physicalFloorColliders");
                Expect(floors.Count > 0 && !System.Linq.Enumerable.Any(floors, c => c.name.Contains("ceiling") || c.name.Contains("border")),
                    "Only authored walkable floor surfaces contribute floor coverage.");
                Set("physicalCalibration", new FixedRoomCalibration { valid = true, size = new Vector2(12, 6) });
                var clear = 0; var blocked = 0;
                for (float x = .75f; x < 11.5f; x += .5f)
                    for (float z = .75f; z < 5.5f; z += .5f)
                    {
                        var raw = new Vector3(x, 1.6f, z);
                        object[] args = { origin + raw, raw, null };
                        if ((bool)Call("ValidatePhysicalStandingPosition", args)) clear++; else blocked++;
                    }
                Expect(clear > 0 && blocked > 0, "The actual room must expose both clear entry positions and blocked walls/furniture/missing floor.");
                Set("selfRoomPhysicalLengthMeters", 10.5f); Set("selfRoomPhysicalWidthMeters", 5f);
                Set("physicalGeometryReady", false); Call("EnsurePhysicalRoomGeometry");
                Expect(!string.IsNullOrEmpty((string)Get("physicalGeometryError")),
                    "The existing prepared room exceeds the new five-metre width and is blocked without rescaling.");
            }
            finally
            {
                Set("roomRoot", null);
                UnityEngine.Object.DestroyImmediate(root);
                RoomSpecCatalog.SetCurrentRoom(previous);
            }
        }
    }
}
