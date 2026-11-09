# Regression baseline

These checks protect the existing behavior of branch `original-source-code`, commit
`88e0780` (`initialize original source code`). Runtime source is unchanged. Expected
values are explicit contracts and worked examples, rather than snapshots regenerated
from whichever implementation happens to be current.

## Run after each feature change

From the repository root in PowerShell, with this project's Unity Editor closed:

```powershell
.\Tools\Run-RegressionTests.ps1
```

The runner executes the Python suite and Unity's offline Editor checks. It returns
exit code **0 only when both pass**, and **1** for a failing check, startup error,
missing dependency, open project, or timeout. Logs are saved under
`.utmp/regression-runs/<run>/`. The default timeout is 20 minutes per process;
first import may take longer (`-TimeoutMinutes 40`). It does not stop an existing
Editor or modify scenes, settings, participant exports, or credentials.

Requirements: the Unity version in `ProjectSettings/ProjectVersion.txt` (currently
6000.3.12f1), a valid local Unity license, and Python 3.10+. The tests use the Python
standard library. Unity needs its packages restored first; initial import/package
restoration can require registry access. Test actions themselves do not call LLM,
TTS, HTTP, or XR services and require no headset or API keys.

For nonstandard installations:

```powershell
.\Tools\Run-RegressionTests.ps1 -UnityPath 'D:\Unity\Editor\Unity.exe' -PythonPath 'C:\Python312\python.exe'
```

While this project is open, run **Tools > Memory Palace > Run Project Checks** in
Unity, outside Play Mode, and run the Python portion separately:

```powershell
.\Tools\Run-RegressionTests.ps1 -PythonOnly
```

`-PythonOnly` is a partial check and explicitly reports that Unity was skipped.
The Unity checks follow the project's existing custom Editor-check convention;
they do not appear as NUnit tests in Unity's Test Runner window. The new experiment
checks alone are also available under **Tools > Memory Palace > Run Experiment
Regression Checks**.

## Automated coverage

| Boundary | Protected outcomes | Limits |
| --- | --- | --- |
| Four experimental conditions | Stable numeric IDs, room/story source and workflow export labels, required story/mapping, complete vs blocked HMD entry; pending/failed LLM state | Uses synthetic completed stories; does not generate live LLM stories or drive four complete UI sessions |
| Adaptive screening | 32 distinct candidates, recorded seed, known answers excluded, seven unknowns blocked, eight unknowns retained in encountered order, exhaustion without eight blocked | Completion transitions exercised for the two self-story conditions to avoid live LLM generation; random order itself is intentionally not frozen |
| Furniture assignments | Eight distinct mappings unlock study; replacement releases displaced word; clearing relocks; no selection is a safe no-op | Isolated controller actions, not physical mouse targeting |
| Scores and exports | Worked mixed-response scores (spatial 1/2, image 2/3, meaning 1/2, overall 4/7), ignored non-final responses, compatibility counts, eight ordered words, questionnaire Session ID join, JSON retention | Builds exports in memory; does not write real experiment results |
| Quest package | All four condition IDs, exact version label, word order, mappings, story/original input, room and screening provenance survive JSON round trips; older optional story fields remain readable | Does not test USB/Wi-Fi transfer or package application on a headset |
| Study completion | Participant Start gate, first narration pass, all eight snapshots must exist, deleted/missing files block completion, completed assessment cannot restart showcase | Synthetic file checks establish readiness only, not valid image pixels or rendering |
| Room edits | Rotation, deletion, undo/redo restoration; existing virtual-keyboard tests protect deletion aliases, focus handling, and minimum furniture count | Pointer placement, collision previews and physical room dimensions still need manual checks |
| Existing Unity checks | Procedural furniture fallback, story prompts, English morphology/annotations and original input, click-to-learn, 0.25 m panel clearance and anchor restoration, navigation during furniture focus, general VR study UI and forward HandUI offset, comfort vignette state/configuration | Rendering and headset performance require separate checks |
| Delayed vocabulary test | 14 Python tests: schedule, unique questions, hidden answers, complete/partial/zero scores, JSON/CSV schema and word alignment, session lookup, input cleaning, phase order, retry after invalid submissions, expiry, repeat-attempt count | Tests service methods without starting a browser or HTTP listener |

