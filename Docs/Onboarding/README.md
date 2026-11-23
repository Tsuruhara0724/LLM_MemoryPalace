> Historical development notes. For this filtered public snapshot, start with the [portfolio setup guide](../Portfolio/SETUP.md); some materials and references below are intentionally omitted.

# Setup and study guide

Updated: 2026-10-31. This is the consolidated operational guide for this checkout, incorporating the former `Docs/DEVELOPER_GUIDE.md`, `Docs/STARTUP.md`, and onboarding notes. Use the [architecture walkthrough](ARCHITECTURE.md) for the source map and runtime contracts, [asset inventory](../THIRD_PARTY_ASSETS.md) for provenance/sharing details, and [to-be-implemented backlog](../TO_BE_IMPLEMENTED.md) for planned changes.

**Current versus planned:** the VR flow uses joystick translation and a world-space learning card in front of the selected furniture. Physical walking, physical room size limits in Builder, controller-attached general UI, and an installed headset build with PC-to-headset handoff remain in the backlog.

## 1. Requirements and first launch

- Unity Hub and **Unity 6000.3.12f1**, pinned in [ProjectVersion.txt](../../ProjectSettings/ProjectVersion.txt).
- Matching **Android Build Support**, **Android SDK & NDK Tools**, and **OpenJDK** for Quest builds; USB debugging for ADB workflows.
- Python **3.12** plus the `py` launcher for the supplied Azure setup script. The delayed-test and package HTTP servers use Python's standard library.
- Registry access for initial Unity imports and network access for Python package installation. `Packages/manifest.json` and `packages-lock.json` pin URP, Input System, UGUI, XR Management, OpenXR, and other dependencies; do not casually upgrade during a study.
- Git only for authorized repository work; a reviewed ZIP does not require Git. Preserve Unity `.meta` files and GUID relationships.

Obtain this private development repository with authorization or a reviewed source ZIP. The original research repository's history contains participant data; a cleaned working directory does not anonymize its history. That history is not imported into this clean snapshot. Do not hand off an entire research workspace or `.git`.

1. In Unity Hub, add the directory containing `Assets`, `Packages`, and `ProjectSettings`. In an outer legacy workspace, that directory may be `MemPalaceLLM/`.
2. Open [SampleScene](../../Assets/Scenes/SampleScene.unity), wait for imports/compilation, and inspect Console errors.
3. Outside Play Mode, run **Tools > Memory Palace > Run Project Checks** and read the results.
4. Enter Play Mode with a test participant ID. **Example room / Self story** can be explored without a story API. Desktop setup, UI, and Builder work can begin before configuring online services.

The scene's `MemoryPalaceExperiment` object owns `MemoryPalaceExperimentController` and its Inspector settings. If that object is missing, restore it from a known-good copy of the scene.

The shared development snapshot omits approved formal word pictures/audio and uses furniture/image fallbacks. Locally restored or untracked files still need material/version verification. These fallbacks support development, not equivalent research stimuli or a complete formal session. Historical image counts in the asset inventory describe the original workspace.

At the 2026-10-30 onboarding inspection, the matching Unity executable and Android SDK/NDK/OpenJDK were present, but the Azure environment was absent and a working Python launcher was not confirmed (the Python 3.13 directory held only `Lib`, and `py` could not run in the agent session). These are dated observations, not proof of the current installation state.

### Optional Editor Burst JIT workaround

Only if Windows policy blocks dynamically generated Burst Editor JIT DLLs, use **Tools > Memory Palace > Compatibility > Disable Editor Burst JIT**. Re-enable it explicitly through **Enable Editor Burst JIT** in the same menu.

Both menu actions request confirmation. They change the current Editor's JIT setting and save a preference shared by Unity Editors under the same OS user, potentially affecting other projects. Quest/Android Player Burst AOT settings are unchanged. Opening the project or reloading scripts neither changes nor restores this preference; a previously disabled setting remains disabled.

## 2. Service setup and startup

Run commands from the project root. Setup is needed once, while each service must be running whenever its feature is used.

