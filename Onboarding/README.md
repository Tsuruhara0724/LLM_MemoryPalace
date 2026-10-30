# Onboarding notes for this checkout

These supplemental notes were prepared on 2026-10-30. The original project documentation is preserved in [Docs/DEVELOPER_GUIDE.md](../Docs/DEVELOPER_GUIDE.md), [Docs/STARTUP.md](../Docs/STARTUP.md), and [Docs/THIRD_PARTY_ASSETS.md](../Docs/THIRD_PARTY_ASSETS.md).

## Why the scripts cannot be found

Several helpers referenced by the original documentation are absent from this source snapshot. The combined service launcher and collaboration exporter are also absent from the locally available Git history.

| Missing files under `Tools/` | Available approach |
| --- | --- |
| `Start-ProjectServices.cmd` / `.ps1` | Start the included services individually, as shown below. |
| `Export-CollaborationPackage.cmd` / `.ps1` | Obtain the reviewed exporter or a reviewed source package from the maintainer. It is not needed for local development. |
| `Check-CollaborationPackage.ps1` | Obtain the original checker before relying on the documented package checks. |
| `Start-VRSessionServer.ps1` | Serve the exported package directory using Python's HTTP server. |
| `Push-VRSessionPackageToQuest.cmd` / `.ps1` | Use ADB directly. Some Unity status messages still name the missing helper. |
| `Pull-QuestResultsToPC.ps1` | Retrieve exports and screenshots with ADB. |
| `Build-EnglishInflections.ps1` | Use the included inflection data; onboarding does not require rebuilding it. |

The original instructions also reference documents that were not included: `PROJECT_CONTEXT.md`, `VR_CLICK_TO_LEARN.md`, `PARTICIPANT_STORY_ENGLISH.md`, their `.en.md` variants, and `Docs/MnemonicStoryPromptV2/`. Links to `.en.md` versions of the included startup and asset documents do not resolve either; use the original files linked above.

## First Unity launch

1. In Unity Hub, add the project directory containing `Assets`, `Packages`, and `ProjectSettings`.
2. Select **Unity 6000.3.12f1**, as specified by [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt). Initial import needs access to package registries.
3. Open [Assets/Scenes/SampleScene.unity](../Assets/Scenes/SampleScene.unity), wait for import and compilation, and inspect the Console for errors.
4. Outside Play Mode, run **Tools > Memory Palace > Run Project Checks** and read the Console results.
5. Enter Play Mode with a test participant ID. Start with **Example room / Self story** to explore without configuring a story API. Setup, scene/UI work, and Builder development can start before online services are configured.

At inspection, the matching Unity executable and Android SDK, NDK, and OpenJDK were present. The Azure virtual environment had not been created. A Python 3.13 directory contained only `Lib`, and the `py` alias could not be executed in the agent session, so a working Python installation was not confirmed.

The snapshot lacks formal word-image PNGs and prepared WordAudio and uses furniture/image development fallbacks. A complete learning session needs the approved materials and speech setup. Formal words use `localOnly` audio; missing clips do not automatically trigger cloud synthesis. The asset inventory describes the original research workspace, so its historical image counts are not counts of files currently present here.

## Azure speech

Run all commands below from the project root. Verify Python **3.12** and its launcher before using the existing setup script:

```powershell
py -3.12 --version
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Tools\LocalTtsServer\Setup-Azure.ps1
```

Alternatively, double-click `Tools/LocalTtsServer/Setup-Azure.cmd`. Setup creates `.local-tts/azure-venv/` and installs `fastapi` and `uvicorn`, requiring network access. A different Python version alone does not satisfy the script's explicit `py -3.12` command.

