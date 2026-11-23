using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace MemPalaceLLM.Editor
{
    public static class ParticipantStoryEnglishChecks
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int checks;

        [MenuItem("Tools/Memory Palace/Check Participant Story English")]
        public static void Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Run these isolated checks outside Play Mode.");
            checks = 0;
            Expect(Resources.Load<TextAsset>("EnglishInflections") != null, "Offline inflection data is bundled.");
            Expect(Resources.Load<TextAsset>("EnglishInflectionsNotice") != null, "Upstream copyright notices are bundled.");
            Forms("walk", "walk walks walked walking");
            Forms("carry", "carry carries carried carrying");
            Forms("try", "try tries tried trying");
            Forms("stop", "stop stops stopped stopping");
            Forms("hug", "hug hugs hugged hugging");
            Forms("glue", "glue glues glued gluing glueing");
            Forms("forget", "forget forgets forgot forgotten forgetting");
            Forms("run", "run runs ran running");
            Forms("write", "write writes wrote written writing");
            Forms("take", "take takes took taken taking");
            Forms("bird", "bird birds");
            Forms("box", "box boxes");
            Forms("baby", "baby babies");
            Forms("child", "child children");
            Forms("person", "person people persons");
            Forms("foot", "foot feet");
            Forms("mouse", "mouse mice");
            Forms("good", "good better best");
            Forms("bad", "bad worse worst");
            Forms("happy", "happy happier happiest");
            Forms("big", "big bigger biggest");
            foreach (var pair in new[] { ("noise", "noisy"), ("hunger", "hungry"), ("help", "helpful"),
                ("forget", "forgetful"), ("forget", "unforgotten"), ("art", "cart"), ("bird", "blackbird"),
                ("run", "runway"), ("forget", "olvidar"), ("can", "can't"), ("help", "helper") })
                Expect(!ParticipantStoryEnglish.TryFindTarget(pair.Item2, pair.Item1, out _, out _), "No broad stemming/substring/Spanish match: " + pair);
            Expect(ParticipantStoryEnglish.TryFindTarget("I forgot it.", "to forget", out _, out _), "Infinitive gloss prefixes are supported.");
            Expect(ParticipantStoryEnglish.TryFindTarget("Look after the bag.", "look after", out _, out _), "Exact multiword meanings still work.");
            Expect(!ParticipantStoryEnglish.TryFindTarget("Looked after the bag.", "look after", out _, out _), "Uncertain phrase inflections are not guessed.");
            Expect(!ParticipantStoryEnglish.TryFindTarget(null, "forget", out _, out _), "Empty input is safe.");

            var forget = new WordEntry { word = "olvidar", meaning = "forget" };
            var bird = new WordEntry { word = "pájaro", meaning = "bird" };
            const string repeated = "I FORGOT the date, then forgot the address.";
            var annotated = ParticipantStoryEnglish.AnnotateFirst(repeated, forget);
            Expect(annotated == "I FORGOT (olvidar) the date, then forgot the address.", "Annotate the first actual surface form, preserving case and other occurrences.");
            Expect(ParticipantStoryEnglish.AnnotateFirst(annotated, forget) == annotated, "Annotation is idempotent.");
            Expect(ParticipantStoryEnglish.AnnotateFirst("I forgot (OLVIDAR) it.", forget) == "I forgot (OLVIDAR) it.", "Existing case-insensitive Spanish labels are not duplicated.");
            Expect(ParticipantStoryEnglish.AnnotateFirst("He said 'forgot'.", forget) == "He said 'forgot (olvidar)'.", "Quoted English words remain matchable.");
            Expect(ParticipantStoryEnglish.AnnotateFirst("A child's toy.", new WordEntry { word = "niño", meaning = "child" }) == "A child's (niño) toy.", "A possessive suffix stays with the matched surface form.");
            CheckControllerAndPackage(forget, bird);
            Debug.Log("PARTICIPANT STORY ENGLISH CHECK PASSED: " + checks + "; offline EditMode only, no network/TTS/XR calls.");
        }

        private static void CheckControllerAndPackage(WordEntry forget, WordEntry bird)
        {
            var root = new GameObject("Participant story check") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var controller = root.AddComponent<MemoryPalaceExperimentController>();
                var words = new List<WordEntry> { bird, forget };
                const string birdText = "  A tiny bird lands on your head and loudly steals your breakfast.  ";
                const string forgetText = "You forgot your umbrella.\nCold rain soaks your hair on the walk home.";
                Set(controller, "activeWordSet", new WordSetDefinition { words = words });
                Call(controller, "EnsureParticipantWordStoryShape");
                Expect(!(bool)Call(controller, "AreParticipantStorySegmentsComplete"), "Empty per-word boxes block continue.");
                Call(controller, "SetParticipantWordStory", 1, forgetText);
                Expect(!(bool)Call(controller, "AreParticipantStorySegmentsComplete"), "A missing word's story blocks continue.");
                Call(controller, "SetParticipantWordStory", 0, birdText);
                var arguments = new object[] { null, null, null };
                Expect((bool)Call(controller, "TryBuildParticipantStorySegments", arguments), "Per-word entries validate without sentence splitting.");
                var order = (List<int>)arguments[0];
                var drafts = (List<string>)Get(controller, "participantWordStories");
                Expect(order.Count == 2 && order[0] == 0 && order[1] == 1, "Input order is stable even when second word was written first.");
                Expect((string)Call(controller, "BuildParticipantStorySegmentForWord", 1) == forgetText, "Both sentences remain in the same target's draft.");
                Expect(IsolatedMnemonicStories.TryBuild(words, drafts, true, "none", out var story, out var error), "Participant study text builds: " + error);
                Expect(story.fullStory == "A tiny bird (pájaro) lands on your head and loudly steals your breakfast.\n\nYou forgot (olvidar) your umbrella.\nCold rain soaks your hair on the walk home.", "English-first study paragraphs preserve both sentences and target association.");
                Expect(drafts[0] == birdText && drafts[1] == forgetText, "Author input is never overwritten by annotations.");
                Expect(story.originalParticipantStory == birdText + "\n\n" + forgetText, "Raw aggregate retains original whitespace.");
                Expect(story.orderedItems[0].originalStory == birdText && story.orderedItems[1].originalStory == forgetText, "Exact raw per-word boundaries survive export.");
                var restored = JsonUtility.FromJson<StorySessionData>(JsonUtility.ToJson(story));
                Expect(restored.contentMode == "isolated_mnemonic" && restored.storyTextFormatVersion == story.storyTextFormatVersion && restored.orderedItems[1].originalStory == forgetText, "JSON retains new mode, raw inputs and English annotation format.");
                var legacy = JsonUtility.FromJson<StorySessionData>("{\"fullStory\":\"Legacy English story.\",\"storySource\":\"participant_written_story\"}");
                Expect(legacy.fullStory == "Legacy English story." && string.IsNullOrEmpty(legacy.contentMode), "Old packages without new fields are still readable.");
                Set(controller, "currentStory", story);
                var items = story.orderedItems.ConvertAll(item => new MnemonicItemData { word = item.word, meaning = item.meaning, mnemonic = item.storySegment });
                var package = (StorySessionData)Call(controller, "BuildVRSessionPackageStory", items);
                Expect(package.fullStory == story.fullStory && package.originalParticipantStory == story.originalParticipantStory && package.contentMode == story.contentMode, "VR package retains material and mode.");
                Expect(package.orderedItems[0].originalStory == birdText && package.orderedItems[1].originalStory == forgetText, "VR package retains per-word original input.");
                Expect(package.orderedItems[1].storySegment == items[1].mnemonic, "VR package keeps both sentences of the annotated story.");
                Expect((string)Call(controller, "ResolveVoiceStorySegment", items[1]) == items[1].mnemonic, "Narration and subtitles receive the complete English (Spanish) text.");
                Expect(IsolatedMnemonicStories.TryBuild(words, drafts, false, "test-model", out var generated, out error), "Generated material uses the same builder.");
                Expect(generated.fullStory == story.fullStory && generated.promptVersion == "IM-1.0", "Same English input produces identical learning material in both conditions.");
                Call(controller, "SetParticipantWordStory", 0, "Birds fly.");
                Expect(!(bool)Call(controller, "AreParticipantStorySegmentsComplete"), "Editing a valid story to an invalid length relocks continue immediately.");
                Expect(drafts[1] == forgetText, "Editing one word never changes another draft.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void Forms(string lemma, string forms)
        {
            foreach (var form in forms.Split(' '))
            {
                var text = "Here: " + form + ".";
                Expect(ParticipantStoryEnglish.TryFindTarget(text, lemma, out var start, out var length) &&
                    text.Substring(start, length) == form, "Known English inflection: " + lemma + " -> " + form);
            }
        }
        private static object Get(object target, string name) => target.GetType().GetField(name, PrivateInstance).GetValue(target);
        private static void Set(object target, string name, object value) => target.GetType().GetField(name, PrivateInstance).SetValue(target, value);
        private static object Call(object target, string name, params object[] arguments) => target.GetType().GetMethod(name, PrivateInstance).Invoke(target, arguments);
        private static void Expect(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            checks++;
        }
        public static void RunBatch()
        {
            try { Run(); EditorApplication.Exit(0); }
            catch (Exception exception) { Debug.LogException(exception); EditorApplication.Exit(1); }
        }
    }
}