| Service | Address / port | Purpose |
| --- | --- | --- |
| Azure Speech proxy | `http://127.0.0.1:8880/health` | English stories, guides, and mixed-language narration; formal word pronunciation uses prepared clips. |
| Quest package HTTP server | `http://127.0.0.1:8765/session_package_latest.json` | Wi-Fi package retrieval; USB transfer does not need it. |
| Delayed-test application | `http://127.0.0.1:8766/` | Follow-up vocabulary testing; not required to enter VR. |
| Ollama (optional) | `http://127.0.0.1:11434/api/version` | Local models/diagnostics; configured cloud stories do not require it. |
| ADB | Local port `5037` | USB installation, transfer, and result retrieval; device authorization is required. |

### Azure speech

Verify the explicit Python version required by the setup script:

```powershell
py -3.12 --version
powershell.exe -NoProfile -ExecutionPolicy Bypass -File ./Tools/LocalTtsServer/Setup-Azure.ps1
```

Alternatively, double-click `Tools/LocalTtsServer/Setup-Azure.cmd`. Setup creates `.local-tts/azure-venv/` and installs `fastapi` and `uvicorn`. A different Python version alone does not satisfy its `py -3.12` command. Check Python and pip connectivity if installation fails.

After setup, start speech:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File ./Tools/LocalTtsServer/Start-Azure.ps1
```

Alternatively, double-click `Start-Azure.cmd`. The script reads `AZURE_SPEECH_KEY` and `AZURE_SPEECH_REGION`, prompting if absent. Enter the key using hidden input and the resource's actual region; accept `japaneast` only for a resource in that region. The entered key stays in that process and is not permanently saved by the script. Re-enter it after closing the service/rebooting. Ending the process does not revoke the credential.

Keep the service terminal open. In another terminal:

```powershell
Invoke-RestMethod http://127.0.0.1:8880/health
```

Expect `status: ok` and `backend: azure`. This establishes proxy responsiveness, not subscription validity, credit, or synthesis permission. Use **Test Configured Voice** in Unity's Researcher settings for actual synthesis.

For Quest, set the LAN bind address in the service terminal before starting:

```powershell
$env:LOCAL_TTS_HOST = '0.0.0.0'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File ./Tools/LocalTtsServer/Start-Azure.ps1
```

PC uses `http://127.0.0.1:8880/v1`; Quest uses `http://<PC-IP>:8880/v1`. The Azure key stays in the PC proxy, not Unity/Quest. Use a trusted private research network, permit only necessary firewall access, and do not forward these services publicly. Re-export packages after PC IP or TTS configuration changes. A PC health response does not establish headset connectivity/audio.

### Optional web/package services

Delayed testing, in a separate terminal:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File ./Tools/DelayedTestWeb/Start-DelayedTestWeb.ps1 -Port 8766
```

Open `http://127.0.0.1:8766/`; health is `/api/health`. The standalone script defaults to `8765`, so explicitly use `8766` alongside the package server. It reads `ExperimentExports/` by default; use `-ExportsDir` for retrieved results elsewhere. See the [delayed-test README](../../Tools/DelayedTestWeb/README.md).

For Wi-Fi transfer, first select **Write Quest Session Package** in Unity's Researcher settings and confirm the exported JSON exists:

```powershell
py -3 -m http.server 8765 --bind 0.0.0.0 --directory ./VRSessionPackages
```

Serve only this directory. Check `http://127.0.0.1:8765/session_package_latest.json` on PC; Quest uses `http://<PC-IP>:8765/session_package_latest.json`. Before the first export, a missing package is expected and does not prevent PC preparation.

Ollama is optional for current cloud modes. If a local-model workflow needs it and it is not already running, use `ollama serve`. Stable Diffusion is not required by the current learning flow. Kokoro/Chatterbox are alternative speech backends; do not run them on port `8880` alongside Azure.

### Service lifecycle and legacy launcher behavior

Keep each manually started service terminal open and stop it with `Ctrl+C`. Identify an occupied port's owner before starting another process. If a confirmed background service needs stopping, inspect its PID/command line before `Stop-Process -Id <confirmed-pid>`; do not terminate all Python, PowerShell, or Unity processes. Exit desktop Ollama through its tray menu if applicable. ADB can be shared with other projects and need not be stopped each session.

