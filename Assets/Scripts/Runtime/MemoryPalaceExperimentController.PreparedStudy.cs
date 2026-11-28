using System.Collections.Generic;
using UnityEngine;

namespace MemPalaceLLM
{
    public sealed partial class MemoryPalaceExperimentController
    {
        private static readonly ExperimentCondition[] PreparedStudyConditions =
        {
            ExperimentCondition.StudyA,
            ExperimentCondition.StudyB,
            ExperimentCondition.StudyC
        };

        [SerializeField, Tooltip("Use marked development assets. Disable when StudyMaterials/Formal is ready.")]
        private bool useTestStudyMaterials = true;

        private StudyMaterialCatalog studyMaterials;
        private string studySetupError;
        private string matchingSaveError;

        private bool IsPreparedStudy => condition == ExperimentCondition.StudyA ||
                                        condition == ExperimentCondition.StudyB ||
                                        condition == ExperimentCondition.StudyC;

        private string StudyMaterialNotice => useTestStudyMaterials
            ? "TEST MATERIALS · development only"
            : "Formal local study materials";

        private static string GetPreparedStudyGroup(ExperimentCondition group)
        {
            return group switch
            {
                ExperimentCondition.StudyA => "A",
                ExperimentCondition.StudyB => "B",
                ExperimentCondition.StudyC => "C",
                _ => string.Empty
            };
        }

        private void OpenPreparedStudyBuilder()
        {
            ResetGridRoomBuilderDraft();
            OpenRoomBuilder();
            StartRoomExposure("self_room_building");
            statusMessage = "Create your familiar room within 10 minutes. Overtime is recorded; press Done when ready for Matching.";
            LogInteraction("self_room_creation_started", string.Empty, string.Empty, statusMessage);
        }

        private void BeginPreparedStudyMatching()
        {
            var words = activeWordSet.words;
            currentItems = new List<MnemonicItemData>(words.Count);
            var stories = new List<string>(words.Count);
            for (var i = 0; i < words.Count; i++)
            {
                var word = words[i];
                var material = studyMaterials[word.word];
                currentItems.Add(new MnemonicItemData
                {
                    word = word.word,
                    meaning = word.meaning,
                    mnemonic = material.story,
                    mnemonicSource = "predefined_local",
                    mnemonicMode = "PREDEFINED_WORD_STORY",
                    storyAudioResourcePath = material.storyAudioResourcePath,
                    associationPrompt = $"{word.meaning} ({word.word})",
                    imageCuePath = WordImageCatalog.BuildResourcePath(word.word),
                    objectShape = "quad",
                    colorHex = PickColor(i)
                });
                stories.Add(material.story);
            }

            currentStory = new StorySessionData
            {
                fullStory = string.Join("\n\n", stories),
                storySource = "predefined_local",
                contentMode = "independent_word_stories",
                storyTextFormatVersion = studyMaterials.Version
            };
            matchingSaveError = string.Empty;
            BeginFurnitureAssignmentFlow();
        }
    }
}
