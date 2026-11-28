using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace MemPalaceLLM
{
    public sealed partial class MemoryPalaceExperimentController
    {
        [Header("Fixed Room Calibration / Ghost Entry")]
        [Tooltip("Inset of A/B/C from the usable walking-area boundary, not the real walls. Zero puts the markers at three corners.")]
        [SerializeField, Min(0f)] private float physicalMarkerInset = 0f;
        [Tooltip("Maximum A-B length and independent C verification error. No scale correction is used.")]
        [SerializeField, Range(0.03f, 0.3f)] private float physicalCalibrationTolerance = 0.15f;
        [Tooltip("Additional head/body-centre clearance inside the usable walking area during learning. Does not change A/B/C distances.")]
        [SerializeField, Min(0.3f)] private float physicalBoundaryMargin = 0.5f;
        [SerializeField, Range(0.2f, 0.5f)] private float physicalBodyRadius = 0.3f;
        private FixedRoomCalibration physicalCalibration = new();
        private readonly List<Vector3> physicalCalibrationSamples = new();
        private readonly List<Rect> physicalFloors = new();
        private readonly HashSet<Collider> physicalFloorColliders = new();
        private readonly List<Bounds> physicalObstacleBounds = new();
        private readonly Dictionary<Renderer, bool> physicalHiddenRenderers = new();
        private Transform physicalGhostRoot;
        private LineRenderer physicalBodyRing;
        private Material physicalGhostMaterial;
        private Vector3 physicalVirtualOrigin;
        private string physicalEntryStatus = "Researcher: calibrate the room before entry.";
        private string physicalGeometryError;
        private bool physicalGeometryReady;
        private bool physicalGhostVisible;
        private bool physicalLearningSuspended;
        private bool physicalFloorRequested;
        private bool physicalRawPoseSeen;
        private Vector3 physicalPreviousRawPosition;
        private Quaternion physicalPreviousRawRotation;
        private float physicalPreviousSampleAt;
        private float physicalPoseStableSince = -1;
        private Vector3 physicalStablePosition;
        private float physicalEntryValidSince = -1;
        private Vector3 physicalEntryStablePosition;
        private float physicalPauseStartedAt = -1;
        private bool physicalTrackingReady;
        private bool physicalRoomSessionActive;
        private bool physicalPreserveTrackingReference;
        private bool physicalMappingReapplyPending;
        private bool physicalRecenterHooked;

        // A calibration marker is recorded with the right controller resting on the floor. The height
        // limit keeps an ordinary trigger pull (Next, or a participant's hand) from recording a point.
        private const float PhysicalControllerFloorMaxHeight = 0.8f;

        [Serializable]
        private sealed class PhysicalRoomCalibrationAudit
        {
            public FixedRoomCalibration calibration;
            public Vector3 virtualFloorOrigin;
            public float markerInsetMeters, bodyRadiusMeters, boundaryMarginMeters;
        }

        private bool UsesFixedPhysicalRoom => enableVrStudyMode && UsesStandingVrStudy && !vignetteTestActive;
        private bool UsesFixedPhysicalFrame => UsesFixedPhysicalRoom && (stage == ExperimentStage.Study ||
            physicalRoomSessionActive && (stage == ExperimentStage.Recall || stage == ExperimentStage.Result));
        private bool PhysicalRoomHolding => UsesFixedPhysicalFrame && !FormalStudyEndPending &&
            (stage == ExperimentStage.Study && studyAwaitingParticipantStart || physicalLearningSuspended || !physicalCalibration.valid);

        private void ResetVrUiForPhysicalTransition()
        {
            physicalPreserveTrackingReference = UsesFixedPhysicalFrame && physicalCalibration.valid;
            try { ClearVrStudyRuntime(); }
            finally { physicalPreserveTrackingReference = false; }
        }

        private void PreparePhysicalRoomEntry()
        {
            if (!UsesFixedPhysicalRoom) return;
            ClearPhysicalGhost();
            physicalRoomSessionActive = true;
            HookPhysicalRecenterEvent();
            physicalRawPoseSeen = false;
            physicalPoseStableSince = physicalEntryValidSince = -1;
            physicalLearningSuspended = false;
            physicalPauseStartedAt = -1;
            physicalGeometryReady = false;
            if (physicalCalibration.valid)
            {
                // The room-to-tracking calibration does not depend on which virtual room is loaded.
                // Keep it for the whole app session; only a tracking-origin change or a researcher
                // "Recalibrate room" discards it. Re-map the newly built room once the rig exists.
                physicalMappingReapplyPending = true;
                physicalEntryStatus = "Room calibration kept from earlier in this session. Walk to a clear outlined floor area.";
                LogInteraction("fixed_room_calibration_reused", "", "", JsonUtility.ToJson(physicalCalibration));
                return;
            }
            physicalCalibration = new FixedRoomCalibration();
            physicalCalibrationSamples.Clear();
            physicalFloorRequested = false;
            physicalEntryStatus = "Researcher: put the right controller on floor markers A and B. No passthrough: use a cleared room and a spotter.";
            PreparePhysicalAnchorSession();
        }

        private void HookPhysicalRecenterEvent()
        {
            if (physicalRecenterHooked || OVRManager.display == null) return;
            OVRManager.display.RecenteredPose += OnPhysicalRecentered;
            physicalRecenterHooked = true;
        }

        private void UnhookPhysicalRecenterEvent()
        {
            if (!physicalRecenterHooked) return;
            if (OVRManager.display != null) OVRManager.display.RecenteredPose -= OnPhysicalRecentered;
            physicalRecenterHooked = false;
        }

        private void OnPhysicalRecentered()
        {
            if (physicalCalibration.valid || physicalCalibrationSamples.Count > 0)
                InvalidatePhysicalCalibration("Headset was recentered. Stop walking and recalibrate the room.");
        }

        // Right-controller position in the same tracking space as the head pose (Meta rig first,
        // then the Input System pointer action, then the XR node).
        private bool TryGetRightControllerTrackingPosition(out Vector3 position)
        {
            position = default;
            if (metaCameraRig != null && OVRPlugin.initialized)
            {
                if (!OVRInput.GetControllerPositionTracked(OVRInput.Controller.RTouch)) return false;
                position = OVRInput.GetLocalControllerPosition(OVRInput.Controller.RTouch);
                return FixedRoomCalibration.Finite(position);
            }
            if (vrRightPointerPositionAction != null && vrRightPointerPositionAction.activeControl != null)
            {
                position = vrRightPointerPositionAction.ReadValue<Vector3>();
                return FixedRoomCalibration.Finite(position);
            }
            return TryGetXrNodePose(XRNode.RightHand, out position, out _, requireFullTracking: true) &&
                   FixedRoomCalibration.Finite(position);
        }

        // A/B (and the optional C check) are recorded while the room is held for calibration or Ghost entry.
        private bool PhysicalCalibrationAcceptsPoint => PhysicalRoomHolding && physicalAnchorManual && !physicalAnchorBusy &&
            (!physicalCalibration.valid ? physicalCalibrationSamples.Count < 2 : physicalCalibrationSamples.Count == 2);

        private void RequestPhysicalFloorOrigin()
        {
            if (!UsesFixedPhysicalFrame || physicalFloorRequested) return;
            var requested = false;
            if (metaCameraRig != null && OVRManager.instance != null)
            {
                OVRManager.instance.trackingOriginType = OVRManager.TrackingOrigin.FloorLevel;
                requested = true;
            }
            var systems = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(systems);
            foreach (var system in systems)
                if (system.running && (system.GetSupportedTrackingOriginModes() & TrackingOriginModeFlags.Floor) != 0)
                    requested |= system.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
            physicalFloorRequested = requested;
        }

        private bool PhysicalPoseAvailable(out Vector3 raw, out Quaternion rotation)
        {
            raw = default; rotation = Quaternion.identity;
            if (runtimeCamera == null || !IsXrDisplayRunning() || researchApplicationPaused || !researchApplicationFocused) return false;
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.userPresence, out var present) && !present) return false;
            if (head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out var tracked) && !tracked) return false;
            if (head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.trackingState, out var state) &&
                (state & (InputTrackingState.Position | InputTrackingState.Rotation)) !=
                (InputTrackingState.Position | InputTrackingState.Rotation)) return false;
            if (metaCameraRig != null && OVRPlugin.initialized)
            {
                // Meta can provide native head poses while the legacy InputDevices handle is empty.
                raw = runtimeCamera.transform.localPosition;
                rotation = runtimeCamera.transform.localRotation;
                if (!OVRPlugin.userPresent || !OVRPlugin.hasVrFocus || !OVRPlugin.hasInputFocus ||
                    !OVRPlugin.GetNodePositionTracked(OVRPlugin.Node.EyeCenter) ||
                    !OVRPlugin.GetNodeOrientationTracked(OVRPlugin.Node.EyeCenter)) return false;
            }
            else if (!TryGetXrNodePose(XRNode.Head, out raw, out rotation, requireFullTracking: true)) return false;
            return FixedRoomCalibration.Finite(raw) && raw.y >= 0.35f &&
                (ReadVrStudyTrackingOrigin() & TrackingOriginModeFlags.Floor) != 0;
        }

        private void UpdatePhysicalRoomState()
        {
            if (!UsesFixedPhysicalFrame) return;
            RequestPhysicalFloorOrigin();
            physicalTrackingReady = PhysicalPoseAvailable(out var raw, out var rotation);
            var now = Time.unscaledTime;
            if (!physicalTrackingReady)
            {
                // Headset removed, sleeping or briefly untracked: pause, but keep the calibration. The Quest
                // relocalizes to the same Floor origin; real origin changes arrive as recenter/origin events.
                physicalPoseStableSince = physicalEntryValidSince = -1;
                if (physicalCalibration.valid && (stage != ExperimentStage.Study || !studyAwaitingParticipantStart))
                    SuspendPhysicalLearning("Headset tracking unavailable. Learning paused; calibration kept.");
                physicalRawPoseSeen = false;
                physicalEntryStatus = "STOP. Waiting for tracked headset presence and Floor origin. Ask the researcher for help.";
            }
            else
            {
                // Compare only consecutive samples. A long frame (asset or speech loading) restarts the
                // comparison instead of discarding the calibration; a sudden jump between consecutive
                // frames still means the tracking origin moved.
                if (physicalRawPoseSeen && now - physicalPreviousSampleAt <= 0.5f &&
                    (Vector3.Distance(raw, physicalPreviousRawPosition) > VrTrackingOriginJumpDistance ||
                     Quaternion.Angle(rotation, physicalPreviousRawRotation) > 60f))
                    InvalidatePhysicalCalibration("Tracking discontinuity. Stop and recalibrate; the app will not compensate by moving the rig.");
                physicalRawPoseSeen = true;
                physicalPreviousRawPosition = raw;
                physicalPreviousRawRotation = rotation;
                physicalPreviousSampleAt = now;
                if (physicalPoseStableSince < 0 || Vector3.Distance(raw, physicalStablePosition) > 0.04f)
                { physicalStablePosition = raw; physicalPoseStableSince = now; }

                TickPhysicalRoomAnchors(now);

                if (physicalCalibration.valid && physicalMappingReapplyPending && vrRigRoot != null && VrTrackingSpace != null)
                {
                    EnsurePhysicalRoomGeometry();
                    if (string.IsNullOrEmpty(physicalGeometryError) && UnitTrackingScale())
                    {
                        ApplyPhysicalRoomMapping();
                        physicalMappingReapplyPending = false;
                    }
                    else physicalEntryStatus = string.IsNullOrEmpty(physicalGeometryError) ? "Rig scale must be exactly 1:1." : physicalGeometryError;
                }

                if (physicalCalibration.valid && !physicalMappingReapplyPending)
                {
                    MaintainPhysicalRoomFloorHeight();
                    if (!PhysicalMappingIntact())
                        InvalidatePhysicalCalibration("Room size or tracking frame changed. Recalibrate with 1:1 tracking.");
                    else if (!ValidatePhysicalCurrentPosition(runtimeCamera.transform.position, raw, out physicalEntryStatus))
                    {
                        physicalEntryValidSince = -1;
                        if (stage != ExperimentStage.Study || !studyAwaitingParticipantStart) SuspendPhysicalLearning(physicalEntryStatus);
                    }
                    else
                    {
                        if (physicalEntryValidSince < 0 ||
                            Vector3.Distance(raw, physicalEntryStablePosition) > 0.05f)
                        { physicalEntryStablePosition = raw; physicalEntryValidSince = now; }
                        physicalEntryStatus = PhysicalEntryStable ? "Clear standing space. Press START to learn here."
                            : "Clear space. Stand still briefly to enable START.";
                    }
                }
            }
            if (vrRigRoot != null)
            {
                EnsurePhysicalRoomGeometry();
                SetPhysicalGhost(PhysicalRoomHolding);
                UpdatePhysicalEntryUi();
            }
        }

        private Vector2 PhysicalRoomSize => new(selfRoomPhysicalLengthMeters, selfRoomPhysicalWidthMeters);
        private bool PhysicalEntryStable => physicalEntryValidSince >= 0 &&
            Time.unscaledTime - physicalEntryValidSince >= 0.6f;
        private bool UnitTrackingScale() => VrTrackingSpace != null &&
            (VrTrackingSpace.lossyScale - Vector3.one).sqrMagnitude < 0.00001f;

        private void MaintainPhysicalRoomFloorHeight()
        {
            if (!UsesFixedPhysicalFrame || !physicalCalibration.valid || physicalMappingReapplyPending ||
                vrRigRoot == null || !UnitTrackingScale()) return;
            var space = VrTrackingSpace;
            var expected = physicalVirtualOrigin - physicalCalibration.trackingToRoom * physicalCalibration.trackingOrigin;
            // Meta's FirstPersonLocomotor also writes the origin height when there is no stick input.
            // Keep the calibrated floor; leave native eye height, horizontal movement and turns alone.
            // A changed yaw/XZ frame must still fail the normal calibration integrity check.
            if (Quaternion.Angle(space.rotation, physicalCalibration.trackingToRoom) > 0.1f ||
                Vector2.Distance(new Vector2(space.position.x, space.position.z), new Vector2(expected.x, expected.z)) > 0.01f)
                return;
            vrRigRoot.position += Vector3.up * (expected.y - space.position.y);
        }

        private bool PhysicalMappingIntact() => physicalCalibration.valid && physicalCalibration.size == PhysicalRoomSize &&
            UnitTrackingScale() && Vector3.Distance(VrTrackingSpace.position, physicalVirtualOrigin -
                physicalCalibration.trackingToRoom * physicalCalibration.trackingOrigin) <= 0.01f &&
            Quaternion.Angle(VrTrackingSpace.rotation, physicalCalibration.trackingToRoom) <= 0.1f;

        private async void CapturePhysicalCalibrationPoint()
        {
            if (!physicalAnchorManual) { HandleSavedPhysicalRoomButton(); return; }
            if (!PhysicalCalibrationAcceptsPoint) return;
            if (!PhysicalPoseAvailable(out _, out _))
            { physicalEntryStatus = "Wait until the headset is tracked, then try again."; return; }
            if (!TryGetRightControllerTrackingPosition(out var point))
            { physicalEntryStatus = "Right controller is not tracked. Keep it in view of the headset and try again."; return; }
            if (point.y > PhysicalControllerFloorMaxHeight)
            {
                physicalEntryStatus = $"Put the right controller down on the floor marker first (it is {point.y:F2} m above the floor).";
                return;
            }

            var epoch = physicalAnchorEpoch;
            var checkingC = physicalCalibration.valid;
            physicalCalibrationSamples.Add(point);
            await CapturePhysicalFloorAnchor(physicalCalibrationSamples.Count - 1, point, epoch);
            if (!PhysicalAnchorWorkCurrent(epoch)) return;

            if (checkingC)
            {
                if (!physicalCalibration.TryVerifyMarkerC(point, PhysicalRoomSize, physicalMarkerInset,
                    physicalCalibrationTolerance, out var cError))
                {
                    InvalidatePhysicalCalibration(cError);
                    BeginManualPhysicalCalibration();
                    physicalEntryStatus = cError;
                    return;
                }
                LogInteraction("fixed_room_c_verified", "", "", $"{physicalCalibration.verificationError:F3}");
                physicalEntryStatus = $"Marker C matches (off by {physicalCalibration.verificationError:F2} m). Room calibrated.";
                await SavePhysicalAnchorProfile(epoch);
                return;
            }

            if (physicalCalibrationSamples.Count < 2)
            { physicalEntryStatus = "A recorded. Put the right controller on marker B and pull the trigger."; return; }
            if (!physicalCalibration.TryCalibrate(physicalCalibrationSamples[0], physicalCalibrationSamples[1],
                PhysicalRoomSize, physicalMarkerInset, physicalCalibrationTolerance, out var error))
            { physicalCalibrationSamples.Clear(); BeginManualPhysicalCalibration(); physicalEntryStatus = error; return; }
            physicalEntryValidSince = -1;
            SuspendVrStudyRecording("fixed_room_calibrated");
            EnsurePhysicalRoomGeometry();
            LogInteraction("fixed_room_calibrated", "", "", JsonUtility.ToJson(new PhysicalRoomCalibrationAudit
            {
                calibration = physicalCalibration, virtualFloorOrigin = physicalVirtualOrigin,
                markerInsetMeters = physicalMarkerInset, bodyRadiusMeters = physicalBodyRadius,
                boundaryMarginMeters = physicalBoundaryMargin
            }));
            // The calibration describes the real room and survives a bad virtual layout; START stays
            // blocked (mapping pending) until the loaded room fits.
            if (!string.IsNullOrEmpty(physicalGeometryError) || !UnitTrackingScale())
            {
                physicalMappingReapplyPending = true;
                physicalEntryStatus = string.IsNullOrEmpty(physicalGeometryError) ? "Rig scale must be exactly 1:1." : physicalGeometryError;
                return;
            }
            ApplyPhysicalRoomMapping();
            physicalMappingReapplyPending = false;
            physicalEntryStatus = "Room calibrated. Optional: put the controller on marker C and pull the trigger to double-check.";
        }

        private void ResetPhysicalCalibration()
        {
            if (!UsesFixedPhysicalFrame) return;
            physicalFloorRequested = false;
            InvalidatePhysicalCalibration("Researcher: record A and B again with the right controller.");
            BeginManualPhysicalCalibration();
        }

        private void InvalidatePhysicalCalibration(string reason)
        {
            var hadReference = physicalCalibration.valid || physicalCalibrationSamples.Count > 0;
            var partialManual = physicalAnchorManual && !physicalCalibration.valid && physicalCalibrationSamples.Count > 0;
            physicalCalibration.valid = false;
            physicalMappingReapplyPending = false;
            physicalCalibrationSamples.Clear();
            physicalPoseStableSince = physicalEntryValidSince = -1;
            physicalEntryStatus = reason;
            if (hadReference || physicalAnchorBusy || physicalAnchorCandidate != null || physicalAnchorStableSince >= 0)
                PreparePhysicalAnchorRecovery(partialManual);
            if (hadReference)
            {
                SuspendVrStudyRecording(reason);
                LogInteraction("fixed_room_calibration_invalid", "", "", reason);
            }
            if (UsesFixedPhysicalFrame && (stage != ExperimentStage.Study || !studyAwaitingParticipantStart)) SuspendPhysicalLearning(reason);
        }

        private void ApplyPhysicalRoomMapping()
        {
            // Called only after explicit calibration (or rig reconstruction with a valid reference).
            var space = VrTrackingSpace;
            var rotation = physicalCalibration.trackingToRoom;
            vrRigRoot.rotation = rotation * Quaternion.Inverse(space.rotation) * vrRigRoot.rotation;
            var desiredZero = physicalVirtualOrigin - rotation * physicalCalibration.trackingOrigin;
            vrRigRoot.position += desiredZero - space.position;
        }

        private bool CanStartPhysicalLearning(out string reason)
        {
            reason = "Room calibration and a clear standing position are required.";
            if (!UsesFixedPhysicalFrame) return true;
            if (physicalAnchorBusy) { reason = "Wait for the classroom reference operation to finish."; return false; }
            if (!PhysicalMappingIntact() || !PhysicalPoseAvailable(out var raw, out _)) return false;
            if (!ValidatePhysicalStandingPosition(runtimeCamera.transform.position, raw, out reason)) return false;
            if (!PhysicalEntryStable) { reason = "Stand still briefly in clear space before starting."; return false; }
            return true;
        }

        private void SuspendPhysicalLearning(string reason)
        {
            if (physicalLearningSuspended || FormalStudyEndPending) return;
            physicalLearningSuspended = true;
            physicalPauseStartedAt = Time.unscaledTime;
            PauseVoiceRoute(reason);
            SuspendVrStudyRecording(reason);
            LogInteraction("physical_room_pause", "", "", reason);
        }

        private bool ResumePhysicalLearning()
        {
            if (!physicalLearningSuspended) return false;
            if (!CanStartPhysicalLearning(out var reason)) { physicalEntryStatus = reason; return true; }
            var pause = Mathf.Max(0, Time.unscaledTime - physicalPauseStartedAt);
            if (stage == ExperimentStage.Study && !InFormalStudy) studyStartTime += pause;
            else if (stage == ExperimentStage.Recall)
            {
                postTestStartTime += pause;
                if (recognitionFeedbackAdvanceAt > 0) recognitionFeedbackAdvanceAt += pause;
            }
            physicalPauseStartedAt = -1;
            physicalLearningSuspended = false;
            SetPhysicalGhost(false);
            if (vrStudyStartPanelRoot != null) vrStudyStartPanelRoot.gameObject.SetActive(false);
            if (stage != ExperimentStage.Study && vrStudyPanelRoot != null) vrStudyPanelRoot.gameObject.SetActive(true);
            LogInteraction("physical_room_resumed", "", "", $"Paused {pause:F3}s; original learning round preserved.");
            if (stage == ExperimentStage.Study && !ShowingInitialStudyPanel && !InitialStudyTransitionPending &&
                enableVoiceGuidance && !HasCompletedRequiredVoicePasses() && GetCurrentVoiceRouteItem() != null)
                SpeakCurrentVoiceGuide();
            return true;
        }

        private bool ValidatePhysicalStandingPosition(Vector3 eye, Vector3 raw, out string reason)
            => ValidatePhysicalRoomPosition(eye, raw, true, out reason);

        // Virtual obstacles/floor coverage gate entry and explicit recovery only. Once running,
        // tracked movement can pass through virtual geometry without interrupting learning or recall.
        private bool ValidatePhysicalCurrentPosition(Vector3 eye, Vector3 raw, out string reason)
            => ValidatePhysicalRoomPosition(eye, raw, PhysicalRoomHolding, out reason);

        private bool ValidatePhysicalRoomPosition(Vector3 eye, Vector3 raw, bool requireClearVirtualPosition, out string reason)
        {
            EnsurePhysicalRoomGeometry();
            reason = physicalGeometryError;
            if (!string.IsNullOrEmpty(reason)) return false;
            var radius = Mathf.Max(0.2f, physicalBodyRadius);
            var position = physicalCalibration.ToRoom(raw);
            if (!FixedRoomCalibration.InsideSafeRoom(new Vector2(position.x, position.z), PhysicalRoomSize,
                Mathf.Max(radius, physicalBoundaryMargin)))
            { reason = "Near/outside the measured classroom boundary. STOP and move inward with assistance."; return false; }
            if (!requireClearVirtualPosition) { reason = "Clear"; return true; }
            if (!FixedRoomCalibration.FloorCoversBody(physicalFloors, new Vector2(eye.x, eye.z), radius))
            { reason = "Outside usable virtual floor. Move physically into a cyan floor outline."; return false; }
            var lower = new Vector3(eye.x, physicalVirtualOrigin.y + radius + 0.03f, eye.z);
            var upper = new Vector3(eye.x, Mathf.Max(lower.y, eye.y + 0.1f - radius), eye.z);
            foreach (var collider in Physics.OverlapCapsule(lower, upper, radius,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                if (collider == null || physicalFloorColliders.Contains(collider) ||
                    !collider.transform.IsChildOf(roomRoot)) continue;
                reason = "Standing space overlaps furniture or a wall. Move to a clear floor area.";
                return false;
            }
            // Also cover furniture with missing or deliberately disabled physics colliders.
            foreach (var bounds in physicalObstacleBounds)
            {
                if (bounds.max.y <= physicalVirtualOrigin.y + 0.03f || bounds.min.y >= eye.y + 0.2f) continue;
                var dx = Mathf.Max(bounds.min.x - eye.x, 0, eye.x - bounds.max.x);
                var dz = Mathf.Max(bounds.min.z - eye.z, 0, eye.z - bounds.max.z);
                if (dx * dx + dz * dz < radius * radius)
                { reason = "Too close to furniture. Find space around the full body ring."; return false; }
            }
            reason = "Clear";
            return true;
        }

        private void EnsurePhysicalRoomGeometry()
        {
            if (physicalGeometryReady || roomRoot == null) return;
            physicalGeometryReady = true;
            physicalGeometryError = "";
            physicalFloors.Clear(); physicalFloorColliders.Clear(); physicalObstacleBounds.Clear();
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            var floorY = float.PositiveInfinity;
            var room = RoomSpecCatalog.CurrentRoom;
            foreach (var collider in roomRoot.GetComponentsInChildren<Collider>(true))
            {
                // Use authored environment primitives, not a substring search over model descendants.
                // Generated ceilings are named "ceiling_floor_..." and must never raise the ground reference.
                if (collider.transform.parent != roomRoot) continue;
                var primitive = room.environmentPrimitives.Find(p => p != null && p.id == collider.name);
                if (primitive == null) continue;
                var label = (primitive.id + " " + primitive.label).ToLowerInvariant();
                if (!ContainsAny(label, "floor", "tile", "patch", "slab") ||
                    ContainsAny(label, "ceiling", "roof", "cap_", "border", "trim", "rug", "carpet", "inlay")) continue;
                var bounds = collider.bounds;
                if (bounds.size.x <= 0 || bounds.size.z <= 0 || bounds.size.y > 0.5f) continue;
                if (Vector3.Angle(collider.transform.up, Vector3.up) > 0.1f ||
                    Mathf.Abs(Mathf.DeltaAngle(collider.transform.eulerAngles.y, Mathf.Round(collider.transform.eulerAngles.y / 90) * 90)) > 0.1f)
                    physicalGeometryError = "Floor rotation is unsupported for physical entry. Researcher must review this layout.";
                physicalFloorColliders.Add(collider);
                physicalFloors.Add(Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z));
                min = Vector2.Min(min, new Vector2(bounds.min.x, bounds.min.z));
                max = Vector2.Max(max, new Vector2(bounds.max.x, bounds.max.z));
                floorY = Mathf.Min(floorY, bounds.max.y);
            }
            if (physicalFloors.Count == 0)
            { physicalGeometryError = "No supported floor geometry. Researcher must correct the room."; return; }
            foreach (var floor in physicalFloorColliders)
                if (floor.bounds.max.y > floorY + 0.1f)
                    physicalGeometryError = "Physical entry requires a single level floor. Researcher must review this layout.";
            var origin = room.hasPhysicalBuildArea ? room.physicalBuildAreaOrigin : (min + max - PhysicalRoomSize) * 0.5f;
            physicalVirtualOrigin = new Vector3(origin.x, floorY, origin.y);
            if (min.x < origin.x - 0.02f || min.y < origin.y - 0.02f ||
                max.x > origin.x + PhysicalRoomSize.x + 0.02f || max.y > origin.y + PhysicalRoomSize.y + 0.02f ||
                (room.hasPhysicalBuildArea && (room.physicalBuildAreaSize - PhysicalRoomSize).sqrMagnitude > 0.0001f))
                physicalGeometryError = "Virtual floor exceeds the calibrated classroom. Correct the layout before starting.";
            foreach (var pair in studyFurnitureRoots)
                if (pair.Value != null)
                    foreach (var renderer in pair.Value.GetComponentsInChildren<Renderer>(true))
                        if (renderer is not LineRenderer && renderer is not ParticleSystemRenderer &&
                            !renderer.name.StartsWith("GazeOutline", StringComparison.Ordinal))
                            physicalObstacleBounds.Add(renderer.bounds);
        }

        private void SetPhysicalGhost(bool visible)
        {
            if (visible && roomRoot != null)
            {
                if (vrStudyPanelRoot != null) vrStudyPanelRoot.gameObject.SetActive(false);
                if (vrStudyHudRoot != null) vrStudyHudRoot.SetActive(false);
                if (vrStudyWordImageHudRoot != null) vrStudyWordImageHudRoot.SetActive(false);
                foreach (var renderer in roomRoot.GetComponentsInChildren<Renderer>(true))
                {
                    if (!physicalHiddenRenderers.ContainsKey(renderer)) physicalHiddenRenderers.Add(renderer, renderer.forceRenderingOff);
                    renderer.forceRenderingOff = true;
                }
                if (physicalGhostRoot == null) BuildPhysicalGhost();
            }
            else if (physicalGhostVisible)
            {
                foreach (var entry in physicalHiddenRenderers)
                    if (entry.Key != null) entry.Key.forceRenderingOff = entry.Value;
                physicalHiddenRenderers.Clear();
            }
            physicalGhostVisible = visible;
            if (physicalGhostRoot != null) physicalGhostRoot.gameObject.SetActive(visible && physicalCalibration.valid);
            if (physicalBodyRing != null && runtimeCamera != null)
            {
                var position = runtimeCamera.transform.position; position.y = physicalVirtualOrigin.y + 0.06f;
                var points = new Vector3[33];
                for (int i = 0; i < points.Length; i++)
                    points[i] = position + new Vector3(Mathf.Cos(i * Mathf.PI / 16), 0, Mathf.Sin(i * Mathf.PI / 16)) * physicalBodyRadius;
                physicalBodyRing.SetPositions(points);
                SetGhostLineColor(physicalBodyRing, PhysicalEntryStable ? Color.green : new Color(1, 0.35f, 0.1f));
            }
        }

        private void BuildPhysicalGhost()
        {
            physicalGhostRoot = new GameObject("PhysicalRoomGhostOutlines").transform;
            physicalGhostMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default"));
            physicalGhostMaterial.color = Color.white;
            foreach (var floor in physicalFloors) GhostRect(floor, new Color(0.15f, 0.8f, 0.9f), physicalVirtualOrigin.y + 0.02f);
            foreach (var collider in roomRoot.GetComponentsInChildren<Collider>(true))
                if (!physicalFloorColliders.Contains(collider) && collider.bounds.min.y < physicalVirtualOrigin.y + 1.8f)
                {
                    var b = collider.bounds;
                    GhostRect(Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z), new Color(1, 0.55f, 0.25f), physicalVirtualOrigin.y + 0.03f);
                }
            foreach (var b in physicalObstacleBounds)
                GhostRect(Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z), new Color(1, 0.55f, 0.25f), physicalVirtualOrigin.y + 0.03f);
            var origin = new Vector2(physicalVirtualOrigin.x, physicalVirtualOrigin.z);
            var margin = Mathf.Max(physicalBodyRadius, physicalBoundaryMargin);
            GhostRect(new Rect(origin + Vector2.one * margin, PhysicalRoomSize - Vector2.one * (2 * margin)), Color.yellow, physicalVirtualOrigin.y + 0.04f);
            physicalBodyRing = GhostLine(33, Color.red);
        }

        private LineRenderer GhostLine(int count, Color color)
        {
            var line = new GameObject("Ghost outline").AddComponent<LineRenderer>();
            line.transform.SetParent(physicalGhostRoot, false);
            line.useWorldSpace = true; line.positionCount = count;
            line.sharedMaterial = physicalGhostMaterial;
            line.startWidth = line.endWidth = 0.015f;
            SetGhostLineColor(line, color);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }

        private static void SetGhostLineColor(LineRenderer line, Color color)
        {
            line.startColor = line.endColor = color;
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", color);
            properties.SetColor("_Color", color);
            line.SetPropertyBlock(properties);
        }

        private void GhostRect(Rect rect, Color color, float y)
        {
            GhostLine(5, color).SetPositions(new[] { new Vector3(rect.xMin, y, rect.yMin), new Vector3(rect.xMax, y, rect.yMin),
                new Vector3(rect.xMax, y, rect.yMax), new Vector3(rect.xMin, y, rect.yMax), new Vector3(rect.xMin, y, rect.yMin) });
        }

        private void UpdatePhysicalEntryUi()
        {
            if (!PhysicalRoomHolding) return;
            BuildVrStudyStartGate();
            if (vrStudyStartGate == null) return;
            vrStudyStartGate.gameObject.SetActive(true);
            var index = Mathf.Min(physicalCalibrationSamples.Count, 2);
            var point = index == 0 ? new Vector2(physicalMarkerInset, physicalMarkerInset)
                : index == 1 ? new Vector2(PhysicalRoomSize.x - physicalMarkerInset, physicalMarkerInset)
                : new Vector2(physicalMarkerInset, PhysicalRoomSize.y - physicalMarkerInset);
            var instruction = physicalCalibration.valid
                ? "GHOST ENTRY - real walking only\nCyan: floor. Orange: occupied. Yellow: classroom margin.\n" + physicalEntryStatus
                : $"ROOM CALIBRATION ({PhysicalRoomSize.x:F2} x {PhysicalRoomSize.y:F2} m)\n" +
                  $"Put the right controller flat on marker {(char)('A' + index)} ({point.x:F2}, {point.y:F2}) m, " +
                  "the same way each time, and pull the trigger.\n" + physicalEntryStatus;
            if (!physicalCalibration.valid && !physicalAnchorManual)
                instruction = "RESTORE CLASSROOM - same headset/account\n" + physicalAnchorStatus +
                    "\nUse saved room aligns the reference; it does not start learning. Recalibrate room records new A/B/C.";
            else if (!string.IsNullOrEmpty(physicalAnchorStatus)) instruction += "\n" + physicalAnchorStatus;
            if (physicalCalibration.valid && physicalAnchorManual && physicalCalibrationSamples.Count == 2)
            {
                var c = FixedRoomCalibration.MarkerC(PhysicalRoomSize, physicalMarkerInset);
                instruction += $"\nOptional check: controller on marker C ({c.x:F2}, {c.z:F2}) m + trigger.";
            }
            if (physicalCalibration.valid && physicalTrackingReady)
            {
                var p = runtimeCamera.transform.position - physicalVirtualOrigin;
                instruction += $"\nRoom X {p.x:F2} m | Z {p.z:F2} m | Eye {p.y:F2} m";
            }
            var canStart = physicalCalibration.valid && physicalTrackingReady && PhysicalEntryStable && CanStartPhysicalLearning(out _);
            // Manual points are recorded by the trigger with the controller on the floor, so the
            // panel button only shows which marker is next.
            var captureLabel = physicalAnchorManual ? $"Trigger on {(char)('A' + index)}" : physicalAnchorBusy ? "Restoring..."
                : physicalAnchorCandidate != null ? "Use saved room" : "Retry restore";
            var canCapture = !physicalAnchorManual && PhysicalRestoreButtonEnabled;
            vrStudyStartGate.SetPhysicalEntry(instruction, canStart, physicalLearningSuspended,
                !physicalCalibration.valid, captureLabel, canCapture, !physicalCalibration.valid && !physicalAnchorManual);
            if (stage != ExperimentStage.Study) vrStudyStartGate.StartButton.Label.text = "RESUME TEST HERE";
        }

        private void ClearPhysicalGhost()
        {
            SetPhysicalGhost(false);
            if (physicalGhostRoot != null)
            { if (Application.isPlaying) Destroy(physicalGhostRoot.gameObject); else DestroyImmediate(physicalGhostRoot.gameObject); }
            if (physicalGhostMaterial != null)
            { if (Application.isPlaying) Destroy(physicalGhostMaterial); else DestroyImmediate(physicalGhostMaterial); }
            physicalGhostRoot = null; physicalBodyRing = null; physicalGhostMaterial = null;
            physicalGeometryReady = false;
        }
    }
}
