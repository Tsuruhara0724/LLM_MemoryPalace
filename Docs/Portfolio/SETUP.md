# Public snapshot setup

Project overview (`../../README.md`; omitted from this snapshot) · [Architecture](ARCHITECTURE.md) · [Credits](../../CREDITS.md)

## Requirements

- Unity Hub and **Unity 6000.3.12f1**, pinned in [ProjectVersion.txt](../../ProjectSettings/ProjectVersion.txt).
- Registry access to restore the dependencies in [manifest.json](../../Packages/manifest.json).
- For Quest builds: matching Android Build Support, SDK/NDK, and OpenJDK.
- Python for the delayed-test application. The supplied Azure setup script specifically requests Python 3.12 and installs additional packages.

## Inspect or open the Unity project

1. Clone only the `portfolio` branch, as shown in the main README.
2. Add the folder containing `Assets`, `Packages`, and `ProjectSettings` in Unity Hub.
3. Allow package restoration and imports, then open `Assets/Scenes/SampleScene.unity`.
4. Inspect the Console and the scene's missing references before starting a session. This snapshot includes project-authored UI prefabs but intentionally omits research art/audio and third-party visual assets. Scene/Prefab references to omitted assets may need restoration or local rebuilding.
5. Use procedural furniture and blank image fallbacks for development where available. They are not equivalent experimental stimuli. Formal word speech requires prepared audio; missing audio must not silently become an online substitute.
6. For a full study, restore authorized materials, configure your own generation and speech providers, and complete the headset checklist. No credentials or runnable APK are included.

The public snapshot is suitable for source review. A complete Unity import, build, or end-to-end study has not been verified on this filtered distribution.

## Delayed-test application

From the repository root:

```bash
python -m unittest discover -s Tools/DelayedTestWeb/tests -p "test_*.py"
python Tools/DelayedTestWeb/server.py --help
```

The committed `P-DEMO` fixture is synthetic. Start with the [application README](../../Tools/DelayedTestWeb/README.md) for launch options and scoring semantics. Use local synthetic data for a demo; do not expose real participant exports through a public server.

## Detailed development notes

- [Service configuration and study operations](../Onboarding/README.md): historical operational detail, including Azure setup and PC/Quest transfer.
- [Implementation status](../FINISHED_FEATURES.md), [open work](../TO_BE_IMPLEMENTED.md), and [regression guide](../REGRESSION_TESTS.md).
- [Material inventory](../THIRD_PARTY_ASSETS.md).

Historical notes can describe older snapshots, missing research materials, or machine-specific observations. This guide defines the public distribution. Current source and dated verification entries take precedence over older prose.

## Validation and limitations

The portfolio changes documentation and distribution contents, not experiment behavior. The original runtime/Editor source and retained Unity assets are copied byte-for-byte from development revision `17a08d4`.

The preparation checks cover package exclusions, source provenance, retained Unity `.meta` pairs, Markdown targets, and credential-pattern detection. A separate validation record lists actual checks run for this snapshot. They do not establish the safety of older repository branches.

Quest tracking, physical-room calibration, comfort, complete asset restoration, external APIs, full Unity compilation, and end-to-end study behavior require their own verification. No user-study outcome or learning-effect claim is made.
