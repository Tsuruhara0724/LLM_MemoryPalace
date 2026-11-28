using UnityEngine;

namespace MemPalaceLLM
{
    public sealed partial class MemoryPalaceExperimentController
    {
        private const string FormalStudyEndTitle = "Study complete";
        private const string FormalStudyEndMessage = "Take off the headset. Press Enter on the PC to start the immediate test.";
        private static readonly Color PaperStudyBackground = new(0.035f, 0.04f, 0.05f);
        private static readonly Color PaperColor = new(0.97f, 0.95f, 0.89f);
        private float formalStudyDeadline = -1f;
        private bool formalStudyEnded;
        private bool formalStoryAudioUnavailable;
        private GameObject formalPaperBoard;
        private Camera formalPaperCamera;
        private CameraClearFlags formalPreviousClearFlags;
        private Color formalPreviousBackground;
        private GameObject formalHiddenRoom;

        private bool InFormalStudy => IsPreparedStudy && stage == ExperimentStage.Study &&
                                      formalStudyDeadline >= 0f && !formalStudyEnded;
        private bool FormalStudyEndPending => IsPreparedStudy && stage == ExperimentStage.Study && formalStudyEnded;
        private bool UsesFormalPaperCards => InFormalStudy && condition == ExperimentCondition.StudyB;
        private bool FormalStudyUsesFurniture => InFormalStudy && condition != ExperimentCondition.StudyB;
        private float FormalStudyRemaining => Mathf.Clamp(formalStudyDeadline - Time.unscaledTime, 0f, StudyPhaseTargetSeconds);
        private bool CanInteractInFormalStudy => InFormalStudy && !PhysicalRoomHolding && Time.unscaledTime < formalStudyDeadline;

        private void ResetFormalStudy()
        {
            RestoreFormalPaperEnvironment();
            formalStudyDeadline = -1f;
            formalStudyEnded = false;
            formalStoryAudioUnavailable = false;
        }

        private void BeginFormalStudy()
        {
            if (!InitialStudyTransitionPending || PhysicalRoomHolding) return;

            StopVoiceRoute("The Initial Study route is complete.", true);
            studyStartTime = Time.unscaledTime;
            formalStudyDeadline = studyStartTime + StudyPhaseTargetSeconds;
            studyDurationSeconds = 0f;
            studyExposureTiming = new ExposureTimingData
            {
                activity = "formal_study", targetSeconds = StudyPhaseTargetSeconds, maximumSeconds = StudyPhaseTargetSeconds
            };
            viewedWords.Clear();
            if (vrStudyStartPanelRoot != null) vrStudyStartPanelRoot.gameObject.SetActive(false);
            BeginVrStudyRecording();

            if (UsesFormalPaperCards)
            {
                ApplyFormalPaperEnvironment();
                EnsureFormalPaperBoard();
            }
            else
            {
                voiceRouteIndex = 0;
                SpeakCurrentVoiceGuide();
            }

            statusMessage = "Formal Study started. You have 10 minutes.";
            LogInteraction("formal_study_started", string.Empty, string.Empty, GetPreparedStudyGroup(condition));
        }

        private void UpdateFormalStudyDeadline(float now)
        {
            if (!InFormalStudy || now < formalStudyDeadline) return;

            formalStudyEnded = true;
            StopVoiceRoute(FormalStudyEndMessage, false);
            SuspendFormalPaperInteraction();
            if (vrStudyHudRoot != null) vrStudyHudRoot.SetActive(false);
            ClearStudyFurnitureGazeHighlight();
            DismissVrSnapshotPreviewImmediately();
            DismissVrSnapshotFlashImmediately();
            flashOverlayAlpha = 0f;

            studyDurationSeconds = StudyPhaseTargetSeconds;
            studyExposureTiming.actualSeconds = StudyPhaseTargetSeconds;
            studyExposureTiming.deadlineReached = true;
            studyExposureTiming.maximumReached = true;
            studyExposureTiming.completed = true;
            EndVrStudyRecording(true);
            statusMessage = voiceRouteStatus = FormalStudyEndMessage;
            LogInteraction("formal_study_completed", string.Empty, string.Empty, "Reached the fixed 600-second limit.");
            UpdatePreparedStudyGate();
        }

        private void UpdatePreparedStudyGate()
        {
            if (vrStudyStartGate == null) return;
            if (FormalStudyEndPending)
                vrStudyStartGate.ShowStudyTransition(FormalStudyEndTitle, FormalStudyEndMessage);
            else if (InitialStudyTransitionPending)
                vrStudyStartGate.ShowStudyTransition(InitialStudyTransitionTitle, InitialStudyTransitionMessage, "Start Study");
            else return;
            vrStudyStartGate.gameObject.SetActive(true);
        }

        private bool HandlePreparedStudyPointer(VrPointerPress press, VrPanelButtonInteractable button, MnemonicItemData furniture)
        {
            if (press == VrPointerPress.Select && button != null)
            {
                HandleVrPanelButtonPress(button);
                return true;
            }
            if (InInitialStudy && !ShowingInitialStudyPanel && press == VrPointerPress.Select && furniture != null)
            {
                SelectStudyItem(furniture, "VR controller clicked the Initial Study furniture.");
                return true;
            }
            if (!CanInteractInFormalStudy) return false;

            if (press == VrPointerPress.Select && FormalStudyUsesFurniture && furniture != null)
            {
                SelectStudyItem(furniture, "VR controller clicked the formal Study furniture.");
                return true;
            }
            if (press == VrPointerPress.Next && IsVrStudyFocusActive())
            {
                ContinueFromVrStudyFocus();
                return true;
            }
            if (press == VrPointerPress.Capture && FormalStudyUsesFurniture &&
                vrFocusedStudyItem != null && !isCapturingSnapshot)
            {
                StartCoroutine(CaptureMemorySnapshotRoutine(vrFocusedStudyItem));
                return true;
            }
            return false;
        }

