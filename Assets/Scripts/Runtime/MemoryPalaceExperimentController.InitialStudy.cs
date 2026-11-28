using System;
using System.Collections.Generic;
using UnityEngine;

namespace MemPalaceLLM
{
    public sealed partial class MemoryPalaceExperimentController
    {
        private const float InitialStudyPanelSeconds = 30f;
        private const string InitialStudyTransitionTitle = "Initial Study complete";
        private const string InitialStudyTransitionMessage = "Enter the formal Study Phase.";
        private readonly Dictionary<string, string> initialStudySnapshotPaths = new(StringComparer.OrdinalIgnoreCase);
        private bool initialStudyCompleted;
        private float initialStudyPanelRemaining;
        private float initialStudyLastVisibleAt = -1f;

        private bool InInitialStudy =>
            IsPreparedStudy && stage == ExperimentStage.Study && !studyAwaitingParticipantStart && !initialStudyCompleted;

        private bool InitialStudyTransitionPending =>
            IsPreparedStudy && stage == ExperimentStage.Study && initialStudyCompleted && formalStudyDeadline < 0f;

        private bool ShowingInitialStudyPanel => InInitialStudy && voiceRoutePhase == VoiceRoutePhase.ShowingInitialPanel;

        private void ResetInitialStudy()
        {
            initialStudyCompleted = false;
            initialStudyPanelRemaining = 0f;
            initialStudyLastVisibleAt = -1f;
            initialStudySnapshotPaths.Clear();
        }

        private void OpenInitialStudyPanel(MnemonicItemData item)
        {
            textToSpeech?.Stop();
            expectedVoiceUtteranceId = string.Empty;
            currentVoiceSubtitle = string.Empty;
            voiceRoutePhase = VoiceRoutePhase.ShowingInitialPanel;
            voiceRouteStatus = $"Viewing {item.anchorLabel} ({voiceRouteIndex + 1}/{currentItems.Count}).";
            initialStudyPanelRemaining = InitialStudyPanelSeconds;
            initialStudyLastVisibleAt = -1f;
            if (condition == ExperimentCondition.StudyA || condition == ExperimentCondition.StudyC)
                CaptureInitialStudySnapshot(item);
            LogInteraction("initial_study_panel_opened", item.word, item.anchorId, voiceRouteStatus);
        }

        private void CaptureInitialStudySnapshot(MnemonicItemData item)
        {
            if (initialStudySnapshotPaths.ContainsKey(item.word)) return;

            Texture2D texture = null;
            try
            {
                UpdateStudyFurnitureGazeHighlight(item);
                texture = CaptureCurrentCameraSnapshot(SceneSnapshotWidth, SceneSnapshotHeight);
                var path = SaveMemorySnapshotToPersistentStorage(item.word, texture, initialStudy: true);
                if (!string.IsNullOrEmpty(path))
                {
                    initialStudySnapshotPaths[item.word] = path;
                    LogInteraction("initial_study_snapshot_saved", item.word, item.anchorId, path);
                    return;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Initial Study snapshot failed for {item.word}: {exception.Message}");
            }
            finally
            {
                if (texture != null) Destroy(texture);
            }

            LogInteraction("initial_study_snapshot_failed", item.word, item.anchorId, "Automatic backup could not be saved.");
        }

        private void UpdateInitialStudyPresentation(float now)
        {
            if (!ShowingInitialStudyPanel || PhysicalRoomHolding || !vrHeadTrackingActive ||
                vrFocusedStudyHud == null || !vrFocusedStudyHud.activeInHierarchy)
            {
                initialStudyLastVisibleAt = -1f;
                return;
            }

            if (initialStudyLastVisibleAt >= 0f)
                initialStudyPanelRemaining = Mathf.Max(0f, initialStudyPanelRemaining - (now - initialStudyLastVisibleAt));
            initialStudyLastVisibleAt = now;
            if (initialStudyPanelRemaining > 0f) return;

            var item = vrFocusedStudyItem;
            EndVrStudyFocus("Initial Study card reached 30 seconds.");
            initialStudyLastVisibleAt = -1f;
            LogInteraction("initial_study_panel_closed", item.word, item.anchorId, "30 seconds elapsed.");
            voiceRouteIndex++;
            if (voiceRouteIndex < currentItems.Count)
            {
                SpeakCurrentVoiceGuide();
                return;
            }

            initialStudyCompleted = true;
            if (vrStudyHudRoot != null) vrStudyHudRoot.SetActive(false);
            voiceRoutePhase = VoiceRoutePhase.Complete;
            statusMessage = voiceRouteStatus = $"{InitialStudyTransitionTitle}. {InitialStudyTransitionMessage}";
            EndVrStudyRecording(true);
            LogInteraction("initial_study_completed", string.Empty, string.Empty,
                $"{currentItems.Count} cards displayed; {initialStudySnapshotPaths.Count} backup snapshots saved.");
            UpdatePreparedStudyGate();
        }

        private bool TryDescribeInitialStudy(out string title, out string body)
        {
            title = InitialStudyTransitionPending ? InitialStudyTransitionTitle : "Initial Study";
            body = InitialStudyTransitionPending ? InitialStudyTransitionMessage
                : ShowingInitialStudyPanel ? $"{Mathf.CeilToInt(initialStudyPanelRemaining)} s · The next furniture cue plays when this card closes."
                : GetCurrentVoiceRouteItem() is MnemonicItemData item
                    ? $"Find {item.anchorLabel}. Point at the furniture and press A."
                    : string.Empty;
            return InInitialStudy || InitialStudyTransitionPending;
        }

        private void UpdatePreparedStudyHud()
        {
            TryDescribeInitialStudy(out var title, out var body);
            if (InFormalStudy) body = GetFormalStudyInstruction();
            if (vrStudyHudTimerText != null)
                vrStudyHudTimerText.text = InFormalStudy ? $"Formal Study  |  {FormatPhaseTime(FormalStudyRemaining)} left"
                    : $"{title}  |  {voiceRouteIndex + 1}/{currentItems.Count}";
            if (vrStudyHudLearningPhaseText != null) vrStudyHudLearningPhaseText.text = body;
            if (vrStudyHudSubtitleRoot != null) vrStudyHudSubtitleRoot.SetActive(ShouldKeepVoiceSubtitleVisible());
            if (vrStudyHudSubtitleText != null) vrStudyHudSubtitleText.text = currentVoiceSubtitle;
            if (vrStudyHudAdvanceButton != null) vrStudyHudAdvanceButton.gameObject.SetActive(false);
            if (vrStudyHudLearningControlsRoot != null) vrStudyHudLearningControlsRoot.SetActive(true);
            UpdateVrHudLearningButtons(false, false);
            if (vrStudyHudProgressRoot != null) vrStudyHudProgressRoot.SetActive(false);
            if (vrStudyHudProgressInteractable != null) vrStudyHudProgressInteractable.Enabled = false;
            UpdateVrHudReviewActionButton(false);
            if (vrContextInstructionRoot != null) vrContextInstructionRoot.SetActive(false);
        }
    }
}