The missing combined launcher historically reused compatible services, started missing ones (including optional Ollama), offered `-StatusOnly` and `-SkipTts`, and reported port conflicts without killing unknown processes. It opened a separate `Memory Palace - Azure TTS - enter key here` window; its status window could close while background services continued. Background logs were under `.utmp/project-services/`, named by service/time; Azure errors appeared in its own window.

The individual commands above do not provide that process reuse or background logging. The launcher did not enter Play Mode, write packages, change conditions/firewall rules, or install a Windows startup task. Do not try to run its absent scripts.

## 3. Story configuration and credential handling

The UI labels are **Claude Haiku** and **GPT_Luna**. The historical `OllamaLlmService.cs` filename also covers cloud endpoint routing.

Supply your own endpoint, available model, and credentials in Git-ignored local configuration. Supported fields in `Assets/Resources/AnthropicLocalConfig.json`:

```json
{
  "apiKey": "<your-key>",
  "baseUrl": "<your-messages-endpoint>",
  "model": "<your-model>",
  "authMode": "x-api-key"
}
```

Use `x-api-key` or `bearer` as required by the configured service. Environment overrides are `ANTHROPIC_BASE_URL`, `ANTHROPIC_MODEL`, `ANTHROPIC_AUTH_TOKEN`, and `ANTHROPIC_API_KEY`; AUTH_TOKEN takes precedence over API_KEY.

Supported fields in `Assets/Resources/OpenAiLocalConfig.json`:

```json
{
  "apiKey": "<your-key>",
  "baseUrl": "<your-responses-endpoint>",
  "model": "<your-model>",
  "reasoningEffort": "low"
}
```

Overrides are `OPENAI_BASE_URL`, `OPENAI_MODEL`, and `OPENAI_API_KEY`. Launch Unity from a process that already has those variables; changing another terminal does not update an already-running Editor.

Resources is not a credential vault: ignored JSON can still be embedded in an APK. Review build inputs and scene fields; do not distribute long-lived keys. Public/multi-device deployments require researcher-controlled forwarding and access control, which local configuration does not provide. Keep keys out of scripts, scenes, screenshots, and docs. Speech caches under `.local-tts/azure-audio-cache/` may contain session content and must not be shared.

## 4. Study operations and current VR interaction

The factors remain **Self room / Example room × Self story / LLM story**. The architecture walkthrough records their serialized enum values (0–3); numbered setup labels (1–4) are presentation labels.

1. **Setup:** enter Participant ID, select a condition, and use **Formal 32-Word Pool**.
2. **Room (2026-11-20):** Self room opens Builder with a 10-minute soft limit: valid work may finish early; at the limit a modal reminder appears, overtime is recorded, and the participant explicitly finishes. Saving then opens **exactly two minutes of PC first-person exploration**. Example room uses `Assets/Resources/ExampleRooms/example_room.json` and goes directly to the same two-minute exploration. There is no early-finish/extension button; the pre-test opens automatically at the deadline. Builder still requires **nine distinct valid furniture types**; learning uses eight words. Room timing remains active even when story/VR timing is bypassed for testing.
3. **Spanish Pre-test:** find eight unknown words from the 32-word pool. Candidate order and random seed are recorded. Fewer than eight blocks progression.
4. **Story:** Self story is a complete English story. Select **Split Story Into Sentences**, check assignments, and use **Refresh Sentence Split** after edits. LLM story generates candidates for participant selection; furniture positions do not determine the text.
5. **Assign Words:** click furniture on PC, then choose a word from the 2 × 4 cards. Word/furniture mappings are one-to-one; used words cannot be duplicated. Use **Clear current assignment** to revise. Matching has a three-minute soft limit: unfinished work receives a one-time reminder, then continues manually with overtime recorded. No missing choices are auto-filled. Continue with **Finish Assignment And Enter VR Study**; preserve story order. `furnitureAssignmentExposureTiming` and CSV `matching_*` columns preserve timing and deadline status; audio preparation is excluded.
6. **VR study:** select **Finish Assignment and Enter VR Study**. After preparation finishes, the app switches to XR and waits for headset tracking if needed. In the headset, press **Start learning**, follow the route, explicitly select furniture to learn, and capture required scene views. A prepared session opened on Quest also goes directly to the headset Ready gate.