After setup, start speech whenever needed:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Tools\LocalTtsServer\Start-Azure.ps1
```

Alternatively, double-click `Tools/LocalTtsServer/Start-Azure.cmd`. Enter your Azure Speech key using hidden input and the resource's region, then keep the terminal open. The script does not persist the entered key.

From another terminal, inspect the proxy:

```powershell
Invoke-RestMethod http://127.0.0.1:8880/health
```

Expect `status: ok` and `backend: azure`. This checks the proxy; use **Test Configured Voice** in Unity's Researcher settings to test actual synthesis.

For Quest speech, set the bind address in the service terminal before starting the proxy:

```powershell
$env:LOCAL_TTS_HOST = '0.0.0.0'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Tools\LocalTtsServer\Start-Azure.ps1
```

PC uses `http://127.0.0.1:8880/v1`; Quest uses `http://<PC-IP>:8880/v1`. Use a trusted private network and permit only the necessary firewall access. Re-export the session package after PC IP or TTS configuration changes.

## Optional services

For delayed testing, open a separate terminal:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Tools\DelayedTestWeb\Start-DelayedTestWeb.ps1 -Port 8766
```

Open `http://127.0.0.1:8766/`. Its health endpoint is `/api/health`. The script otherwise defaults to port `8765`; using `8766` reserves `8765` for Quest packages. It reads `ExperimentExports/` by default; use `-ExportsDir` for retrieved results elsewhere. See [the delayed-test README](../Tools/DelayedTestWeb/README.md).

For Quest Wi-Fi transfer, first select **Write Quest Session Package** in Unity's Researcher settings and confirm `VRSessionPackages/session_package_latest.json` exists. Then run in another terminal:

```powershell
py -3 -m http.server 8765 --bind 0.0.0.0 --directory .\VRSessionPackages
```

Serve only that directory. Check `http://127.0.0.1:8765/session_package_latest.json` on PC; Quest uses `http://<PC-IP>:8765/session_package_latest.json`. USB transfer does not need this server.

Keep each service terminal open and stop it with `Ctrl+C`. These commands do not automatically reuse existing processes or create the combined launcher's background logs. Identify an occupied port's owner before starting another instance. Ollama is optional for the current configured cloud story modes; Stable Diffusion is not required by the current learning flow.

## Manual Quest USB transfer

Install and launch the application at least once, enable USB debugging, and confirm `adb devices` shows an authorized device. Set the application identifier to match the installed build's Unity Android Player Settings:

```powershell
$packageId = '<application-id-from-Unity-Player-Settings>'
adb devices
adb shell mkdir -p "/sdcard/Android/data/$packageId/files"
adb push .\VRSessionPackages\session_package_latest.json "/sdcard/Android/data/$packageId/files/session_package_latest.json"
```

Restart the app after transfer. For multiple devices, insert `-s <serial>` immediately after `adb` in each command. JSON packages update session content and configuration; rebuild and reinstall the APK after C#, shader, or scene changes.

After assessment export, retrieve results into a new directory outside the repository. Reuse the same `$packageId` in the terminal:

```powershell
$destination = Join-Path $env:USERPROFILE ('Documents\MemoryPalaceResults\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $destination -Force | Out-Null
adb pull "/sdcard/Android/data/$packageId/files/ExperimentExports" $destination
adb pull "/sdcard/Android/data/$packageId/files/MemoryPalaceSessionData" $destination
```

The screenshot directory may be absent if no snapshots were saved. Verify and back up the retrieved files under the research data policy. The original `.gitignore` does not ignore `QuestResultImports/`, so avoid placing research results there without separately managing their exclusion.

## Collaboration export

The missing exporter is for preparing a source handoff, not for opening or developing this project. Obtain the reviewed tooling or a reviewed source package from the maintainer when needed. A normal repository ZIP does not perform the filtering or checks described in the original guide.

Keep credentials, participant content, research outputs, caches, and Git history out of shared source. Preserve required asset notices and obtain authorization before restoring formal materials. Ignored API configuration in Unity Resources can still be embedded in a build.

## Verification limits

The repository inspection checked file presence and locally available history. Documentation examples were checked for PowerShell syntax and existing script targets. Unity regression menus, Azure synthesis, and Quest transfer were not run.
