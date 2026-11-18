# Bugs to fix

## BUG-001: Returning from Researcher settings changes the simple UI and later screens

- **Status:** Open; reported by the researcher, not yet reproduced or diagnosed.
- **Reported:** 2026-11-10.
- **Steps to reproduce:**
  1. Start at the home screen in the simple UI.
  2. Select **Researcher settings**.
  3. Select the option to return to the simple UI.
  4. Inspect the simple UI and continue through the following screens.
- **Observed:** Returning changes the simple UI and subsequent screens unexpectedly. The exact visual or behavioral changes still need to be captured during reproduction.
- **Expected:** Returning restores the same simple UI presentation and navigation flow as before opening Researcher settings. Later screens should behave consistently with that flow.
- **Fix verification:** Compare a fresh simple-UI flow with one that opens Researcher settings and returns; verify the home screen and subsequent screens match when no settings were changed.
- **Note:** a fix exists on branch `jeyshel/legacy-ui-review` (commit `d431c38`), copied here unmerged on 2026-11-19.

## UI-AUDIT-2026-11-19: Desktop scene UI layout bugs

- **Status:** Fixed on branch `jeyshel/ui-bugs-and-prefabs` (uncommitted); offline and desktop Play Mode checks only.
- **How they were found:** a layout check run in the Editor over all 11 `Stage_*` stages and 5 `Overlay_*` overlays (text taller than its box, scroll content barely taller than its panel, overlapping text), then Play Mode screenshots of each stage with runtime text, in a 1280×720 Game view.

| Screen | Bug | Fix in `SampleScene` |
| --- | --- | --- |
| Explore the example room | Scrollbar only revealed the **Finish** button; title cut to "Explore the example" (JL repo BUG-004) | Text rows size to their text; `Familiarization_Panel` height fits its content (230 → 261 px) |
| Study (desktop) | Title cut to "VR Memory Palace"; left panel scrolled because of fixed empty text boxes | Text rows in `Study_LeftPanel_Content` size to their text |
| Furniture assignment | Left panel scrolled; movement and Finish buttons pushed below the fold | Text rows in `Assignment_LeftPanel_Content` size to their text |
| Context overlay ("Assignment saved", "Choose furniture") | Title and body overlapped (JL repo BUG-003): the two rects had swapped offsets | `Overlay_ContextTitle` is a 26 px band at the top, `Overlay_ContextBody` below it |
| Word-image overlay | Label box was 432 px tall inside a 380 px panel | `Overlay_WordImageLabel` is a 52 px band at the top |
| Header stage badge | Long stage names ("Final test A - Spatial anchor", "Write per-word stories") wrapped to two lines | `Common_StageBadge` is 380 px wide (was 226) |
| Questionnaire | Slider handles were twice the slider height; row labels floated mid-row | Handles fit the slider (16 px wide); `*_Header` grids aligned left |
| Setup | Page scrolled 93 px to show the bottom of the Room card | Title, intro and card text size to their text; card rows fit their tallest card |

- **Not changed:** long pages (generation, story writing, recall, questionnaire, results) still scroll because their content is genuinely long. The Builder (`Stage_RoomBuilder`) had no findings.
- **Not verified:** the Recall typed-answer state, assignment/study screens with a furniture item selected (word image and snapshot sizes), and any window size other than 1280×720. Those need a real session with data.
- **Rebake warning:** `MemoryPalaceSceneUiBuilder` still holds the old sizes. **Bake Legacy UI Into SampleScene** would bring these bugs back and replace the prefab instances.
