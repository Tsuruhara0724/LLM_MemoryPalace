using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace MemPalaceLLM.Editor
{
    // Offline contract checks: these do not establish mnemonic efficacy.
    public static class MnemonicStoryPromptChecks
    {
        private static int checks;
        [Serializable] private sealed class Item { public string word; public string storySegment; }
        [Serializable] private sealed class Envelope { public string fullStory; public Item[] items; }

        [MenuItem("Tools/Memory Palace/Check Story Prompt Compatibility")]
        public static void Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Run outside Play Mode.");
            checks = 0;
            var words = new List<WordEntry>
            {
                new WordEntry { word = "pájaro", meaning = "bird" },
                new WordEntry { word = "olvidar", meaning = "forget" }
            };
            const string bird = "A tiny bird lands on your head and loudly steals your breakfast.";
            const string forget = "You forgot your umbrella. Cold rain soaks your hair on the walk home.";
            var source = new Envelope { items = new[] {
                new Item { word = "olvidar", storySegment = forget },
                new Item { word = "pájaro", storySegment = bird }
            }};
            var story = Parse(JsonUtility.ToJson(source), words);
            Expect(story.orderedItems[0].word == "pájaro" && story.orderedItems[1].word == "olvidar", "Supplied order survives reversed JSON item order.");
            Expect(story.orderedItems[0].storySegment == bird.Replace("bird", "bird (pájaro)"), "English-first bird annotation is added locally.");
            Expect(story.orderedItems[1].storySegment == forget.Replace("forgot", "forgot (olvidar)"), "Inflected English and BOTH sentences survive.");
            Expect(story.orderedItems[1].originalStory == forget, "Raw generated English is retained.");
            Expect(story.fullStory == story.orderedItems[0].storySegment + "\n\n" + story.orderedItems[1].storySegment, "Aggregate is derived from whole per-word paragraphs.");
            Expect(story.contentMode == "isolated_mnemonic" && story.promptVersion == "IM-1.0", "New material has explicit provenance.");
            Expect(story.storyTextFormatVersion == ParticipantStoryEnglish.StudyTextVersion, "Both conditions share the English-first format.");
            Expect(string.IsNullOrEmpty(story.orderedItems[0].anchorId), "Generation does not assign furniture.");

            source.fullStory = "A conflicting continuous story must never replace these individual items.";
            Expect(Parse(JsonUtility.ToJson(source), words).fullStory == story.fullStory, "Generated fullStory is not trusted as the content source.");
            Reject("{\"fullStory\":\"A legacy paragraph without explicit per-word segments.\"}", words, "Fresh generation requires explicit items.");
            Reject(JsonUtility.ToJson(new Envelope { items = new[] { source.items[0] } }), words, "Missing targets fail.");
            Reject(JsonUtility.ToJson(new Envelope { items = new[] { source.items[0], source.items[0] } }), words, "Duplicates fail.");
            Reject(JsonUtility.ToJson(new Envelope { items = new[] { source.items[0], new Item { word = "unknown", storySegment = bird } } }), words, "Unknown targets fail.");
            Reject("{not json", words, "Malformed JSON fails without fallback prose.");

            Expect(!IsolatedMnemonicStories.Validate("A bird flies.", words[0], out _), "Under-length input fails.");
            Expect(IsolatedMnemonicStories.Validate("A bird taps loudly on your window until you wake.", words[0], out _), "Exactly ten words pass.");
            Expect(IsolatedMnemonicStories.Validate("A bird taps loudly on your window until you wake and open your eyes to see its bright yellow feathers.", words[0], out _), "Exactly twenty words pass.");
            Expect(!IsolatedMnemonicStories.Validate("A bird taps loudly on your window until you wake and open your eyes to see its very bright yellow feathers.", words[0], out _), "Twenty-one words fail.");
            Expect(!IsolatedMnemonicStories.Validate("A bird sings loudly. You wake up. Your breakfast falls down.", words[0], out _), "Three sentences fail.");
            Expect(!IsolatedMnemonicStories.Validate("Then a bird lands on your head and steals your breakfast.", words[0], out _), "Cross-story continuation fails.");
            Expect(!IsolatedMnemonicStories.Validate("A tiny bird (pájaro) lands on your head and steals breakfast.", words[0], out _), "The input is English without hand-inserted Spanish labels.");
            Expect(!IsolatedMnemonicStories.Validate("Your hunger grows while a loud noise echoes through the empty kitchen.", words[0], out _), "Wrong target fails.");
            Expect(!IsolatedMnemonicStories.Validate("A tiny bird lands on your head and steals your breakfast", words[0], out _), "Unfinished sentences fail.");

            var broken = new Envelope { items = new[] {
                new Item { word = "pájaro", storySegment = bird },
                new Item { word = "olvidar", storySegment = "You forgot it." }
            }};
            var repaired = new Envelope { items = new[] {
                new Item { word = "olvidar", storySegment = forget },
                new Item { word = "pájaro", storySegment = "A yellow bird beats its wings and splashes water onto your face." }
            }};
            var merged = (string)Method("PreserveValidIsolatedItems").Invoke(null, new object[] { JsonUtility.ToJson(broken), JsonUtility.ToJson(repaired), words });
            Expect(Parse(merged, words).orderedItems[0].originalStory == bird, "Repair cannot overwrite an already valid item.");
            Expect(Parse(merged, words).orderedItems[1].originalStory == forget, "Invalid item receives the repaired scene.");

            var partialRepair = JsonUtility.ToJson(new Envelope { items = new[] { new Item { word = "olvidar", storySegment = forget } } });
            merged = (string)Method("PreserveValidIsolatedItems").Invoke(null, new object[] { JsonUtility.ToJson(broken), partialRepair, words });
            Expect(Parse(merged, words).orderedItems[0].originalStory == bird && Parse(merged, words).orderedItems[1].originalStory == forget,
                "A repair containing only the failed item merges with untouched valid stories.");
            var repairPrompt = (string)Method("BuildStoryRepairPrompt").Invoke(null,
                new object[] { words, "{}", JsonUtility.ToJson(broken), "Invalid second item" });
            Expect(repairPrompt.Contains("Exactly 1 items") && repairPrompt.Contains("actual word count=3") &&
                repairPrompt.Contains("required English='forget'") && !repairPrompt.Contains(bird),
                "Repair targets only failed stories, supplying exact lexical and word-count diagnostics.");
            const string longBird = "A bird taps loudly on your window until you wake and open your eyes to see its very bright yellow feathers.";
            var tooLong = JsonUtility.ToJson(new Envelope { items = new[] {
                new Item { word = "pájaro", storySegment = longBird }, new Item { word = "olvidar", storySegment = forget } } });
            repairPrompt = (string)Method("BuildStoryRepairPrompt").Invoke(null, new object[] { words, "{}", tooLong, "Too long" });
            Expect(repairPrompt.Contains("actual word count=21") && repairPrompt.Contains("rewrite target=12–14") && !repairPrompt.Contains(forget),
                "Overlong repair includes actual word count and excludes the valid original story.");
            repairPrompt = (string)Method("BuildStoryRepairPrompt").Invoke(null, new object[] { words, "{}", "{bad json", "Malformed JSON" });
            Expect(repairPrompt.Contains("Exactly 2 items") && repairPrompt.Contains("Malformed JSON"),
                "Malformed responses retain complete structural repair coverage.");

            var plan = (string)Method("BuildCausalStoryPlanPrompt").Invoke(null, new object[] { words });
            var writer = (string)Method("BuildStoryPrompt").Invoke(null, new object[] { words, "{}" });
            Expect(plan.Contains("IM-1.0") && writer.Contains("IM-1.0") && writer.Contains("10–20"), "Runtime stages use the isolated contract.");
            Expect(!writer.Contains("one continuous paragraph") && writer.Contains("NO SPATIAL BINDING"), "Continuity is removed while spatial assignment remains separate.");
            Expect(writer.Contains("12–14") && IsolatedMnemonicStories.MaxWords == 20,
                "Generation has a shorter internal target while the shared twenty-word hard limit is unchanged.");
            Debug.Log("ISOLATED MNEMONIC CHECK PASSED: " + checks + "; offline, no LLM/TTS calls.");
        }

        private static StorySessionData Parse(string json, List<WordEntry> words)
        {
            var args = new object[] { json, words, "offline-check", null, null };
            Expect((bool)Method("TryParseAndBuildStoryResponse").Invoke(null, args), "Valid per-word response parses: " + args[4]);
            return (StorySessionData)args[3];
        }
        private static void Reject(string json, List<WordEntry> words, string message)
        {
            var args = new object[] { json, words, "offline-check", null, null };
            Expect(!(bool)Method("TryParseAndBuildStoryResponse").Invoke(null, args) && !string.IsNullOrEmpty((string)args[4]), message);
        }
        private static MethodInfo Method(string name) => typeof(OllamaLlmService).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Missing runtime method: " + name);
        private static void Expect(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            checks++;
        }
        public static void RunBatch()
        {
            try { Run(); EditorApplication.Exit(0); }
            catch (Exception ex) { Debug.LogException(ex); EditorApplication.Exit(1); }
        }
    }
}
