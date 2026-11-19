using UnityEngine;
using UnityEngine.XR;
using XRCommonUsages = UnityEngine.XR.CommonUsages;

namespace MemPalaceLLM
{
    public sealed partial class MemoryPalaceExperimentController
    {
        private const float VrStudyEntryTrackingStableSeconds = 0.25f;
        private const float VrStudyEntryTrackingMaxSampleGap = 0.15f;
        private const float VrStudyMinimumFloorTrackedEyeHeight = 0.35f;
        private const float VrStudyOriginChangeGraceSeconds = 0.4f;

        private XRInputSubsystem vrStudyInputSubsystem;
        private TrackingOriginModeFlags vrStudyEntrySampleOrigin;
        private Vector3 vrStudyEntrySamplePosition;
        private float vrStudyEntryStableSince = -1f;
        private float vrStudyEntryLastSampleTime;

        private bool vrStudyHeightBaselineReady;
        private float vrStudyPreviousLocalEyeY;
        private TrackingOriginModeFlags vrStudyPreviousTrackingOrigin;
        private float vrStudyOriginChangeUntil = -1f;
        private bool vrStudyTrackingCallbacksRegistered;

        private Camera vrStudyCalibrationCamera;
        private int vrStudyCalibrationCullingMask;
        private CameraClearFlags vrStudyCalibrationClearFlags;
        private Color vrStudyCalibrationBackground;

        private bool TryGetStableVrStudyEntryPose(out Vector3 position, out Quaternion rotation)
        {
            var mode = ReadVrStudyTrackingOrigin();
            bool tracked;
            if (metaCameraRig != null)
            {
                var cameraPose = runtimeCamera.transform;
                position = cameraPose.localPosition;
                rotation = cameraPose.localRotation;
                var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
                // Meta's pose getter can succeed while the headset is still reporting
                // a default zero pose. Check position tracking independently.
                tracked = OVRNodeStateProperties.IsHmdPresent() &&
                          (!head.TryGetFeatureValue(XRCommonUsages.isTracked, out var isTracked) || isTracked) &&
                          (!head.TryGetFeatureValue(XRCommonUsages.trackingState, out var state) ||
                           (state & InputTrackingState.Position) != 0) &&
                          (OVRManager.loadedXRDevice != OVRManager.XRDevice.Oculus ||
                           OVRPlugin.GetNodePositionTracked(OVRPlugin.Node.EyeCenter)) &&
                          OVRNodeStateProperties.GetNodeStatePropertyVector3(
                              XRNode.CenterEye, NodeStatePropertyType.Position, OVRPlugin.Node.EyeCenter,
                              OVRPlugin.Step.Render, out var currentPosition) &&
                          (position - currentPosition).sqrMagnitude <= 0.01f;
            }
            else
            {
                tracked = TryGetXrNodePose(XRNode.Head, out position, out rotation, requireFullTracking: true);
            }

            return IsVrStudyEntryTrackingStable(tracked, mode, position, Time.unscaledTime);
        }

        private bool IsVrStudyEntryTrackingStable(
            bool tracked, TrackingOriginModeFlags origin, Vector3 position, float now)
        {
            if (!tracked || origin == TrackingOriginModeFlags.Unknown || !IsFiniteVrHeadPosition(position) ||
                ((origin & TrackingOriginModeFlags.Floor) != 0 && position.y < VrStudyMinimumFloorTrackedEyeHeight))
            {
                vrStudyEntryStableSince = -1f;
                return false;
            }

            if (vrStudyEntryStableSince < 0f || origin != vrStudyEntrySampleOrigin ||
                now - vrStudyEntryLastSampleTime > VrStudyEntryTrackingMaxSampleGap ||
                (position - vrStudyEntrySamplePosition).sqrMagnitude > 0.04f)
            {
                vrStudyEntryStableSince = now;
            }
            vrStudyEntrySampleOrigin = origin;
            vrStudyEntrySamplePosition = position;
            vrStudyEntryLastSampleTime = now;
            return now - vrStudyEntryStableSince >= VrStudyEntryTrackingStableSeconds;
        }

        private static bool IsFiniteVrHeadPosition(Vector3 value)
        {
            return float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z);
        }

        private TrackingOriginModeFlags ReadVrStudyTrackingOrigin()
        {
            var subsystem = InputDevices.GetDeviceAtXRNode(XRNode.Head).subsystem;
            if (subsystem == null || !subsystem.running)
            {
                subsystem = vrStudyInputSubsystem;
                if (subsystem == null || !subsystem.running)
                {
                    vrInputSubsystems.Clear();
                    SubsystemManager.GetSubsystems(vrInputSubsystems);
                    subsystem = vrInputSubsystems.Find(candidate => candidate != null && candidate.running);
                }
            }

            if (subsystem != vrStudyInputSubsystem)
            {
                if (vrStudyInputSubsystem != null)
                    vrStudyInputSubsystem.trackingOriginUpdated -= OnVrStudyTrackingOriginUpdated;
                vrStudyInputSubsystem = subsystem;
                if (vrStudyInputSubsystem != null)
                    vrStudyInputSubsystem.trackingOriginUpdated += OnVrStudyTrackingOriginUpdated;
                OnVrStudyTrackingOriginUpdated(subsystem);
            }

            return subsystem != null && subsystem.running
                ? subsystem.GetTrackingOriginMode()
                : TrackingOriginModeFlags.Unknown;
        }

