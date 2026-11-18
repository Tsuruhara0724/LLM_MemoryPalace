using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace MemPalaceLLM
{
    /// <summary>Shared contract for participant and generated per-word English stories.</summary>
    public static class IsolatedMnemonicStories
    {
        public const string ContentMode = "isolated_mnemonic";
        public const string PromptVersion = "IM-1.0";
        public const int MinWords = 10;
        public const int MaxWords = 20;

        // Count English tokens before the application adds the Spanish annotation.
        public static int CountWords(string text) => Regex.Matches(text ?? string.Empty,
            @"[\p{L}\p{N}]+(?:['’\-][\p{L}\p{N}]+)*").Count;

        public static bool Validate(string text, WordEntry target, out string error)
        {
            error = string.Empty;
            if (target == null || string.IsNullOrWhiteSpace(target.word) || string.IsNullOrWhiteSpace(target.meaning))
                error = "The target word and English meaning are required.";
            else if (string.IsNullOrWhiteSpace(text))
                error = "Write an independent English story for this word.";
            else if (CountWords(text) < MinWords || CountWords(text) > MaxWords)
                error = $"Use 10–20 English words in total (currently {CountWords(text)}).";
            else if (!Regex.IsMatch(text.Trim(), @"[.!?][\""'”’]?$"))
                error = "Finish the story with a period, question mark or exclamation mark.";
            else if (Regex.Matches(text.Trim(), @"[.!?]+(?:[\""'”’])?(?=\s|$)").Count is < 1 or > 2)
                error = "Use one or two complete sentences.";
            else if (text.Contains("(") || text.Contains(")"))
                error = "Write English only; Spanish parentheses are added automatically for learning.";
            else if (!ParticipantStoryEnglish.TryFindTarget(text, target.meaning, out _, out _))
                error = $"Include '{target.meaning}' or a recognized English inflection.";
            else if (Regex.IsMatch(text.Trim(), @"^(?:then\b|after that\b|meanwhile\b|finally\b|as before\b|the same\b)", RegexOptions.IgnoreCase))
                error = "Start a self-contained scene without referring to a previous story.";
            return error.Length == 0;
        }

        public static bool TryBuild(IReadOnlyList<WordEntry> words, IReadOnlyList<string> texts,
            bool participant, string model, out StorySessionData story, out string error)
        {
            story = null;
            error = string.Empty;
            if (words == null || words.Count == 0 || texts == null || texts.Count != words.Count)
            {
                error = "Provide exactly one independent story per target word.";
                return false;
            }
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var errors = new List<string>();
            for (var i = 0; i < words.Count; i++)
            {
                if (!Validate(texts[i], words[i], out var issue))
                    errors.Add($"Item {i + 1} ({words[i]?.word}): {issue}");
                if (words[i] != null && !seen.Add(words[i].word ?? string.Empty))
                    errors.Add("Duplicate target: " + words[i].word);
            }
            if (errors.Count > 0)
            {
                error = string.Join("\n", errors);
                return false;
            }
            var studyTexts = new List<string>();
            var originals = new List<string>();
            story = new StorySessionData
            {
                contentMode = ContentMode,
                promptVersion = participant ? string.Empty : PromptVersion,
                storyTextFormatVersion = ParticipantStoryEnglish.StudyTextVersion,
                storySource = participant ? "participant_written_story" : "ollama_isolated_mnemonics",
                storyProvider = participant ? "Participant" : "Ollama",
                storyModel = participant ? "none" : model,
                generatedAtUtc = DateTime.UtcNow.ToString("o")
            };
            for (var i = 0; i < words.Count; i++)
            {
                var word = words[i];
                var studyText = ParticipantStoryEnglish.AnnotateFirst(texts[i].Trim(), word);
                originals.Add(texts[i]);
                studyTexts.Add(studyText);
                story.orderedItems.Add(new WordImageItemData
                {
                    word = word.word, meaning = word.meaning, storyOrder = i + 1,
                    originalStory = texts[i], storySegment = studyText,
                    imageResourcePath = WordImageCatalog.BuildResourcePath(word.word)
                });
            }
            // Retain fullStory for old package readers and the delayed test. Boundaries are paragraphs.
            story.fullStory = string.Join("\n\n", studyTexts);
            story.originalParticipantStory = participant ? string.Join("\n\n", originals) : null;
            return true;
        }
    }
}
