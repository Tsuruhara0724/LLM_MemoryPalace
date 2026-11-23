# Independent per-word stories — IM-1.0

Updated 2026-11-16. Applies to this `MemPalaceLLM` Unity checkout. The room-source × story-source condition IDs, furniture assignment and learning route remain the same. Timing and unavailable assessments at the VR limit are described below.

## Participant workflow

- **Self story:** one English input box per screened word, in screened-word order. Each story contains **10–20 English words total and 1–2 sentences**. Use the English target or a recognized grammatical inflection. Every story should make sense by itself. There is no whole-story input, sentence-splitting operation or sentence-to-word classification.
- **LLM story:** one set of independent per-word stories is generated and validated, then displayed in a read-only review page for **10 minutes** before furniture assignment. There are no participant candidate choices. Generation waiting does not count toward reading exposure. Network or validation failure stays on the generation page with retry/cancel/back controls.
- Both sources use the same learning format: **English (Spanish)**. For example, `You forgot your umbrella. Cold rain soaks your hair on the walk home.` becomes `You forgot (olvidar) your umbrella. Cold rain soaks your hair on the walk home.` The inserted Spanish label does not count toward the English word budget.
- Complete per-word stories, including their second sentence, reach the VR card, subtitle and narration. The existing Azure SSML language spans pronounce formal Spanish targets in `es-ES` inside English narration. Prepared Spanish word clips and their local-only behavior are unchanged.
- The generic floating instruction card is suppressed on story-writing and generation pages because those pages provide their own instructions and readiness feedback.

## Matched preparation exposure

**Temporary pilot setting (2026-11-20):** `Skip Room Exploration` is enabled by default on the experiment controller. Both room conditions currently skip the following two-minute PC exploration and enter screening directly; Self-room building is unchanged. Uncheck the Inspector toggle to restore exploration. Skips are logged, `roomExposureTiming` is absent, and `roomBuildingExposureTiming` / total room duration retain actual building time.

Room preparation (updated 2026-11-20): Self room has a **600-second soft building limit**, followed by **120 seconds of PC first-person free exploration**. Valid building may finish early. At 600 seconds a one-time modal reminder appears; it never saves or advances automatically, and overtime continues until explicit completion. Example room skips building and uses the same **120-second exploration**. Exploration cannot end early and automatically enters the pre-test on the first update at/after 120 seconds; no participant extension or Continue button is available. Both paths reuse `RoomFamiliarization`, desktop movement and the same timer. Standalone editing remains untimed.

Participant story writing and LLM story reading each require 600 seconds in normal timing mode. Early completion cannot skip the remaining time. At the deadline a ready story phase advances automatically; unfinished writing stays editable until explicit completion. No missing stories are silently filled in.

Furniture matching has a **three-minute soft limit**, with no minimum. If matching is incomplete at 180 seconds, a one-time modal reminder appears; acknowledging it permits continued manual matching and overtime is recorded. Existing choices are retained; missing choices are never auto-filled and incomplete matching never auto-enters VR. Matching timing freezes on explicit valid submission, excluding subsequent voice preparation. `furnitureAssignmentExposureTiming` in JSON/Quest packages and six `matching_*` CSV columns retain target/actual/overtime, incomplete-at-deadline, deviation (`matching_overtime`) and completion. The reminder applies even when story/VR timing is bypassed for testing.

VR learning begins when the participant presses **Start learning**, has a ten-minute minimum, and stops at **twelve minutes** at the latest. Normal completion between ten and twelve minutes still requires the existing route and snapshot requirements. The twelve-minute limit ends learning even if those requirements remain incomplete; the excess over ten minutes and unfinished work are recorded.

At the VR limit, the immediate test uses available material. Missing spatial options are listed in `studyExposureTiming.unavailableSpatialWords`. If fewer than three spatial options exist, `spatialAssessmentUnavailable` marks that block as unavailable and the word-image block starts. The participant is not sent back to learning to collect more snapshots, and missing spatial responses are not fabricated as incorrect answers.

`roomExposureTiming` records exploration in new sessions (`self_room_exploration` / `prepared_room_exploration`). The additive `roomBuildingExposureTiming` preserves completed Self-room building and its overtime (`building_overtime`); it is absent for Example room and legacy packages. Both records survive session JSON and Quest transfer; CSV adds six `room_building_*` columns. `roomPhaseDurationSeconds` is total building plus exploration for Self room, and exploration only for Example room. Existing legacy `roomExposureTiming.activity` identifies its original meaning; old data is not rewritten. `storyExposureTiming` retains writing/reading timing, and `llmGenerationDurationSeconds` records generation waiting separately. Timing records include target/actual/overtime, deadline status, completion and deviation reason.

`studyExposureTiming` additionally records `maximumSeconds = 720`, `maximumReached`, and `incompleteAtMaximum`, with the cap flags repeated in CSV. Actual VR learning and overtime are frozen when learning ends. The generated stories' per-word originals are preserved when furniture assignments are finalized, as well as in subsequent Quest packages.

Actual durations include frame scheduling delay rather than being rounded to the nominal deadline. Building records actual overtime; the two-minute exploration transitions automatically at the deadline update. Generation cannot count as reading time, and study/package readiness cannot bypass an unfinished story exposure period in normal timing mode.

