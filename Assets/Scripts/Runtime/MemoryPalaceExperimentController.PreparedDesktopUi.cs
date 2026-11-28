using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MemPalaceLLM
{
    public sealed partial class MemoryPalaceExperimentController
    {
        private Vector2 preparedDesktopScroll;
        private bool UsesPreparedDesktopCanvas => InPreparedVocabulary || InPreparedSpatial;

        private string GetPreparedDesktopTitle() => preparedDesktopStep switch
        {
            PreparedDesktopStep.Lookup => "Delayed Test",
            PreparedDesktopStep.ImmediateVocabulary => "Immediate vocabulary test",
            PreparedDesktopStep.ImmediateSpatial => "Furniture-word matching test",
            PreparedDesktopStep.ImmediateResults => "Immediate test results",
            PreparedDesktopStep.DelayedRound1 => "Delayed Test · Round 1",
            PreparedDesktopStep.Review => "Review",
            PreparedDesktopStep.DelayedRound2 => "Delayed Test · Round 2",
            _ => "Delayed Test results"
        };

        private void AddSceneUiDelayedTestEntry()
        {
            var button = editableSceneUi.Get<Button>("Setup_DelayedTest");
            if (button == null)
            {
                var source = editableSceneUi.Get<Button>("Setup_Start");
                if (source == null) return;
                button = Instantiate(source, source.transform.parent);
                button.name = "Setup_DelayedTest";
                var rect = (RectTransform)button.transform;
                rect.anchoredPosition += Vector2.left * 300f;
                var label = button.GetComponentInChildren<Text>(true);
                label.name = "Setup_DelayedTestLabel";
                label.text = "Delayed Test";
                button.onClick = new Button.ButtonClickedEvent();
            }
            button.onClick.AddListener(OpenDelayedTest);
        }

        private void SubmitVocabularyInput()
        {
            if (InPreparedVocabulary) SubmitPreparedVocabulary();
            else SubmitPreTestAnswer();
        }

        private void RefreshPreparedVocabulary()
        {
            var item = preparedQuestions[preparedQuestionIndex];
            editableSceneUi.SetText("PreTest_Title", GetPreparedDesktopTitle());
            editableSceneUi.SetText("PreTest_Instructions",
                "Type the English meaning for each of the eight words. Leave it blank if you do not know.");
            editableSceneUi.SetVisible("PreTest_QuestionGroup", true);
            editableSceneUi.SetVisible("PreTest_ErrorGroup", false);
            editableSceneUi.SetInteractable("PreTest_Submit", true);
            editableSceneUi.SetText("PreTest_Counter", $"Word {preparedQuestionIndex + 1} / {preparedQuestions.Count}");
            editableSceneUi.SetText("PreTest_Word", item.word);
            editableSceneUi.SetText("PreTest_Timer", string.Empty);
            editableSceneUi.SetInputText("PreTest_Answer", preparedAnswer);
        }

        private void DrawPreparedDesktop()
        {
            EnsureStyles();
            EnsureSimpleSetupStyles();
            if (Event.current.type == EventType.Layout) guiBlockRects.Clear();

            var reviewRoom = InPreparedReview && condition != ExperimentCondition.StudyB;
            var width = Mathf.Min(Screen.width - 32f, reviewRoom ? 475f : 1000f);
            var rect = new Rect(reviewRoom ? 16f : (Screen.width - width) * 0.5f, 18f, width, Screen.height - 36f);
            GUI.Box(rect, GUIContent.none, panelStyle);
            RegisterGuiRect(rect);
            GUILayout.BeginArea(new Rect(rect.x + 16, rect.y + 12, rect.width - 32, rect.height - 24));
            GUILayout.Label(GetPreparedDesktopTitle(), titleStyle);
            if (InPreparedVocabulary) DrawPreparedVocabularyFallback();
            else if (InPreparedSpatial) DrawPreparedSpatialFallback();
            else if (InPreparedReview) DrawPreparedReview();
            else if (preparedDesktopStep == PreparedDesktopStep.Lookup) DrawDelayedLookup();
            else DrawPreparedResults();
            GUILayout.EndArea();
        }

        private void DrawPreparedVocabularyFallback()
        {
            GUILayout.Label($"Word {preparedQuestionIndex + 1} / {preparedQuestions.Count}", mutedStyle);
            GUILayout.Label(preparedQuestions[preparedQuestionIndex].word, titleStyle);
            GUI.SetNextControlName("PreparedVocabularyAnswer");
            preparedAnswer = GUILayout.TextField(preparedAnswer, setupFieldStyle);
            if (GUILayout.Button("Submit and continue", buttonStyle) ||
                Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return)
                SubmitPreparedVocabulary();
        }

        private void DrawPreparedSpatialFallback()
        {
            GUILayout.Label("Choose the furniture view that matches the Spanish word.", mutedStyle);
            GUILayout.Label(currentRecognitionTargetWord, titleStyle);
            GUILayout.BeginHorizontal();
            foreach (var word in recognitionOptions.ToArray())
                if (GUILayout.Button(memorySnapshots[word], buttonStyle, GUILayout.Width(220f), GUILayout.Height(140f)))
                    SubmitPreparedSpatial(word);
            GUILayout.EndHorizontal();
        }

        private void DrawDelayedLookup()
        {
            GUILayout.Label("Participant ID", labelStyle);
            delayedParticipantId = GUILayout.TextField(delayedParticipantId, setupFieldStyle, GUILayout.MaxWidth(400f));
            if (GUILayout.Button("Find session", buttonStyle, GUILayout.MaxWidth(220f))) FindDelayedSessions();
            if (!string.IsNullOrEmpty(preparedSaveError)) GUILayout.Label(preparedSaveError, mutedStyle);
            if (delayedSessionMatches.Count > 1)
            {
                GUILayout.Label("Select the original session.", labelStyle);
                foreach (var match in delayedSessionMatches.ToArray())
                    if (GUILayout.Button($"{match.package.sessionId} · Group {match.package.studyGroup}", buttonStyle))
                        BeginDelayedSession(match.path, match.package);
            }
            if (GUILayout.Button("Back to setup", buttonStyle, GUILayout.MaxWidth(220f))) stage = ExperimentStage.Setup;
        }

        private void DrawPreparedReview()
        {
            GUILayout.Label(FormatPhaseTime(Mathf.Max(0f, delayedReviewDeadline - Time.unscaledTime)) + " left", labelStyle);
            if (delayedReviewItem == null)
            {
                if (condition == ExperimentCondition.StudyB)
                {
                    for (var row = 0; row < 2; row++)
                    {
                        GUILayout.BeginHorizontal();
                        for (var col = 0; col < 4; col++)
                        {
                            var item = currentItems[row * 4 + col];
                            GUILayout.BeginVertical(sectionStyle, GUILayout.ExpandWidth(true));
                            if (GUILayout.Button(item.word + "  ·  " + item.meaning, buttonStyle)) SelectDelayedReviewItem(item);
                            var image = GetStudyWordImageTexture(item);
                            if (image != null && GUILayout.Button(image, buttonStyle, GUILayout.Height(86f)))
                                SelectDelayedReviewItem(item);
                            GUILayout.Label(ResolveVoiceStorySegment(item), mutedStyle, GUILayout.Height(55f));
                            GUILayout.EndVertical();
                        }
                        GUILayout.EndHorizontal();
                    }
                }
                else
                {
                    GUILayout.Label("Click a piece of furniture to review its word.", mutedStyle);
                    foreach (var item in currentItems)
                        if (GUILayout.Button(item.anchorLabel, buttonStyle)) SelectDelayedReviewItem(item);
                }
                return;
            }

            var selected = delayedReviewItem;
            GUILayout.Label(selected.word, titleStyle);
            GUILayout.Label(selected.meaning, labelStyle);
            if (condition != ExperimentCondition.StudyA)
            {
                preparedDesktopScroll = GUILayout.BeginScrollView(preparedDesktopScroll, GUILayout.ExpandHeight(true));
                var image = GetStudyWordImageTexture(selected);
                if (image != null) GUILayout.Label(image, GUILayout.MaxWidth(380f), GUILayout.Height(190f));
                GUILayout.Label(ResolveVoiceStorySegment(selected), labelStyle);
                GUILayout.EndScrollView();
                if (GUILayout.Button("Play story", buttonStyle)) PlayDelayedReviewAudio();
                if (!string.IsNullOrEmpty(statusMessage)) GUILayout.Label(statusMessage, mutedStyle);
            }
            if (GUILayout.Button(condition == ExperimentCondition.StudyB ? "Back to all cards" : "Back to room", buttonStyle))
                SelectDelayedReviewItem(null);
        }

        private void DrawPreparedResults()
        {
            var vocabulary = InDelayedResults ? preparedAssessments.delayedRound2 : preparedAssessments.immediateVocabulary;
            GUILayout.Label($"Vocabulary  {vocabulary.Count(answer => answer.isCorrect)} / {vocabulary.Count}", labelStyle);
            preparedDesktopScroll = GUILayout.BeginScrollView(preparedDesktopScroll);
            foreach (var answer in vocabulary)
            {
                var result = answer.isCorrect ? "Correct" : $"Incorrect · Correct answer: {FindItemByWord(answer.targetWord)?.meaning}";
                var entered = string.IsNullOrEmpty(answer.chosenLabel) ? "(blank)" : answer.chosenLabel;
                GUILayout.Label($"{answer.targetWord} · {entered} · {result}", labelStyle);
            }
            if (!InDelayedResults && condition != ExperimentCondition.StudyB)
            {
                var spatial = preparedAssessments.immediateSpatial;
                GUILayout.Label($"Furniture  {spatial.Count(answer => answer.isCorrect)} / {spatial.Count}", labelStyle);
                foreach (var answer in spatial)
                {
                    var result = answer.isCorrect ? "Correct" : $"Incorrect · Correct furniture: {FindItemByWord(answer.targetWord)?.anchorLabel}";
                    GUILayout.Label($"{answer.targetWord} · {answer.chosenLabel} · {result}", labelStyle);
                }
                if (preparedAssessments.unavailableSpatialWords.Count > 0)
                    GUILayout.Label("No usable three-choice question for " +
                        string.Join(", ", preparedAssessments.unavailableSpatialWords), mutedStyle);
            }
            GUILayout.EndScrollView();

            if (!string.IsNullOrEmpty(preparedSaveError))
            {
                GUILayout.Label(preparedSaveError, mutedStyle);
                if (GUILayout.Button("Retry saving", buttonStyle)) SavePreparedAssessment();
                return;
            }

            var questionnaire = InDelayedResults ? "Delayed Test Questionnaire" : "Post-Questionnaire";
            var url = InDelayedResults ? delayedQuestionnaireUrl : postQuestionnaireUrl;
            GUILayout.Label($"Results saved. Complete the {questionnaire} using your existing study link.", labelStyle);
            if (Uri.TryCreate(url, UriKind.Absolute, out var link) && link.Scheme == Uri.UriSchemeHttps &&
                GUILayout.Button("Open " + questionnaire, buttonStyle))
                Application.OpenURL(link.AbsoluteUri);
        }
    }
}
