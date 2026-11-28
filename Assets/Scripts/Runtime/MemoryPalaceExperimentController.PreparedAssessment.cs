using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MemPalaceLLM
{
    public sealed partial class MemoryPalaceExperimentController
    {
        private enum PreparedDesktopStep { Lookup, ImmediateVocabulary, ImmediateSpatial, ImmediateResults, DelayedRound1, Review, DelayedRound2, DelayedResults }
        private const float DelayedReviewSeconds = 8f * 60f;
        [SerializeField] private string postQuestionnaireUrl;
        [SerializeField] private string delayedQuestionnaireUrl;
        private PreparedDesktopStep preparedDesktopStep;
        private VRSessionPackage preparedAssessmentSession;
        private PreparedStudyAssessments preparedAssessments;
        private readonly List<MnemonicItemData> preparedQuestions = new();
        private readonly List<(string path, VRSessionPackage package)> delayedSessionMatches = new();
        private float preparedQuestionStarted;
        private int preparedQuestionIndex;
        private string preparedAnswer = string.Empty;
        private string delayedParticipantId = string.Empty;
        private string preparedSaveError = string.Empty;
        private string preparedSessionPath = string.Empty;
        private float delayedReviewDeadline;
        private MnemonicItemData delayedReviewItem;

        private bool InPreparedDesktop => stage == ExperimentStage.PreparedDesktop;
        private bool InPreparedVocabulary => InPreparedDesktop &&
            (preparedDesktopStep == PreparedDesktopStep.ImmediateVocabulary ||
             preparedDesktopStep == PreparedDesktopStep.DelayedRound1 ||
             preparedDesktopStep == PreparedDesktopStep.DelayedRound2);
        private bool InPreparedSpatial => InPreparedDesktop && preparedDesktopStep == PreparedDesktopStep.ImmediateSpatial;
        private bool InPreparedReview => InPreparedDesktop && preparedDesktopStep == PreparedDesktopStep.Review;
        private bool InDelayedResults => InPreparedDesktop && preparedDesktopStep == PreparedDesktopStep.DelayedResults;

        private void UpdatePreparedDesktop()
        {
            var keyboard = Keyboard.current;
            if (FormalStudyEndPending && keyboard != null &&
                (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                BeginPreparedImmediateTest();

            if (!InPreparedReview) return;
            if (Time.unscaledTime >= delayedReviewDeadline)
            {
                ClearStudyRoom();
                StopPreparedReviewAudio();
                BeginPreparedVocabulary(PreparedDesktopStep.DelayedRound2);
                return;
            }
            if (condition != ExperimentCondition.StudyB) HandleStudyControls();
        }

        private void BeginPreparedImmediateTest()
        {
            if (!FormalStudyEndPending) return;
            EndBirdViewRecording(true);
            RestoreFormalPaperEnvironment();
            SetStudyNavigationMode(false);
            ClearStudyRoom();

            ResetPreparedAssessments();
            preparedAssessmentSession = BuildCurrentVRSessionPackage();
            preparedAssessments = new PreparedStudyAssessments();
            preparedAssessmentSession.preparedAssessments = preparedAssessments;
            preparedSessionPath = Path.Combine(GetVRSessionPackageFolder(),
                BuildSafePackageFileStem(preparedAssessmentSession.participantId, preparedAssessmentSession.sessionId) + ".json");

            if (condition != ExperimentCondition.StudyB)
            {
                foreach (var item in currentItems)
                {
                    memorySnapshotPaths.TryGetValue(item.word, out var manual);
                    initialStudySnapshotPaths.TryGetValue(item.word, out var backup);
                    preparedAssessments.snapshots.Add(new PreparedStudySnapshot
                    {
                        word = item.word, anchorId = item.anchorId, manualPath = manual, initialPath = backup
                    });
                }
            }

            stage = ExperimentStage.PreparedDesktop;
            BeginPreparedVocabulary(PreparedDesktopStep.ImmediateVocabulary);
        }

        private void BeginPreparedVocabulary(PreparedDesktopStep step)
        {
            preparedDesktopStep = step;
            preparedQuestions.Clear();
            preparedQuestions.AddRange(currentItems);
            ShuffleList(preparedQuestions);
            preparedQuestionIndex = 0;
            preparedDesktopScroll = Vector2.zero;
            preparedAnswer = string.Empty;
            preparedQuestionStarted = Time.unscaledTime;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        private void SubmitPreparedVocabulary()
        {
            if (!InPreparedVocabulary || preparedQuestionIndex >= preparedQuestions.Count) return;
            var item = preparedQuestions[preparedQuestionIndex];
            var answer = (preparedAnswer ?? string.Empty).Trim();
            var response = new SnapshotTestResponse
            {
                phase = preparedDesktopStep == PreparedDesktopStep.ImmediateVocabulary ? FinalWordMeaningPhaseId
                    : preparedDesktopStep == PreparedDesktopStep.DelayedRound1 ? "delayed_round_1" : "delayed_round_2",
                targetWord = item.word, targetAnchorId = item.anchorId, chosenLabel = answer,
                isCorrect = IsPreTestMeaningCorrect(answer, item.meaning),
                responseTimeSeconds = Mathf.Max(0f, Time.unscaledTime - preparedQuestionStarted)
            };
            var responses = preparedDesktopStep == PreparedDesktopStep.ImmediateVocabulary ? preparedAssessments.immediateVocabulary
                : preparedDesktopStep == PreparedDesktopStep.DelayedRound1 ? preparedAssessments.delayedRound1 : preparedAssessments.delayedRound2;
            responses.Add(response);
            preparedAnswer = string.Empty;
            preparedQuestionStarted = Time.unscaledTime;
            if (++preparedQuestionIndex < preparedQuestions.Count) return;

            switch (preparedDesktopStep)
            {
                case PreparedDesktopStep.ImmediateVocabulary:
                    if (condition == ExperimentCondition.StudyB || !BeginPreparedSpatial()) CompletePreparedAssessment(false);
                    break;
                case PreparedDesktopStep.DelayedRound1:
                    BeginPreparedReview();
                    break;
                case PreparedDesktopStep.DelayedRound2:
                    CompletePreparedAssessment(true);
                    break;
            }
        }

        private bool BeginPreparedSpatial()
        {
            foreach (var snapshot in preparedAssessments.snapshots)
            {
                if (memorySnapshots.TryGetValue(snapshot.word, out var existing) && existing != null &&
                    !string.IsNullOrEmpty(snapshot.manualPath) && File.Exists(snapshot.manualPath)) continue;
                var image = TryLoadPreparedSnapshot(snapshot.manualPath) ?? TryLoadPreparedSnapshot(snapshot.initialPath);
                if (image != null)
                {
                    if (existing != null) Destroy(existing);
                    memorySnapshots[snapshot.word] = image;
                }
                else
                {
                    if (existing != null) Destroy(existing);
                    memorySnapshots.Remove(snapshot.word);
                    preparedAssessments.unavailableSpatialWords.Add(snapshot.word);
                }
            }

            activeRecognitionTestKind = RecognitionTestKind.SpatialAnchor;
            recognitionQueue.Clear();
            if (memorySnapshots.Count < MinimumRecognitionSnapshotCount)
            {
                preparedAssessments.unavailableSpatialWords = currentItems.Select(item => item.word).ToList();
                return false;
            }
            recognitionQueue.AddRange(BuildRecognitionQueue(RecognitionTestKind.SpatialAnchor));
            ShuffleList(recognitionQueue);
            recognitionIndex = 0;
            preparedDesktopStep = PreparedDesktopStep.ImmediateSpatial;
            PrepareRecognitionQuestion();
            return true;
        }

        private static Texture2D TryLoadPreparedSnapshot(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            var image = new Texture2D(2, 2);
            try
            {
                if (image.LoadImage(File.ReadAllBytes(path))) return image;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            Destroy(image);
            return null;
        }

        private void SubmitPreparedSpatial(string word)
        {
            if (!InPreparedSpatial || !recognitionOptions.Contains(word)) return;
            var target = FindItemByWord(currentRecognitionTargetWord);
            preparedAssessments.immediateSpatial.Add(new SnapshotTestResponse
            {
                phase = FinalSpatialAnchorPhaseId, targetWord = target.word, targetAnchorId = target.anchorId,
                optionWords = new List<string>(recognitionOptions), optionLabels = BuildRecognitionOptionLabels(),
                chosenWord = word, chosenLabel = FindItemByWord(word)?.anchorLabel,
                isCorrect = string.Equals(word, target.word, StringComparison.Ordinal),
                responseTimeSeconds = Mathf.Max(0f, Time.unscaledTime - postTestQuestionStartTime)
            });
            if (++recognitionIndex < recognitionQueue.Count) PrepareRecognitionQuestion();
            else CompletePreparedAssessment(false);
        }

        private void CompletePreparedAssessment(bool delayed)
        {
            if (delayed)
            {
                preparedAssessments.delayedCompleted = true;
                preparedAssessments.delayedCompletedUtc = DateTime.UtcNow.ToString("o");
            }
            else
            {
                preparedAssessments.immediateCompleted = true;
                preparedAssessmentSession.studyExposureTiming.spatialAssessmentUnavailable =
                    preparedAssessments.unavailableSpatialWords.Count > 0;
            }
            preparedDesktopStep = delayed ? PreparedDesktopStep.DelayedResults : PreparedDesktopStep.ImmediateResults;
            preparedDesktopScroll = Vector2.zero;
            SavePreparedAssessment();
        }

        private void SavePreparedAssessment()
        {
            try
            {
                // Replace only the named session archive, never another participant's session.
                Directory.CreateDirectory(Path.GetDirectoryName(preparedSessionPath));
                var pendingPath = preparedSessionPath + ".pending";
                File.WriteAllText(pendingPath, JsonUtility.ToJson(preparedAssessmentSession, true), Encoding.UTF8);
                if (File.Exists(preparedSessionPath)) File.Replace(pendingPath, preparedSessionPath, null);
                else File.Move(pendingPath, preparedSessionPath);
                preparedSaveError = string.Empty;
            }
            catch (Exception exception)
            {
                preparedSaveError = "Results could not be saved. " + exception.Message;
            }
        }

        private void OpenDelayedTest()
        {
            if (stage != ExperimentStage.Setup || playSessionActive) return;
            ResetPreparedAssessments();
            delayedParticipantId = string.Empty;
            preparedDesktopStep = PreparedDesktopStep.Lookup;
            stage = ExperimentStage.PreparedDesktop;
        }

        private void ResetPreparedAssessments()
        {
            preparedAssessmentSession = null;
            preparedAssessments = null;
            preparedSaveError = string.Empty;
            preparedSessionPath = string.Empty;
            delayedReviewItem = null;
            delayedSessionMatches.Clear();
        }

        private void FindDelayedSessions()
        {
            delayedSessionMatches.Clear();
            var id = (delayedParticipantId ?? string.Empty).Trim();
            preparedSaveError = "No eligible completed session was found for this Participant ID.";
            var folder = GetVRSessionPackageFolder();
            if (id.Length == 0 || !Directory.Exists(folder)) return;

            string[] paths;
            try { paths = Directory.GetFiles(folder, "session_package_*.json"); }
            catch (IOException exception) { preparedSaveError = "Could not read sessions. " + exception.Message; return; }
            catch (UnauthorizedAccessException exception) { preparedSaveError = "Could not read sessions. " + exception.Message; return; }

            foreach (var path in paths)
            {
                if (Path.GetFileName(path) == LatestVRSessionPackageFileName) continue;
                VRSessionPackage package;
                try { package = JsonUtility.FromJson<VRSessionPackage>(File.ReadAllText(path)); }
                catch (ArgumentException) { continue; }
                catch (IOException) { continue; }
                catch (UnauthorizedAccessException) { continue; }
                if (package == null || !string.Equals(package.participantId, id, StringComparison.OrdinalIgnoreCase) ||
                    package.preparedAssessments?.immediateCompleted != true || package.preparedAssessments.delayedCompleted ||
                    !TryValidateDelayedPackage(package)) continue;
                delayedSessionMatches.Add((path, package));
            }
            if (delayedSessionMatches.Count > 0) preparedSaveError = string.Empty;
            if (delayedSessionMatches.Count == 1)
                BeginDelayedSession(delayedSessionMatches[0].path, delayedSessionMatches[0].package);
        }

        private static bool TryValidateDelayedPackage(VRSessionPackage package)
        {
            var group = GetPreparedStudyGroup((ExperimentCondition)package.condition);
            return group.Length > 0 && string.Equals(package.studyGroup, group, StringComparison.Ordinal) &&
                   package.roomSpec?.anchors != null && package.mnemonicItems?.Count == RandomAdvancedWordCount &&
                   package.mnemonicItems.All(item => item != null && !string.IsNullOrEmpty(item.word) &&
                       !string.IsNullOrEmpty(item.meaning) && package.roomSpec.anchors.Any(anchor => anchor != null && anchor.id == item.anchorId)) &&
                   package.mnemonicItems.Select(item => item.word).Distinct(StringComparer.OrdinalIgnoreCase).Count() == RandomAdvancedWordCount;
        }

        private void BeginDelayedSession(string path, VRSessionPackage package)
        {
            preparedSessionPath = path;
            preparedAssessmentSession = package;
            preparedAssessments = package.preparedAssessments;
            preparedAssessments.delayedRound1.Clear();
            preparedAssessments.delayedRound2.Clear();
            condition = (ExperimentCondition)package.condition;
            participantId = package.participantId;
            sessionId = package.sessionId;
            currentItems = package.mnemonicItems;
            currentStory = package.storySession;
            RoomSpecCatalog.SetCurrentRoom(package.roomSpec);
            BeginPreparedVocabulary(PreparedDesktopStep.DelayedRound1);
        }

        private void BeginPreparedReview()
        {
            preparedDesktopStep = PreparedDesktopStep.Review;
            delayedReviewItem = null;
            LoadWordImagesForCurrentItems();
            if (condition != ExperimentCondition.StudyB)
            {
                BuildSelfChoiceRoom();
                ResetCameraForFurnitureAssignment();
            }
            delayedReviewDeadline = Time.unscaledTime + DelayedReviewSeconds;
            preparedAssessments.delayedReviewSeconds = DelayedReviewSeconds;
        }

        private void SelectDelayedReviewItem(MnemonicItemData item)
        {
            StopPreparedReviewAudio();
            preparedDesktopScroll = Vector2.zero;
            delayedReviewItem = item;
        }

        private void PlayDelayedReviewAudio()
        {
            if (!InPreparedReview || Time.unscaledTime >= delayedReviewDeadline ||
                condition == ExperimentCondition.StudyA || delayedReviewItem == null) return;
            var clip = StudyMaterialCatalog.LoadStoryAudio(delayedReviewItem.storyAudioResourcePath);
            EnsureTextToSpeechService();
            if (textToSpeech?.PlayLocalClip(clip, "delayed_review") != true)
                statusMessage = "Local story audio is unavailable.";
            else statusMessage = string.Empty;
        }

        private void StopPreparedReviewAudio()
        {
            textToSpeech?.Stop();
            statusMessage = string.Empty;
        }
    }
}