PC preparation uses the **Desktop Camera**, keyboard, and mouse even with Quest Link connected. The Meta Camera Building Block takes over when the prepared study opens.
7. **Assessment/results:** the current immediate path uses spatial-anchor recognition followed by word-image recognition, then JSON/CSV export. Retained meaning-assessment/questionnaire code is not an additional active block; `ShouldFinishWithoutInAppQuestionnaire()` currently skips the in-app questionnaire. Join any later Google Form with Session ID, not participant names.

Room building has a 10-minute soft limit and both conditions have two minutes of mandatory exploration. Other time targets remain screening 5, story 10, matching 3, learning 10; screening may continue to obtain eight unknown words and immediate assessment has a five-minute timeout. JSON/Quest packages separate building (`roomBuildingExposureTiming`) and exploration (`roomExposureTiming`); CSV includes building overtime. `roomPhaseDurationSeconds` is total room preparation time. See [the timing specification](../ISOLATED_MNEMONICS.md#matched-preparation-exposure) for the unchanged story/VR testing bypass.

Do not bypass readiness, first-pass route, narration, or snapshot requirements. Preserve scoring, word count, condition values, export fields, and package versions unless a task changes them explicitly. Protocol changes need updated documentation, regression checks, and a frozen revision.

### Participant stories and annotations

Offline English matching handles common regular/irregular verbs, plurals, and comparative forms. For example, the display can annotate `forgot (olvidar)`; participants do not need to type Spanish. Ambiguous matches remain **Unassigned** for manual review; this is not a semantic parser.

`originalParticipantStory` retains the original text, while `fullStory`, `storySegment`, and mnemonic text can contain annotations. Do not replace the original with display text. Older packages load but do not gain annotations automatically: re-Split and re-export from PC.

### Current click-to-learn behavior

- Approaching/facing eligible furniture highlights it; proximity/gaze alone opens no card and starts no narration.
- Point the right-hand ray at the furniture and trigger-click. Distance, first-pass route order, and occlusion checks must pass.
- The focused card currently occupies a fixed part of the camera view. Joystick translation, snap turning, and amplified physical walking pause while learning; native head position/orientation tracking continues.
- The left stick translates. Right-stick horizontal input produces 30-degree snap turns after stopping translation. Recenter sticks after closing the card before navigation resumes.
- Right-hand **A** / left-hand **X** captures a scene view with learning UI hidden.
- **Next furniture** unlocks after narration. **Finish learning** needs first-pass route completion and a snapshot per target. Replay, review/no-voice/error exits, and tracking loss must retain their existing state handling.

The old `Docs/ParticipantGuides/VR_Learning_Guide_EN_JA.png` described automatic/gaze interaction and is absent from this snapshot; do not treat it as a current handout. A fixed-screen card is not evidence of reduced simulator sickness. Researchers manage headset fitting, physical boundaries, and stopping on discomfort.

For the requested replacement of this interaction, use the [planned VR changes](../TO_BE_IMPLEMENTED.md), not this description as evidence that they have shipped.

## 5. PC / Quest packages, results, and delayed tests

### Planned preparation and headset delivery

Room creation and story making remain on PC, together with screening and word/furniture assignment. The requested flow sends the completed session to an installed Quest build, confirms that the correct session arrived, and then starts physical-walking learning on the headset. The prepared room must fit the configured physical width/length. Furniture learning panels remain world-positioned and may billboard toward the participant; general VR UI follows a controller.

The [implementation backlog](../TO_BE_IMPLEMENTED.md) specifies Builder validation, build delivery, transfer progress/retry, media readiness, and prevention of stale-session loading. Existing manual export/transfer instructions below describe today's support; they do not establish delivery of the integrated flow. App installation is separate from sending each participant's content.


Prepare the room, screening, story, and assignments on PC, then select **Write Quest Session Package**. Quest loads `VRSessionPackages/session_package_latest.json` by USB or Wi-Fi. Before each participant verify Participant ID, Session ID, room, story, and assignments; avoid reusing a cached prior session.

### Manual USB transfer

Install and launch the app at least once. Enable USB debugging and ensure `adb` is on PATH (Unity SDK's `platform-tools` can be added locally). Set the identifier from the installed build's Android Player Settings:

```powershell
$packageId = '<application-id-from-Unity-Player-Settings>'
adb devices
adb shell mkdir -p "/sdcard/Android/data/$packageId/files"
adb push ./VRSessionPackages/session_package_latest.json "/sdcard/Android/data/$packageId/files/session_package_latest.json"
```

Confirm an authorized device. For multiple devices insert `-s <serial>` immediately after `adb` in each command. Restart the app after transfer. The absent push helper formerly inferred the package ID and offered `-Device` / `-PackageId`; direct commands require you to choose the correct values.

Session JSON changes content/configuration. Rebuild and reinstall the APK after C#, shader, or scene changes; JSON transfer cannot install new interactions. Wi-Fi setup is in section 2; confirm mutual PC/Quest reachability and re-export after URL changes.

### Retrieve and back up results

After assessment export, reuse the same `$packageId` and pull into a new directory outside this repository:

```powershell
$destination = Join-Path $env:USERPROFILE ('Documents/MemoryPalaceResults/' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $destination -Force | Out-Null
adb pull "/sdcard/Android/data/$packageId/files/ExperimentExports" $destination
adb pull "/sdcard/Android/data/$packageId/files/MemoryPalaceSessionData" $destination
```

Screenshots can be absent if none were saved. Verify and back up JSON/CSV/snapshots under the research-data policy before cleaning the device. The old retrieval helper used `QuestResultImports/<timestamp>/`; that helper is absent and `QuestResultImports/` is not Git-ignored here.

| Runtime | Export location |
| --- | --- |
| Unity Editor | Project-root `ExperimentExports/` |
| PC build | `ExperimentExports/` one level above the application's data directory |
| Android | `Application.persistentDataPath/ExperimentExports/` |
| Snapshots | `Application.persistentDataPath/MemoryPalaceSessionData/<session>/SpatialSnapshots/` |

### Delayed testing

Open the server on port `8766` alongside the package server. An exact Session ID selects that session; Participant ID selects the latest exported session, so verify the record. Typed English meanings come first, then three-choice recognition. Round one reveals no answers. Early/repeated attempts are allowed and saved separately; an enabled Start button does not establish that seven days have elapsed.

The web application reads `ExperimentExports/` by default. Retrieved Quest files elsewhere need an explicit `-ExportsDir`; retrieval does not make them discoverable automatically. Options, result schema, and deployment guidance are in the [delayed-test README](../../Tools/DelayedTestWeb/README.md).

## 6. Common adjustments

### Editable UI

Select `EditableSceneUI` and use **Memory Palace Scene UI View > Stage Preview** for RectTransforms/layouts/fonts/colors. Unique GameObject names are binding contracts. Use **Validate Unique Control Names** or **Tools > Memory Palace > Validate Editable Scene UI** after edits. Every desktop stage (`Stage_*`) and overlay (`Overlay_*`) is a connected instance of the prefab of the same name in `Assets/Prefabs/UI/`; edit the prefab in Prefab Mode (or apply instance overrides) to change that screen. **Bake Legacy UI Into SampleScene** replaces these instances with plain objects and restores the builder's older sizes.

HMD templates live under `EditableWorldSpaceUiTemplates`. The focused card is instantiated by `.VrStudyFocus.cs` from `Assets/Resources/UI/VrStudyPanel.prefab`, with content/button references owned by `VrStudyPanelView`. Edit that prefab or assign a view-prefab variant under the controller's **VR Furniture Learning Panel** heading; editing an older Study Panel template alone does not change it. **Bake Legacy UI Into SampleScene** replaces the entire `EditableSceneUI`, including manual edits; use only for intentional rebuilding after backup. See the [scene UI notes](../../Assets/Scenes/EditableSceneUI_README.md).

The furniture panel maintains at least 0.25 m of horizontal clearance from the headset. It stays at its furniture anchor outside that clearance area and moves only enough to preserve the minimum when approached. Joystick navigation and configured walking gain remain available while it is open; narration and Next readiness rules still apply.

General HandUI placement uses the controller's `vrGeneralUiHandOffset`: X is sideways, Y is upward, and Z is forward along head yaw. `SampleScene` uses `(0, 0.18, 0.16)` metres, moving the UI 10 cm forward from its previous position. Newly created controllers default to `(-0.02, 0.20, 0.30)` metres; scene overrides take precedence.

### Movement, view height, and vignette

In `SampleScene`, select **TunnelingEffect** in the Hierarchy to edit the Meta XR vignette's field of view, feathering, and colors. The controller drives its alpha during joystick translation. The controller's opaque and blurred settings apply when its **Meta Comfort Vignette** reference is empty.

| Inspector control | Purpose |
| --- | --- |
| VR Physical Walking > VR Physical Walking Gain | Physical walking amplification. |
| VR Physical Walking > VR Joystick Move Speed (m/s) | Joystick translation speed, independent of walking gain and PC keyboard speed. |
| VR View Height (Temporary Tuning) > VR View Height Offset (m) | Negative lowers and positive raises the view; head/hand tracking remains active. Temporarily exposed for researcher tuning; do not hide again without confirmation. |
| VR Comfort Vignette > Vignette Mode | Opaque original mask or Blurred mode. |
| Blur: Clear Radius | Larger preserves a wider sharp center. |
| Blur: Transition Width | Larger softens the sharp-to-peripheral transition. |
| Blur: Radius | Peripheral blur strength. |
| Blur: Edge Darkness | 0 adds no black; 1 makes the fully affected outer edge black. |
| Self Room Physical Build Area | Builder bounds and virtual/physical proportions, distinct from walking gain and Quest's system boundary. |

The current vignette activates only for joystick translation, not physical walking, head motion, or snap turns. Blur controls apply to Blurred mode. Play Mode edits usually revert: record values, stop Play, reapply in the scene Inspector, and save. Preserve researcher-tuned serialized values rather than substituting C# defaults.

### Rooms and furniture

**Planned constraint:** the researcher configures usable physical width and length in meters. Self room Builder must reject layouts larger than either dimension, including loaded/resized rooms and furniture footprints. Existing virtual scale settings must not allow oversize layouts. See [VR-04](../TO_BE_IMPLEMENTED.md#vr-04-physical-room-bounds-in-self-room-builder) for acceptance checks; this paragraph does not claim the constraint is already enforced.


Keep original formal rooms before editing. Preserve anchor IDs, `modelKey`, prefab root scale/rotation, and assignment contracts; check exports after changes. Prefab names under `Assets/Resources/FurniturePrefabs/` must match `modelKey`. Runtime preserves root scale/rotation instead of normalizing proportions; the [furniture README](../../Assets/Resources/FurniturePrefabs/README.md) holds conventions and baseline sizes.

Builder: `WASD` moves, middle mouse rotates, wheel or `Q/E` zooms, `Esc` cancels/deselects. Select a placed item and use `B` to delete, `R` to rotate, or `Ctrl+Z` to undo. Fewer than nine distinct valid types locks completion. PC familiarization/matching uses `WASD`, right mouse to look, and left-click furniture; its look binding differs from Builder.

### Vocabulary, media, inflections, and prompts

- Vocabulary: `Assets/Resources/MemPalaceDemoData.json`. Preserve accents, meanings, and screening rules.
- Pictures: lowercase Spanish filenames under `Assets/Resources/WordImages/`. Preserve resource names and update `ATTRIBUTION.md` after replacements. Missing resources fall back to a placeholder or a programmatic blank for development.
- Prepared pronunciation: `Assets/Resources/WordAudio/`. `Generate-FormalWordAudio.ps1` / `.cmd` under `Tools/LocalTtsServer/` call the speech service; review parameters, costs, source/terms, and approved output before generation. Formal words use `localOnly`; absent clips must error instead of silently triggering cloud synthesis.
- English matching: included `EnglishInflections.bytes` plus `EnglishInflectionsNotice.txt`. Runtime needs no Python/network for matching. The original rebuild helper is absent.
- Runtime prompts: `MnemonicStoryPrompts.cs`. The current pipeline plans, writes, and permits at most one repair. MSF-2.1's full four-blueprint selection and independent Audit are not integrated capabilities. The externally documented full framework/templates/schemas are absent here and are not read by Unity.

Prompt edits require compatibility checks, preserved order/output contracts/budgets, and updated version notes. See the [asset inventory](../THIRD_PARTY_ASSETS.md) for material restoration and licensing gaps; a development package excludes word-image PNGs and prepared WordAudio.

## 7. Checks, builds, and handoff

### Validation

After successful compilation, run relevant **Tools > Memory Palace** menus outside Play Mode:

- **Run Project Checks**: aggregate original-source regressions, furniture fallback, story prompt, participant English, Builder deletion, VR click-to-learn, general VR study UI, and comfort-vignette checks. See the [regression guide](../REGRESSION_TESTS.md) for the complete PowerShell runner and coverage.
- Individual equivalents: **Check Furniture Prefab Fallback**, **Check Story Prompt Compatibility**, **Check Participant Story English**, **Check Builder Delete Shortcut**, **Check VR Click-to-Learn**.
- **Check VR Comfort Vignette** can also run individually; **Validate Editable Scene UI** remains separate.

Read Console results; invocation alone is not a pass. Never invoke `RunBatch` in the interactive Editor; it may exit Unity. Some rendering checks need a graphics device and cannot use `-nographics`. Some private members are accessed through reflection: lack of direct callers is not proof that a serialized/reflected/menu/Resources member can be removed. Preserve shared controller partial state and scene references when refactoring.

For delayed-test changes:

```powershell
python -m unittest discover -s Tools/DelayedTestWeb/tests -p "test_*.py"
```

Use test IDs for focused PC checks: Builder placement/rotation/deletion/undo, screening, story Split, unique eight-word assignment, learning-card entry/exit, narration completion, snapshots, active assessment, and JSON/CSV export. Online generation/TTS may incur charges; use your own test account rather than participant replay. Headset-free checks do not establish Quest frame rate, tracking, controller compatibility, or comfort.

Documentation-only edits need existing links/source symbols and `git diff --check`; no gameplay test is required. Changed VR interactions additionally need focused headset validation. Use the [architecture validation map](ARCHITECTURE.md#10-making-and-checking-changes) and [agent guide](../../AGENTS.md).

### Builds

Use **File > Build Profiles**, choose Windows or Android (Quest), confirm `SampleScene` as entry, and resolve Console/Build errors. Preserve committed XR/OpenXR/rendering settings. Distinguish development/formal builds and record commit, APK, device, and parameter versions before collection. Inspect Resources/scene credentials before sharing; ignored files still ship in builds. Reinstall after application changes.

### Reviewed source handoff

The collaboration exporter/checker are absent. Obtain reviewed tools or a reviewed source package rather than treating a normal ZIP as equivalent. Historically the exporter produced `Builds/Collaboration/MemoryPalace-Source-YYYYMMDD-HHmmss.zip` from a filtered copy without deleting formal assets in the research workspace. The checker examined allowed paths, SHA256 hashes, `.meta` identities, and relative Markdown links; `SOURCE_MANIFEST.json` held hashes and `SHARING_NOTES.md` described development limits. Those generated outputs/checks are not guaranteed without the tools.

Keep code, scenes, settings, packages, development fallbacks, and required notices. Exclude generated folders/IDE files, Git history, credentials/environment/signing material, speech caches, session packages, results, original stories, snapshots, and unapproved research assets. Preserve OpenMoji source/CC BY-SA 4.0 attribution and the inflection table's complete upstream notices. Commercial Furniture Mega Pack source is excluded; a collaborator must obtain it under applicable authorization.

The [asset inventory](../THIRD_PARTY_ASSETS.md) retains the detailed exclusion lists: 14 dependent furniture prefabs, all word-image PNGs/metas (including the placeholder), prepared WordAudio, image cues, and unverified decoration/source chains. It records the historical 15/47 OpenMoji coverage and 32 gaps; the older six-image missing-source list was incomplete. Prepared WAVs are formal stimuli, not disposable caches.

Automated scans do not guarantee anonymity or licensing. Review new files, open the package in a new directory, verify fallbacks/missing-configuration behavior/startup, and separately verify authorized frozen materials and settings on the study machine. Never infer permission to publish research history from a clean current revision.

## 8. Troubleshooting

| Symptom | Check first |
| --- | --- |
| Slow Play entry; restart temporarily helps | Console and timed Editor.log stages, refresh/import, OpenXR, Meta Quest Link, active XR runtime. Record reproduction before changing settings; deleting Library/disabling XR is not a diagnosis. |
| Missing, pink, or simplified furniture | Authorized source, Mesh/Material, URP compatibility, GUID dependencies, and matching modelKey. A fallback does not prove formal assets are installed. |
| Builder Done unavailable | Nine distinct valid furniture types within bounds, not nine learning words. |
| Story targets not detected | Split/Refresh, English meaning/inflection, sentence assignments; resolve ambiguity manually without requiring Spanish input. |
| Online generation fails | Backend, configuration, model access, endpoint, network, and limits. Stopped Ollama does not explain every cloud failure. |
| TTS health OK but no speech | Test Configured Voice, subscription/credit, region/key, proxy errors, system volume. |
| Quest cannot fetch package/speech | PC LAN IP instead of localhost, reachability/firewall/bind address, exported URL; USB authorization and package ID where applicable. |
| Port 8765 occupied | Separate package and delayed-test servers; use 8766 for delayed testing. Identify owner before stopping anything. |
| No card near furniture | Right-hand ray and trigger-click, current route target, distance, and occlusion. Highlight alone does not open it. |
| Next/Finish unavailable | Narration, first-pass route, snapshots, and card return/error state. |
| Vignette properties absent | Select MemoryPalaceExperiment's controller component, not the generated VRComfortVignette object; unlock Inspector if needed. |
| Quest uses old interactions | Rebuild/install APK and confirm launched package ID; JSON alone does not change code. |
| Results absent | Finish assessment/export; check Editor/PC/Android paths in section 5 and the selected retrieval destination. |

For new issues record Unity version/commit, PC or Quest, steps, stage, expected/actual behavior, and sanitized logs. Never attach keys or identifiable participant information. Unity CLI connection troubleshooting is in the [architecture walkthrough](ARCHITECTURE.md#11-connecting-with-unity-cli).

## Documentation consolidation record

| Former material | Retained location |
| --- | --- |
| Developer guide: first launch, Burst workaround, services, credentials | Sections 1–3 |
| Developer guide: protocol, participant English, click-to-learn, PC/Quest, delayed tests | Sections 4–5; source/runtime detail in architecture |
| Developer guide: tuning, validation, builds, troubleshooting | Sections 6–8; detailed asset/Canvas/server guidance stays in its specialized reference |
| Developer guide: source map | Architecture walkthrough and AGENTS.md |
| Developer guide: source handoff and sharing | Section 7 and the full asset inventory |
| Startup guide: ports, credentials, manual commands, lifecycle/logs, Quest addresses | Section 2, with absent launcher behavior explicitly labeled historical |
| Original onboarding notes: setup limits and direct ADB alternatives | Sections 1, 2, 5, and 7; relevant unavailable-tool caveats remain next to their workflow |

The redundant developer/startup files were removed after merging their unique operational details. The existing architecture/onboarding files remain under `Docs/Onboarding/`; links were updated for that location. License notices, attribution records, prefab proportions, and tool-specific UI/server instructions remain in their dedicated files.

Validation of this consolidation covers documentation links, source references, and whitespace. It does not establish working Python/Azure services, formal materials, Quest transfer, or headset acceptance.