`SkipExposureForTesting` still bypasses story/VR timing and remains under the researcher's control. It no longer bypasses the room-building reminder or fixed two-minute room exploration. Room checks always run; story/VR minimum-time checks run only when their bypass is disabled.

## Generation contract

`Assets/Scripts/Services/MnemonicStoryPrompts.cs` constructs IM-1.0 requests. The planner produces one independent event and cue per target; it does not create a shared goal or causal chain. The writer returns raw English:

```json
{"items":[{"word":"olvidar","storySegment":"You forgot your umbrella. Cold rain soaks your hair on the walk home."}]}
```

The application validates exact target identifiers, coverage, duplicates, target English forms, length, sentence count, manual annotations and obvious cross-story starts. It derives order from the input word list and adds the Spanish label locally. It never recovers new material by splitting `fullStory` or silently inserting generic fallback sentences. One repair pass is allowed; valid original items are retained even if the repair model rewrites them. As of 2026-11-20, writer/repair prompts target one sentence of 12–14 English words, while the shared participant/generated acceptance contract remains 10–20 words and 1–2 sentences. Repair targets only failed/missing/duplicate items and receives actual word counts, required English targets and validation diagnostics; valid text is merged back unchanged. Unparseable/structurally invalid responses retain full-target repair fallback. No extra API attempt or sentence truncation is introduced. These deterministic checks do not establish semantic accuracy or human memory benefits; review generated material separately.

`IsolatedMnemonicStories` provides shared validation and assembly for Self and LLM. Apostrophes and internal hyphens count as part of one word. Original per-word input is retained exactly, including whitespace; learning text trims only its surrounding whitespace. The target's first matched English form is annotated once. The existing inflection-matching limitations still apply.

## Data and compatibility

Additive fields:

- `StorySessionData.contentMode = "isolated_mnemonic"`.
- `StorySessionData.promptVersion = "IM-1.0"` for LLM material; empty for participant input.
- `orderedItems[].originalStory`: exact per-word English input before annotation.

`storyTextFormatVersion` remains `english-span-es-v1`. `storySegment` is the authoritative complete learning story for each word. `fullStory` joins those stories with a blank line and remains available to existing package/export readers. `originalParticipantStory` joins exact participant drafts; `originalStory` preserves their explicit boundaries. Legacy candidate export fields are empty / `-1`, indicating that no selection was administered.

Old packages with a continuous `fullStory` and no new fields remain readable; they are not revalidated against the new word limits or rewritten. VR package copying preserves new metadata and per-word originals.

## Delayed tests

`Tools/DelayedTestWeb` continues to read the exact saved `storySession.fullStory`. Blank lines preserve independent story boundaries in both online review and offline packages. The baseline typed test must finish before online story disclosure; story review, furniture matching and the subsequent word retest retain their existing order and scoring. Original export files are not rewritten.

The offline exporter now inserts its download button next to the result receipt; the old score-grid insertion point was removed by an earlier page update. No participant score display is reintroduced.

`Study1_TextWeb` and the separate `MemoryPalace-JeanLuc` checkout are outside this change.

## Verification

Outside Play Mode run **Tools > Memory Palace > Run Project Checks**, including the updated prompt/parser and participant/package checks. Tests cover both sentence preservation, raw input retention, exact input-to-word mapping, invalid-entry blocking, repair preservation and legacy JSON loading. Use Play Mode with synthetic data to check the Canvas input bindings and automatic LLM transition; do not export a synthetic fixture as participant material.

```powershell
python -m unittest discover -s Tools/DelayedTestWeb/tests -p "test_*.py"
.local-tts/azure-venv/Scripts/python.exe -m unittest discover -s Tools/LocalTtsServer/tests -p "test_*.py"
node Tools/DelayedTestWeb/tests/test_frontend.js
```

The SSML checks verify language markup and exact text preservation without calling Azure. Headset rendering, actual audio pronunciation and learning efficacy require their respective live checks; offline tests do not establish them.

Verified on 2026-11-16 in Unity 6000.3.12f1:

- Compilation and the complete project offline checks passed.
- All 25 delayed-test Python tests, the delayed-test frontend check, and both SSML language tests passed.
- The live Canvas check created eight per-word inputs, blocked invalid entries, retained two-sentence stories and exact originals, and continued only after all entries passed. The retired floating instruction card no longer covered the authoring-page heading.
- Normal-mode timing checks passed before the local testing bypass was enabled. Play Mode checks used synthetic data and advanced the phase start timestamps to exercise boundaries: eight read-only LLM stories were shown, generation waiting was excluded, early continuation was blocked, room exploration and reading advanced at 600 seconds, and participant writing remained editable after a missed deadline with 37 seconds of overtime preserved in its Quest package.
- The VR boundary check stopped an incomplete synthetic learning session at 720 seconds, recorded 120 seconds of overtime and eight missing spatial options, and entered the word-image test without returning to learning or exporting participant results. This checks the transition logic; it is not a twelve-minute headset trial.
- Before timed review was added, a synthetic eight-word request through the configured provider using `claude-fable-5-1` produced eight independent stories of 14–17 English words, passed validation without repair, received local Spanish annotations, and reached furniture assignment. This was a single connectivity/workflow sample, not a quality or memory-effectiveness benchmark. The disposable Play Mode session was stopped without exporting participant results. The current flow inserts timed reading before assignment.
