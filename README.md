# LLM Memory Palace

A Unity desktop / Quest project for Spanish vocabulary-learning research. Participants create or familiarize themselves with a room, write or select an English story, assign eight screened target words to furniture, and complete VR learning and assessments.

The study design is **Self room / Example room × Self story / LLM story**, a 2 × 2 experiment. Older three-condition or 20-minute protocols are not instructions for this version.

## Start here

1. Open the project directory containing `Assets`, `Packages`, and `ProjectSettings` in Unity Hub with **Unity 6000.3.12f1**. Quest builds require the matching Android Build Support, SDK/NDK, and OpenJDK.
2. Open `Assets/Scenes/SampleScene.unity`, wait for import and compilation, and inspect the Console.
3. Follow the [setup and study guide](Docs/Onboarding/README.md) for services, configuration, study operations, tuning, checks, and builds.

Desktop UI and Builder work can begin before online services are configured. A complete study needs approved materials, prepared word audio, and the required story/speech configuration. Development fallbacks are not equivalent research stimuli.

## Documentation

| Document | Purpose |
| --- | --- |
| [Regression tests](Docs/REGRESSION_TESTS.md) | One-command checks against the original-source-code baseline and the manual Quest acceptance checklist. |
| [To be implemented](Docs/TO_BE_IMPLEMENTED.md) | Planned physical walking, physical Builder bounds, world-anchored billboard panels, controller UI, and headset build/session handoff; these changes have not shipped. |
| [Setup and study guide](Docs/Onboarding/README.md) | Consolidated onboarding, service startup, credentials, participant flow, PC/Quest transfer, tuning, testing, builds, and handoff. |
| [Architecture walkthrough](Docs/Onboarding/ARCHITECTURE.md) | Current runtime flow, source navigation, services, data contracts, and Unity CLI. |
| [Agent working guide](AGENTS.md) | Editing constraints, source map, and validation rules. |
| [Third-party assets](Docs/THIRD_PARTY_ASSETS.md) | Detailed provenance, licensing gaps, restoration, and sharing exclusions. |
| [Editable scene UI](Assets/Scenes/EditableSceneUI_README.md) | Canvas editing, templates, binding names, and rebaking. |
| [Delayed-test application](Tools/DelayedTestWeb/README.md) | Follow-up testing, server options, and result files. |

The former developer guide and startup guide have been consolidated into the setup and study guide.

## Sharing

Use a reviewed source package. The old collaboration exporter/checker are absent from this checkout; obtain reviewed tooling or a reviewed package from the maintainer. A normal ZIP does not perform their filtering or checks.

Keep credentials, participant content, session packages, results, snapshots, speech caches, and Git history out of shared source. The original research repository's history contains older participant data; this clean development snapshot does not import that history. Ignored Resources configuration can still be embedded in builds.

Preserve required notices and review the [asset inventory](Docs/THIRD_PARTY_ASSETS.md) before restoring or sharing furniture, word images, or prepared audio. Its historical image counts describe the original inventory, not the files currently installed here.