        private void OnVrStudyTrackingOriginUpdated(XRInputSubsystem subsystem)
        {
            // A kept calibration must also be dropped when the origin changes between studies.
            if (UsesFixedPhysicalFrame || physicalCalibration.valid)
                InvalidatePhysicalCalibration("Tracking origin changed. Stop walking and recalibrate the room.");
            vrStudyEntryStableSince = -1f;
            vrStudyOriginChangeUntil = Time.unscaledTime + VrStudyOriginChangeGraceSeconds;
        }

        private void StartVrStudyTrackingContinuity(Vector3 localEye)
        {
            vrStudyPreviousTrackingOrigin = ReadVrStudyTrackingOrigin();
            vrStudyPreviousLocalEyeY = localEye.y;
            vrStudyHeightBaselineReady = true;
            vrStudyOriginChangeUntil = -1f;
            if (vrStudyTrackingCallbacksRegistered)
                return;

            if (metaCameraRig != null)
                metaCameraRig.UpdatedAnchors += AfterVrStudyMetaAnchorsUpdated;
            else
                Application.onBeforeRender += BeforeVrStudyRender;
            vrStudyTrackingCallbacksRegistered = true;
        }

        private void AfterVrStudyMetaAnchorsUpdated(OVRCameraRig rig)
        {
            BeforeVrStudyRender();
        }

        [BeforeRenderOrder(1000)]
        private void BeforeVrStudyRender()
        {
            if (stage != ExperimentStage.Study || vrRigRoot == null || runtimeCamera == null)
                return;

            MaintainVrStudyEyeHeight(
                runtimeCamera.transform.localPosition, ReadVrStudyTrackingOrigin(), Time.unscaledTime);
        }

        private void MaintainVrStudyEyeHeight(Vector3 localEye, TrackingOriginModeFlags origin, float now)
        {
            if (UsesFixedPhysicalRoom)
            {
                MaintainPhysicalRoomFloorHeight(); // Also hold the floor at the native tracking/before-render callback.
                return;
            }
            if (!vrStudyHeightBaselineReady || vrRigRoot == null || !IsFiniteVrHeadPosition(localEye))
                return;

            if (origin != TrackingOriginModeFlags.Unknown && origin != vrStudyPreviousTrackingOrigin)
            {
                if (vrStudyPreviousTrackingOrigin != TrackingOriginModeFlags.Unknown)
                    vrStudyOriginChangeUntil = now + VrStudyOriginChangeGraceSeconds;
                vrStudyPreviousTrackingOrigin = origin;
            }

            var localDeltaY = localEye.y - vrStudyPreviousLocalEyeY;
            vrStudyPreviousLocalEyeY = localEye.y;
            var absoluteDelta = Mathf.Abs(localDeltaY);
            var originShift = now <= vrStudyOriginChangeUntil && absoluteDelta >= 0.08f;
            // A provider can report the new pose without raising its origin event.
            // Reject a large one-sample vertical jump, not cumulative crouching.
            if (!originShift && absoluteDelta < VrTrackingOriginJumpDistance)
                return;

            var worldDeltaY = VrTrackingSpace.TransformVector(Vector3.up * localDeltaY).y;
            vrRigRoot.position -= Vector3.up * worldDeltaY;
            if (originShift)
                vrStudyOriginChangeUntil = -1f;
            Debug.Log($"MemPalaceXR: compensated vertical tracking jump of {worldDeltaY:+0.00;-0.00} m ({origin}).");
        }

        private void HideVrStudyUntilCalibrated()
        {
            if (stage != ExperimentStage.Study || runtimeCamera == null || vrStudyCalibrationCamera != null)
                return;

            vrStudyCalibrationCamera = runtimeCamera;
            vrStudyCalibrationCullingMask = runtimeCamera.cullingMask;
            vrStudyCalibrationClearFlags = runtimeCamera.clearFlags;
            vrStudyCalibrationBackground = runtimeCamera.backgroundColor;
            runtimeCamera.cullingMask = 0;
            runtimeCamera.clearFlags = CameraClearFlags.SolidColor;
            runtimeCamera.backgroundColor = Color.black;
        }

        private void RestoreVrStudyCameraRendering()
        {
            if (vrStudyCalibrationCamera != null)
            {
                vrStudyCalibrationCamera.cullingMask = vrStudyCalibrationCullingMask;
                vrStudyCalibrationCamera.clearFlags = vrStudyCalibrationClearFlags;
                vrStudyCalibrationCamera.backgroundColor = vrStudyCalibrationBackground;
            }
            vrStudyCalibrationCamera = null;
        }

        private void ClearVrStudyTrackingCalibration()
        {
            if (vrStudyTrackingCallbacksRegistered)
            {
                if (metaCameraRig != null)
                    metaCameraRig.UpdatedAnchors -= AfterVrStudyMetaAnchorsUpdated;
                Application.onBeforeRender -= BeforeVrStudyRender;
                vrStudyTrackingCallbacksRegistered = false;
            }
            if (vrStudyInputSubsystem != null)
                vrStudyInputSubsystem.trackingOriginUpdated -= OnVrStudyTrackingOriginUpdated;
            vrStudyInputSubsystem = null;
            vrStudyEntryStableSince = -1f;
            vrStudyHeightBaselineReady = false;
            vrStudyOriginChangeUntil = -1f;
            RestoreVrStudyCameraRendering();
        }
    }
}