The controller has no public workflow test API. The new Editor checks use the
existing isolated-component/reflection approach, confined to a fixture adapter.
Private member renames can require updating that adapter even if behavior is
unchanged. No production interface was added solely for testing.

Fixtures contain synthetic IDs and vocabulary examples, never participant data.
Python writes into temporary directories. Unity saves and restores the room
catalog and cursor state, destroys its isolated objects, and deletes its synthetic
snapshot directory. Tests avoid complete assessment actions that automatically
write real experiment results.

## Feature development workflow

1. Run the suite before changing a feature to establish a green starting point.
2. Add the feature and tests for its new behavior, then run this same suite.
3. For a failure, inspect the named case and logs. Correct an unintended behavior
   change rather than weakening the expectation to match new output.
4. If the protocol deliberately changes, review the changed expectation and its
   rationale alongside the feature. A passing baseline is evidence for the covered
   behaviors, not a guarantee that every interaction still works.

## Manual Quest and UI acceptance checklist

Use synthetic sessions and record the build/commit, Quest model, and result for
each item. Run the four room/story combinations; use authorized study materials
and your configured services where actual narration/generation is needed.

- [ ] Each condition opens the intended room path and story workflow. Back/continue
  navigation and editable scene controls work without losing participant/session IDs.
- [ ] Place, move, rotate, delete and undo/redo furniture. Reject collisions and
  invalid placements. Room completion requires nine distinct valid furniture types.
- [ ] Screen known/unknown words; proceed with exactly eight unknown words.
  Exhaustion with fewer than eight cannot enter learning.
- [ ] Self stories preserve original input and annotate the expected English
  targets. LLM generation/selection succeeds; failures remain blocked and retry works.
- [ ] Select actual furniture with the pointer and assign each word once. Clear
  and replace assignments; incomplete story or mappings block entry.
- [ ] Transfer the prepared package to Quest by the intended USB or Wi-Fi route;
  confirm room, word order, mappings and story match the PC session.
- [ ] Head tracking, controller targeting, click-to-learn, movement/turning and
  comfort vignette work in stereo with acceptable frame time.
- [ ] Ready / Start learning starts the study timer at participant start.
  Narration plays to completion and the first route cannot be skipped accidentally.
- [ ] Capture all eight scene views. Verify visible image content, save paths and
  completion gating; a missing capture blocks finishing.
- [ ] Complete each assessment, including wrong/blank answers and timeout.
  Verify JSON/CSV results, component scores and Session ID questionnaire linkage.
- [ ] Open the delayed-test browser UI with that synthetic export. Complete both
  rounds, check that Round 1 reveals no answers, and inspect saved JSON/CSV scores.

Optional GPU diagnostics: `ProjectQualityChecks.RunPreviewBatch` exercises the
existing render preview checks. Run it separately with graphics enabled (omit
`-nographics`); it exits the Editor and must not run inside an active editing session.
CI setup and live service automation are outside this baseline.

## Baseline verification recorded 2026-11-09

The full runner passed in an isolated `git archive` copy of `88e0780` with these
test additions: 94 new Unity assertions, all existing aggregate checks (including
25 comfort-vignette assertions), and all 14 Python tests. Runtime controller and
delayed-test server source were unchanged from that commit.

Sensitivity was checked in that disposable copy: forcing Unity's exported meaning
score to zero failed the score contract; forcing Python's manual score to zero
failed both the mixed-score regression and the existing perfect-score flow. The
runner returned exit code 1. After restoring the original source, the complete
runner returned exit code 0 again. No headset or GPU acceptance checks were run.
