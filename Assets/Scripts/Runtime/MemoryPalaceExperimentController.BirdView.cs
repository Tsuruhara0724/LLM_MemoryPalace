using UnityEngine;

namespace MemPalaceLLM
{
    public sealed partial class MemoryPalaceExperimentController
    {
        [Header("Research: BirdView")]
        [SerializeField] private bool enableBirdViewRecording = true;
        [SerializeField, Range(2f, 30f)] private float birdViewSampleRateHz = 10f;
        [SerializeField, Range(0.05f, 1f)] private float birdViewMaxSampleGap = 0.25f;
        [Tooltip("A larger one-frame displacement starts a new path, rather than drawing a teleport as walking.")]
        [SerializeField, Min(0.1f)] private float birdViewDiscontinuityDistance = 1.5f;
        private BirdViewRecorder birdViewRecorder = new();

        public BirdViewRecording BirdViewData => birdViewRecorder.Data;
        public bool IsBirdViewRecording => birdViewRecorder.IsRecording;

        private bool IsBirdViewVrStage() => !vignetteTestActive &&
            (stage == ExperimentStage.Study || stage == ExperimentStage.Recall);

        private void EnsureBirdViewRecording(double now)
        {
            if (!enableBirdViewRecording || !enableVrStudyMode || !IsBirdViewVrStage() ||
                roomRoot == null || birdViewRecorder.Data.started) return;
            birdViewRecorder.Begin(BirdViewLayout.Capture(RoomSpecCatalog.CurrentRoom, studyFurnitureRoots), now,
                1.0 / Mathf.Clamp(birdViewSampleRateHz, 2, 30), birdViewMaxSampleGap, birdViewDiscontinuityDistance, true);
        }

        private int BirdViewLearningRound()
        {
            if (stage != ExperimentStage.Study || studyAwaitingParticipantStart || PhysicalRoomHolding ||
                !ConditionUsesStoryNarration() || !enableVoiceGuidance || debugSkipVoiceAudioForCurrentStudy ||
                HasCompletedRequiredVoicePasses() || allPhotoShowcaseActive) return 0;
            return IsSpanishWordLearningPass() ? 2 : 1;
        }

        private string BirdViewPhase()
        {
            if (PhysicalRoomHolding)
                return physicalLearningSuspended ? "physical_pause" : physicalCalibration.valid ? "ghost_entry" : "room_calibration";
            if (stage == ExperimentStage.Study)
                return studyAwaitingParticipantStart ? "ready" : IsVrReviewPhaseActive() || allPhotoShowcaseActive ? "review" : "learning";
            return stage.ToString().ToLowerInvariant();
        }

        private void TickBirdViewRecording(double now, bool poseValid)
        {
            if (!birdViewRecorder.IsRecording) return;
            if (!IsBirdViewVrStage()) { EndBirdViewRecording(false); return; }
            if (!enableBirdViewRecording)
            {
                birdViewRecorder.Suspend(now, "recording_disabled", BirdViewPhase());
                return;
            }
            birdViewRecorder.Observe(now,
                poseValid ? runtimeCamera.transform.position : Vector3.zero,
                poseValid ? runtimeCamera.transform.forward : Vector3.zero,
                poseValid, BirdViewPhase(), vrFurnitureGaze.IsRecording ? vrFurnitureGaze.CurrentAnchorId : null, BirdViewLearningRound());
        }

        private void EndBirdViewRecording(bool completed)
        {
            if (!birdViewRecorder.IsRecording) return;
            var now = Time.realtimeSinceStartupAsDouble;
            if (IsBirdViewVrStage()) TickBirdViewRecording(now, IsResearchHeadPoseValid());
            birdViewRecorder.End(now, completed);
        }
    }
}
