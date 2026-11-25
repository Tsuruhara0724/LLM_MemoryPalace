using System;
using UnityEngine;
using UnityEngine.XR;
using XRCommonUsages = UnityEngine.XR.CommonUsages;

namespace MemPalaceLLM
{
    public sealed partial class MemoryPalaceExperimentController
    {
        [Header("Research: Furniture Head Gaze")]
        [SerializeField] private bool enableFurnitureGazeRecording = true;
        [SerializeField, Min(1f)] private float furnitureGazeMaxDistance = 100f;
        [Tooltip("Longer gaps break continuity and are excluded from gaze duration.")]
        [SerializeField, Range(0.05f, 1f)] private float furnitureGazeMaxSampleGap = 0.25f;
        [Tooltip("Draw the research ray with Unity debug gizmos; no participant laser is created.")]
        [SerializeField] private bool drawFurnitureGazeRay = true;
        [Tooltip("Live research results. Inspect during Play; these reset at Start Learning.")]
        [SerializeField] private FurnitureGazeRecorder vrFurnitureGaze = new();

        private FurnitureGazeRaycaster furnitureGazeRaycaster;
        private bool researchApplicationPaused;
        private bool researchApplicationFocused = true;

        public System.Collections.Generic.IReadOnlyList<FurnitureGazeSummary> FurnitureGazeSummaries => vrFurnitureGaze.summaries;
        public string ResearchSessionId => sessionId;

        // Learning-only events remain compatible. BirdView uses the shared head-pose
        // validity below, with a wider lifecycle and a stored learning-clock offset.
        // A subscriber must start a new path at every sample with continuous == false.
        public event Action<RoomSpecDefinition> VrStudyRecordingStarted;
        public event Action<VrStudyPoseSample> VrStudyPoseSampled;
        public event Action<double> VrStudyRecordingEnded;

        private void BeginVrStudyRecording()
        {
            var now = Time.realtimeSinceStartupAsDouble;
            EnsureBirdViewRecording(now);
            birdViewRecorder.MarkLearningStart(now);
            vrFurnitureGaze.Reset();
            if (!enableVrStudyMode || !enableFurnitureGazeRecording) return;
            furnitureGazeRaycaster = new FurnitureGazeRaycaster();
            furnitureGazeRaycaster.Register(studyFurnitureRoots);
            vrFurnitureGaze.Begin(RoomSpecCatalog.Anchors, now,
                furnitureGazeMaxSampleGap, furnitureGazeMaxDistance);
            if (VrStudyRecordingStarted != null)
                VrStudyRecordingStarted.Invoke(JsonUtility.FromJson<RoomSpecDefinition>(
                    JsonUtility.ToJson(RoomSpecCatalog.CurrentRoom)));
        }

        private void LateUpdate()
        {
            if (!vrFurnitureGaze.IsRecording && !birdViewRecorder.IsRecording) return;
            var now = Time.realtimeSinceStartupAsDouble;
            var poseValid = IsResearchHeadPoseValid();
            if (!vrFurnitureGaze.IsRecording)
            {
                TickBirdViewRecording(now, poseValid);
                return;
            }
            if (stage != ExperimentStage.Study)
            {
                EndVrStudyRecording(false);
                TickBirdViewRecording(now, poseValid);
                return;
            }

            var valid = poseValid && enableFurnitureGazeRecording && !studyAwaitingParticipantStart;
            var position = valid ? runtimeCamera.transform.position : Vector3.zero;
            var forward = valid ? runtimeCamera.transform.forward : Vector3.zero;
            string anchorId = null;
            if (valid)
            {
                var ray = new Ray(position, forward);
                anchorId = furnitureGazeRaycaster.FindTarget(ray, vrFurnitureGaze.info.maxRayDistanceMeters, vrRigRoot, out var hit);
                var distance = Vector3.Distance(position, hit);
                if (anchorId != null && IsResearchUiBlocking(ray, distance)) anchorId = null;
                if (drawFurnitureGazeRay)
                    Debug.DrawLine(position, hit, anchorId == null ? Color.gray : Color.cyan);
            }
            var continuous = vrFurnitureGaze.Sample(now, anchorId, valid);
            VrStudyPoseSampled?.Invoke(new VrStudyPoseSample(vrFurnitureGaze.info.elapsedSeconds,
                position, forward, valid, continuous, anchorId));
            TickBirdViewRecording(now, poseValid);
        }

