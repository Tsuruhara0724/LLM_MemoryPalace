# Participant Stories: English Inflections and Spanish Annotations

[中文](PARTICIPANT_STORY_ENGLISH.md) | English

Current workflow: [IM-1.0 independent per-word stories](ISOLATED_MNEMONICS.md).

## Workflow

1. Write one independent English story in each target word's input box: 10–20 English words total, 1–2 sentences.
2. Each box validates its own target and length. There is no sentence splitting or manual target classification.
3. The preview adds Spanish after the first matching English form, for example `forgot (olvidar)`. It preserves inflections such as `forgot` and `children` and never overwrites the input.
4. Continue to furniture assignment once all entries are ready. The complete annotated per-word story, including its second sentence, is used for VR, subtitles and narration. Spanish labels use the existing Spanish language spans.

The LLM condition uses the same English-first annotation path; it generates one story per word without participant candidate selection. Repeated preview/finalization does not duplicate annotations.

## Recognition and limits

- Supports regular and irregular verb forms in the offline table, including `walked/walking`, `carried`, `forgot/forgotten/forgetting`, and `ran/running`.
- Supports listed regular / irregular plurals and comparative / superlative forms, such as `birds`, `children`, `people`, and `better/best`.
- Matches word boundaries: `art` does not match inside `cart`. It does not guess through fuzzy spelling or stem truncation. `hungry` is not treated as `hunger`, nor `helpful` as `help`.
- This is not full semantic analysis. Homographs and part-of-speech ambiguity need manual review; the system does not determine whether the story uses the correct meaning.
- Unlisted forms retain exact-lemma matching. Rare variants are not guessed. Multiword meanings such as `look after` currently use exact phrase matching. The infinitive marker `to` in `to forget` may be omitted.
- Spanish input is not an additional recognition channel. `olvidar` is not accepted as the English `forget`.

## Text, exports, and compatibility

`orderedItems[].originalStory` preserves each exact English draft, including whitespace. `originalParticipantStory` joins participant drafts; `storySegment` contains the complete annotated per-word story. `fullStory` joins these learning stories with blank lines for legacy readers and delayed review. The mode is `isolated_mnemonic`; the annotation format remains `english-span-es-v1`. New fields survive VR packaging and JSON export. Old packages remain readable without being rewritten. Quest requires an APK containing the new code.

## Offline data and rebuilding

The table uses the [AGID format and notices](https://wordlist.aspell.net/agid-readme/) and a pinned [source snapshot](https://raw.githubusercontent.com/chadsowald/agid-irony-parser/6814807058dee1b9694dac547f768cd7428474c2/AgidIronyParser.Tests/infl.txt). Conversion retains lowercase entries with recognized parts of speech, excludes question-marked forms and rare / speculative forms at level >= 2, merges by lemma, and compresses a UTF-8 table. No third-party parser code was copied.

- `Assets/Resources/EnglishInflections.bytes`: a derived table of 39,738 lemmas, compressed to 276,879 bytes. It decompresses on first use and caches matchers only for meanings actually used.
- `Assets/Resources/EnglishInflectionsNotice.txt`: full upstream notices and snapshot provenance.
- `Tools/Build-EnglishInflections.ps1`: mechanical conversion with source SHA256 verification.

To rebuild, save the pinned snapshot as `.utmp/agid-source/infl.txt` and the official notice page as `.utmp/agid-source/readme.html`, then run `./Tools/Build-EnglishInflections.ps1` from the project directory. Runtime matching needs no Python, additional server, or network connection.

## Checks

Outside Play Mode, run **Tools > Memory Palace > Check Participant Story English**. It checks regular / irregular forms, false-positive protection, first-occurrence annotation, original-text preservation, per-word input validation, stable word order, JSON round trips, older formats, VR packages, and narration parsing. It makes no network requests, plays no audio, and initializes no XR. Engineering checks do not establish learning effectiveness.

Historical annotation validation: the original isolated Unity fixture passed **109 checks**, and runtime compilation passed. The original feature log is in the ignored `.utmp/participant-story-english-final.log`. Review of the existing Azure mixed-language SSML wrapper confirmed that it matches Spanish target tokens independently of annotation direction, so no service change was needed for `English (Spanish)`. No live speech request or Quest hardware test was performed.