        private void OpenFormalStudyPanel(MnemonicItemData item)
        {
            textToSpeech?.Stop();
            expectedVoiceUtteranceId = string.Empty;
            currentVoiceSubtitle = string.Empty;
            if (FormalStudyUsesFurniture && voiceRouteIndex < currentItems.Count)
                voiceRoutePhase = VoiceRoutePhase.WaitingForTargetView;
            formalStoryAudioUnavailable = condition != ExperimentCondition.StudyA && !PlayFormalStudyStory(item);
            LogInteraction("formal_study_panel_opened", item.word, item.anchorId, string.Empty);
        }

        private bool PlayFormalStudyStory(MnemonicItemData item)
        {
            var clip = StudyMaterialCatalog.LoadStoryAudio(item.storyAudioResourcePath);
            var playing = textToSpeech?.PlayLocalClip(clip, BuildVoiceUtteranceId("formal_story", item)) == true;
            LogInteraction(playing ? "formal_study_story_played" : "formal_study_story_audio_unavailable",
                item.word, item.anchorId, item.storyAudioResourcePath);
            return playing;
        }

        private bool HasLocalStudyWordPronunciation(MnemonicItemData item) =>
            item != null && textToSpeech?.IsSpeechCached(item.word, "es", localOnly: true) == true;

        private void PlayFormalWordPronunciation(VrPanelButtonInteractable button)
        {
            if (!CanInteractInFormalStudy) return;
            MnemonicItemData item = null;
            if (condition == ExperimentCondition.StudyA && button == vrStudyPanel?.Pronounce && vrStudyPanel.IsReadable)
                item = vrFocusedStudyItem;
            else if (UsesFormalPaperCards && GetPaperForPronunciationButton(button) is { } paper)
                item = FindItemByWord(paper.OptionWord);
            if (HasLocalStudyWordPronunciation(item)) PlayStudyWordPronunciation(item);
        }

        private void CloseFormalStudyPanel()
        {
            var item = vrFocusedStudyItem;
            if (item == null) return;
            textToSpeech?.Stop();
            EndVrStudyFocus("Closed the formal Study card.");
            if (!FormalStudyUsesFurniture || GetCurrentVoiceRouteItem() != item) return;

            voiceRouteIndex++;
            if (voiceRouteIndex < currentItems.Count)
            {
                SpeakCurrentVoiceGuide();
                return;
            }
            voiceRoutePhase = VoiceRoutePhase.Complete;
            voiceRouteStatus = "All furniture visited. Revisit any furniture until time is up.";
        }

        private string GetFormalStudyInstruction()
        {
            if (FormalStudyEndPending) return FormalStudyEndMessage;
            if (UsesFormalPaperCards) return "Hold Grip to pull a card closer. Let go to leave it there, or flick and let go to toss it. Press A on Play word.";
            var item = GetCurrentVoiceRouteItem();
            return item != null ? $"Find {item.anchorLabel}. Point at the furniture and press A."
                : "You can revisit any furniture.";
        }

        private string GetFormalCardStatus(MnemonicItemData item)
        {
            var timer = FormatPhaseTime(FormalStudyRemaining) + " left";
            var capture = HasSavedSnapshot(item) ? "Grip: replace view" : "Grip: capture view";
            return timer + " · " + capture + (formalStoryAudioUnavailable ? " · Audio unavailable" : "");
        }

        private void ApplyFormalPaperEnvironment()
        {
            if (roomRoot != null && roomRoot.gameObject.activeSelf)
            {
                formalHiddenRoom = roomRoot.gameObject;
                formalHiddenRoom.SetActive(false);
            }
            if (runtimeCamera == null || formalPaperCamera == runtimeCamera) return;
            RestoreFormalPaperCamera();
            formalPaperCamera = runtimeCamera;
            formalPreviousClearFlags = runtimeCamera.clearFlags;
            formalPreviousBackground = runtimeCamera.backgroundColor;
            runtimeCamera.clearFlags = CameraClearFlags.SolidColor;
            runtimeCamera.backgroundColor = PaperStudyBackground;
        }

        private void RestoreFormalPaperCamera()
        {
            if (formalPaperCamera != null)
            {
                formalPaperCamera.clearFlags = formalPreviousClearFlags;
                formalPaperCamera.backgroundColor = formalPreviousBackground;
            }
            formalPaperCamera = null;
        }

        private void RestoreFormalPaperEnvironment()
        {
            SuspendFormalPaperInteraction();
            if (formalHiddenRoom != null) formalHiddenRoom.SetActive(true);
            formalHiddenRoom = null;
            RestoreFormalPaperCamera();
            if (formalPaperBoard != null)
            {
                formalPaperBoard.SetActive(false);
                Destroy(formalPaperBoard);
                formalPaperBoard = null;
            }
        }

    }
}