        private bool IsResearchHeadPoseValid()
        {
            if (UsesFixedPhysicalFrame &&
                (!physicalCalibration.valid || physicalLearningSuspended)) return false;
            if (!enableVrStudyMode ||
                runtimeCamera == null || !runtimeCamera.isActiveAndEnabled || runtimeCamera.cullingMask == 0 ||
                researchApplicationPaused || !researchApplicationFocused || Time.timeScale <= 0f ||
                !vrHeadTrackingActive || !IsXrDisplayRunning()) return false;

            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (head.TryGetFeatureValue(XRCommonUsages.userPresence, out var present) && !present) return false;
            if (head.TryGetFeatureValue(XRCommonUsages.isTracked, out var tracked) && !tracked) return false;
            if (head.TryGetFeatureValue(XRCommonUsages.trackingState, out var state) &&
                (state & (InputTrackingState.Position | InputTrackingState.Rotation)) !=
                (InputTrackingState.Position | InputTrackingState.Rotation)) return false;

            // Meta's native tracking also works when the legacy InputDevices handle is empty.
            if (metaCameraRig != null && OVRPlugin.initialized)
            {
                if (!OVRPlugin.userPresent || !OVRPlugin.hasVrFocus || !OVRPlugin.hasInputFocus ||
                    !OVRPlugin.GetNodePositionTracked(OVRPlugin.Node.EyeCenter) ||
                    !OVRPlugin.GetNodeOrientationTracked(OVRPlugin.Node.EyeCenter)) return false;
            }
            else if (!head.isValid || !head.TryGetFeatureValue(XRCommonUsages.isTracked, out var hasTracking) ||
                     !hasTracking || !head.TryGetFeatureValue(XRCommonUsages.devicePosition, out _) ||
                     !head.TryGetFeatureValue(XRCommonUsages.deviceRotation, out _)) return false;

            return IsFiniteVrHeadPosition(runtimeCamera.transform.position) &&
                   IsFiniteVrHeadPosition(runtimeCamera.transform.forward);
        }

        private bool IsResearchUiBlocking(Ray ray, float distance)
        {
            return furnitureGazeRaycaster.IsUiBlocking(ray, distance, vrWorldUiRoot, runtimeCamera) ||
                   furnitureGazeRaycaster.IsUiBlocking(ray, distance,
                       vrStudyHudRoot != null ? vrStudyHudRoot.transform : null, runtimeCamera) ||
                   furnitureGazeRaycaster.IsUiBlocking(ray, distance,
                       vrStudyWordImageHudRoot != null ? vrStudyWordImageHudRoot.transform : null, runtimeCamera) ||
                   furnitureGazeRaycaster.IsUiBlocking(ray, distance,
                       vrFocusedStudyHud != null ? vrFocusedStudyHud.transform : null, runtimeCamera) ||
                   furnitureGazeRaycaster.IsUiBlocking(ray, distance,
                       vrSnapshotPreviewRoot != null ? vrSnapshotPreviewRoot.transform : null, runtimeCamera) ||
                   furnitureGazeRaycaster.IsUiBlocking(ray, distance,
                       vrSnapshotFlashRoot != null ? vrSnapshotFlashRoot.transform : null, runtimeCamera);
        }

        private void SuspendVrStudyRecording(string reason)
        {
            var now = Time.realtimeSinceStartupAsDouble;
            vrFurnitureGaze.Suspend(now, reason);
            birdViewRecorder.Suspend(now, reason, BirdViewPhase());
        }

        private void EndVrStudyRecording(bool completed)
        {
            var now = Time.realtimeSinceStartupAsDouble;
            if (completed) birdViewRecorder.MarkLearningEnd(now);
            if (!vrFurnitureGaze.IsRecording) return;
            vrFurnitureGaze.End(now, enableFurnitureGazeRecording && !studyAwaitingParticipantStart && IsResearchHeadPoseValid(), completed);
            VrStudyRecordingEnded?.Invoke(vrFurnitureGaze.info.elapsedSeconds);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && UsesFixedPhysicalFrame)
                InvalidatePhysicalCalibration("Application paused; verify the room reference again.");
            researchApplicationPaused = paused;
            if (paused) SuspendVrStudyRecording("application_paused");
        }

        private void OnApplicationFocus(bool focused)
        {
            // In the Editor this callback means Game-view focus: opening the research
            // window must not stop recording. Native HMD focus is checked separately.
            researchApplicationFocused = focused || Application.isEditor;
            if (!researchApplicationFocused) SuspendVrStudyRecording("application_unfocused");
        }

        private void OnDisable()
        {
            SetMetaStickLocomotionBlocked(null, false);
            SuspendVrStudyRecording("controller_disabled");
        }
    }
}
