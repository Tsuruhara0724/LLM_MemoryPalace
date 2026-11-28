using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MemPalaceLLM
{
    public sealed partial class MemoryPalaceExperimentController
    {
        private const string TextMatchingInstruction = "Choose one piece of furniture for each word. Use each piece only once.";
        private const string UnassignedFurnitureLabel = "Choose furniture";
        private const string SaveMatchingForLaterLabel = "Save Matching for Later";
        private const string LeaveMatchingLabel = "Leave without finishing";
        private const string MatchingSavedForLaterMessage = "Matching saved. Restart Play, then load the local Quest package in Research Settings.";
        private readonly List<AnchorDefinition> textMatchingAnchors = new();
        private readonly List<string> textMatchingOptions = new();
        private readonly List<Dropdown> textMatchingDropdowns = new();
        private readonly List<Text> textMatchingWordLabels = new();
        private string textMatchingFeedback = string.Empty;
        private int textMatchingExpandedRow = -1;
        private Vector2 textMatchingOptionsScroll;
        private GameObject textMatchingRows;
        private Vector2 matchingPanelMin;
        private Vector2 matchingPanelMax;
        private Vector2 matchingOffsetMin;
        private Vector2 matchingOffsetMax;
        private bool matchingPanelExpanded;

        private bool CanSaveMatchingForLater => IsPreparedStudy && CanEnterStudyAfterAssignment();

        private void HandleMatchingSecondaryAction()
        {
            if (preparationOvertimeReminderPending) return;
            if (!CanSaveMatchingForLater)
            {
                LeaveFurnitureAssignmentFromSceneUi();
                return;
            }
            if (!TryFinalizeFurnitureMatching()) return;
            LeaveFurnitureAssignmentFromSceneUi();
            statusMessage = MatchingSavedForLaterMessage;
        }

        private void BeginTextMatching()
        {
            if (roomRoot != null)
            {
                roomRoot.gameObject.SetActive(false);
                Destroy(roomRoot.gameObject);
                roomRoot = null;
            }
            textMatchingAnchors.Clear();
            textMatchingAnchors.AddRange(RoomSpecCatalog.Anchors.Where(IsEligibleSelfChoiceAnchor));
            textMatchingOptions.Clear();
            textMatchingOptions.Add(UnassignedFurnitureLabel);
            string Name(AnchorDefinition anchor) => string.IsNullOrWhiteSpace(anchor.label) ? anchor.id : anchor.label;
            var totals = textMatchingAnchors.GroupBy(Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
            var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var anchor in textMatchingAnchors)
            {
                var label = Name(anchor);
                seen.TryGetValue(label, out var number);
                seen[label] = ++number;
                textMatchingOptions.Add(totals[label] > 1 ? $"{label} ({number})" : label);
            }
            textMatchingFeedback = string.Empty;
            textMatchingExpandedRow = -1;
            textMatchingOptionsScroll = Vector2.zero;
            foreach (var dropdown in textMatchingDropdowns)
            {
                dropdown.ClearOptions();
                dropdown.AddOptions(textMatchingOptions);
                dropdown.SetValueWithoutNotify(0);
            }
        }

        private void SetTextMatchingSelection(int row, int option)
        {
            if (!IsPreparedStudy || stage != ExperimentStage.SelfAuthoring || preparationOvertimeReminderPending ||
                row < 0 || row >= currentItems.Count || option < 0 || option > textMatchingAnchors.Count) return;

            var word = currentItems[row];
            textMatchingFeedback = string.Empty;
            if (option == 0)
            {
                if (!string.IsNullOrEmpty(word.anchorId)) ClearFurnitureAssignment(word);
                return;
            }

            var anchor = textMatchingAnchors[option - 1];
            var previous = GetAssignedSelfChoiceItem(anchor.id);
            if (previous == word) return;
            if (previous != null)
            {
                textMatchingFeedback = $"{textMatchingOptions[option]} is already matched to {previous.word}.";
                return;
            }

            AssignWordToFurniture(word, anchor);
        }

        private int GetTextMatchingSelection(MnemonicItemData item)
        {
            return textMatchingAnchors.FindIndex(anchor =>
                string.Equals(anchor.id, item.anchorId, StringComparison.OrdinalIgnoreCase)) + 1;
        }

        private void SetTextMatchingLayout(bool textOnly)
        {
            editableSceneUi.SetVisible("Assignment_RightPanel", !textOnly);
            editableSceneUi.SetVisible("Assignment_Summary", !textOnly);
            if (!textOnly) editableSceneUi.SetText("Assignment_Leave_Text", LeaveMatchingLabel);
            if (textMatchingRows != null && textMatchingRows.activeSelf != textOnly) textMatchingRows.SetActive(textOnly);

            var panel = editableSceneUi.Get<RectTransform>("Assignment_LeftPanel");
            if (panel == null || matchingPanelExpanded == textOnly) return;
            if (textOnly)
            {
                matchingPanelMin = panel.anchorMin;
                matchingPanelMax = panel.anchorMax;
                matchingOffsetMin = panel.offsetMin;
                matchingOffsetMax = panel.offsetMax;
                panel.anchorMin = new Vector2(0.18f, matchingPanelMin.y);
                panel.anchorMax = new Vector2(0.82f, matchingPanelMax.y);
                panel.offsetMin = new Vector2(0f, matchingOffsetMin.y);
                panel.offsetMax = new Vector2(0f, matchingOffsetMax.y);
                editableSceneUi.SetText("Assignment_Title", "Match words to furniture");
                editableSceneUi.SetText("Assignment_Intro", TextMatchingInstruction);
            }
            else
            {
                panel.anchorMin = matchingPanelMin;
                panel.anchorMax = matchingPanelMax;
                panel.offsetMin = matchingOffsetMin;
                panel.offsetMax = matchingOffsetMax;
                editableSceneUi.SetText("Assignment_Title", "Map Furniture And Words");
                editableSceneUi.SetText("Assignment_Intro", "Use WASD and right-drag to look, then click an actual furniture model. Choose one unused word in the right panel.");
            }
            matchingPanelExpanded = textOnly;
        }

        private void EnsureTextMatchingRows()
        {
            if (textMatchingRows != null) return;
            var summary = editableSceneUi.Get<Text>("Assignment_Summary");
            if (summary == null) return;
            textMatchingRows = new GameObject("TextMatchingRows", typeof(RectTransform), typeof(VerticalLayoutGroup));
            var parent = textMatchingRows.transform;
            parent.SetParent(summary.transform.parent, false);
            parent.SetSiblingIndex(summary.transform.GetSiblingIndex() + 1);
            var rows = textMatchingRows.GetComponent<VerticalLayoutGroup>();
            rows.spacing = 6f;
            rows.childControlWidth = true;
            rows.childControlHeight = true;
            rows.childForceExpandWidth = true;
            rows.childForceExpandHeight = false;

            for (var i = 0; i < RandomAdvancedWordCount; i++)
            {
                var row = new GameObject($"TextMatchingRow_{i + 1}", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
                row.transform.SetParent(parent, false);
                row.GetComponent<LayoutElement>().preferredHeight = 42f;
                var columns = row.GetComponent<HorizontalLayoutGroup>();
                columns.spacing = 12f;
                columns.childControlWidth = true;
                columns.childControlHeight = true;
                columns.childForceExpandWidth = false;
                columns.childForceExpandHeight = true;

                var word = Instantiate(summary, row.transform, false);
                word.name = $"TextMatchingWord_{i + 1}";
                word.gameObject.SetActive(true);
                word.alignment = TextAnchor.MiddleLeft;
                word.GetComponent<LayoutElement>().preferredHeight = 42f;
                word.GetComponent<LayoutElement>().minWidth = 130f;
                word.GetComponent<LayoutElement>().flexibleWidth = 1f;
                textMatchingWordLabels.Add(word);

                var dropObject = TextMatchingDropdown.Create();
                dropObject.name = $"TextMatchingFurniture_{i + 1}";
                dropObject.transform.SetParent(row.transform, false);
                var sizing = dropObject.AddComponent<LayoutElement>();
                sizing.minWidth = 175f;
                sizing.flexibleWidth = 1.4f;
                var dropdown = dropObject.GetComponent<Dropdown>();
                foreach (var label in dropObject.GetComponentsInChildren<Text>(true)) label.font = summary.font;
                StyleTextMatchingDropdown(dropdown, summary.font);
                dropdown.ClearOptions();
                dropdown.AddOptions(textMatchingOptions);
                var index = i;
                dropdown.onValueChanged.AddListener(option =>
                {
                    SetTextMatchingSelection(index, option);
                    dropdown.SetValueWithoutNotify(GetTextMatchingSelection(currentItems[index]));
                });
                textMatchingDropdowns.Add(dropdown);
            }
        }

        private static void StyleTextMatchingDropdown(Dropdown dropdown, Font font)
        {
            dropdown.captionText.fontSize = 17;
            dropdown.itemText.fontSize = 17;
            dropdown.itemText.verticalOverflow = VerticalWrapMode.Overflow;
            var optionRow = (RectTransform)dropdown.itemText.transform.parent;
            optionRow.sizeDelta = new Vector2(optionRow.sizeDelta.x, 28f);
            dropdown.template.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 196f);
            optionRow.GetComponent<Toggle>().graphic.gameObject.SetActive(false);

            var scroll = dropdown.template.GetComponent<ScrollRect>();
            scroll.scrollSensitivity = 28f;
            scroll.verticalScrollbarSpacing = 0f;
            var scrollbar = scroll.verticalScrollbar;
            scrollbar.GetComponent<Image>().color = new Color32(222, 227, 229, 255);
            scrollbar.targetGraphic.color = new Color32(32, 104, 112, 255);

            var arrow = dropdown.transform.Find("Arrow");
            arrow.GetComponent<Image>().enabled = false;
            var arrowText = new GameObject("Chevron", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            arrowText.transform.SetParent(arrow, false);
            arrowText.rectTransform.anchorMin = Vector2.zero;
            arrowText.rectTransform.anchorMax = Vector2.one;
            arrowText.rectTransform.sizeDelta = Vector2.zero;
            arrowText.font = font;
            arrowText.fontSize = 17;
            arrowText.alignment = TextAnchor.MiddleCenter;
            arrowText.text = "▾";
            arrowText.color = dropdown.captionText.color;
            arrowText.raycastTarget = false;
        }

        private void RefreshTextMatching()
        {
            EnsureTextMatchingRows();
            for (var i = 0; i < textMatchingDropdowns.Count; i++)
            {
                var dropdown = textMatchingDropdowns[i];
                var item = currentItems[i];
                textMatchingWordLabels[i].text = $"{item.word} / {item.meaning}";
                dropdown.SetValueWithoutNotify(GetTextMatchingSelection(item));
                dropdown.interactable = !preparationOvertimeReminderPending;
                if (preparationOvertimeReminderPending) dropdown.Hide();
            }

            editableSceneUi.SetText("Assignment_Count", $"Matched {CountSelfChoiceAssignments()} / {currentItems.Count}");
            editableSceneUi.SetText("Assignment_Timer", ExposureTimerText(furnitureAssignmentExposureTiming, selfChoiceStartTime));
            RefreshSceneUiStudyMovementChoice();
            editableSceneUi.SetInteractable("Assignment_EnterStudy", CanEnterStudyAfterAssignment());
            editableSceneUi.SetText("Assignment_EnterLabel", "Finish Matching and Enter VR");
            editableSceneUi.SetText("Assignment_Leave_Text", CanSaveMatchingForLater ? SaveMatchingForLaterLabel : LeaveMatchingLabel);
            editableSceneUi.SetText("Assignment_Status", string.IsNullOrEmpty(matchingSaveError) ? textMatchingFeedback : matchingSaveError);
        }

        private void DrawTextMatching()
        {
            var width = Mathf.Min(740f, Screen.width - 36f);
            var rect = new Rect((Screen.width - width) * 0.5f, ContentTop, width, ContentHeight);
            GUI.Box(rect, GUIContent.none, panelStyle);
            RegisterGuiRect(rect);
            GUILayout.BeginArea(rect);
            authoringScroll = GUILayout.BeginScrollView(authoringScroll);
            GUILayout.Label("Match words to furniture", titleStyle);
            GUILayout.Label(TextMatchingInstruction, mutedStyle);
            GUILayout.Label($"Matched {CountSelfChoiceAssignments()} / {currentItems.Count}", labelStyle);
            GUILayout.Label(ExposureTimerText(furnitureAssignmentExposureTiming, selfChoiceStartTime), labelStyle);
            for (var row = 0; row < currentItems.Count; row++)
            {
                var item = currentItems[row];
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{item.word} / {item.meaning}", labelStyle, GUILayout.Width(width * 0.4f));
                if (GUILayout.Button(textMatchingOptions[GetTextMatchingSelection(item)], buttonStyle))
                {
                    textMatchingExpandedRow = row == textMatchingExpandedRow ? -1 : row;
                    textMatchingOptionsScroll = Vector2.zero;
                }
                GUILayout.EndHorizontal();
                if (textMatchingExpandedRow != row) continue;
                textMatchingOptionsScroll = GUILayout.BeginScrollView(textMatchingOptionsScroll, GUILayout.MaxHeight(196f));
                for (var option = 0; option < textMatchingOptions.Count; option++)
                {
                    if (GUILayout.Button(textMatchingOptions[option], buttonStyle))
                    {
                        SetTextMatchingSelection(row, option);
                        textMatchingExpandedRow = -1;
                    }
                }
                GUILayout.EndScrollView();
            }
            if (!string.IsNullOrEmpty(textMatchingFeedback)) GUILayout.Label(textMatchingFeedback, mutedStyle);
            DrawStudyEntryButton();
            if (GUILayout.Button(CanSaveMatchingForLater ? SaveMatchingForLaterLabel : LeaveMatchingLabel, buttonStyle))
                HandleMatchingSecondaryAction();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
