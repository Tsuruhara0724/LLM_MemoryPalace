<p align="center"><img src="Docs/Portfolio/overview.svg" alt="Memory Palace: spatial cues, mnemonic stories and VR learning" width="100%"></p>

# LLM Memory Palace

**A Unity / Meta Quest research prototype connecting spatial memory, LLM-generated stories, and vocabulary learning.**

[日本語](README.ja.md) · [Architecture](Docs/Portfolio/ARCHITECTURE.md) · [Source tour](Docs/Portfolio/SOURCE_TOUR.md) · [Setup](Docs/Portfolio/SETUP.md) · [Credits](CREDITS.md)

Memory Palace turns a virtual room into a vocabulary-learning environment. Participants build or explore a room, associate eight unfamiliar Spanish words with furniture, and use English mnemonic stories as retrieval cues during VR learning.

The research application supports a **2 × 2 design: Self room / Example room × Self story / LLM story**. It connects desktop preparation, VR interaction, immediate assessment, and a separate delayed-test web application.

## What the system does

| Capability | Implementation |
| --- | --- |
| Room creation | Desktop furniture placement and prepared-room exploration |
| Personalized learning material | Vocabulary screening, participant-written stories or generated story candidates, and word-to-furniture assignments |
| VR interaction | Furniture selection, world-space learning cards, controller UI, and standing / seated study modes |
| Spatial alignment | Measured room bounds, controller-based calibration, and physical-walking support |
| Research instrumentation | BirdView trajectories, learning-round comparison, gaze instrumentation, and session exports |
| Assessment | Immediate responses and timing, JSON/CSV export, and a Python delayed-test application |

Features above describe source implementation. **Quest acceptance remains incomplete**, and this repository makes no claim of proven learning improvement. See [validation and limitations](Docs/Portfolio/SETUP.md#validation-and-limitations).

## Participant journey

```mermaid
flowchart LR
    A[Build or explore room] --> B[Screen vocabulary]
    B --> C[Write or generate stories]
    C --> D[Assign words to furniture]
    D --> E[Learn in VR]
    E --> F[Immediate assessment]
    F --> G[Export and delayed test]
```

The header illustration is a conceptual diagram, not an application screenshot. This snapshot ships source and documentation; it does not include a recorded demo or a ready-to-install APK.

## Engineering highlights

- **One study pipeline across desktop and VR.** Room preparation, story generation, learning, and assessment share explicit experiment data models and session contracts.
- **Spatially associated content.** Vocabulary and mnemonic segments are mapped to stable furniture anchors and presented through world-space VR UI.
- **Configurable generation and speech.** Story validation and provider adapters are separate from the experiment orchestration; vocabulary clips and configured speech services support audio presentation.
- **Research observability.** Trajectories, tracking discontinuities, learning exposure, responses, and exports support inspection of a session rather than relying only on a final score.
- **Offline checks and manual acceptance.** Editor checks cover experiment invariants and data contracts; headset tracking, comfort, rendering, and real-room behavior require separate acceptance.

## Technology

**Unity 6000.3.12f1 · C# · URP · uGUI · Meta XR SDK · OpenXR · Python · JSON / CSV**

Dependencies are pinned in [Packages/manifest.json](Packages/manifest.json). Start with the [architecture overview](Docs/Portfolio/ARCHITECTURE.md), then use the [guided source tour](Docs/Portfolio/SOURCE_TOUR.md) to inspect the implementation.

## My work and collaboration

Maintained by [Tsuruhara0724](https://github.com/Tsuruhara0724), with development contributions from [JeanLuc Gaffud (JL)](https://github.com/JeanLucGaffud) and other contributors acknowledged in [CREDITS.md](CREDITS.md).

Work recorded under Tsuruhara0724 includes room-builder constraints, VR controls and calibration integration, BirdView recording and learning-round comparison, research workflow and exposure-timing updates, delayed-test adaptations, and generation-prompt updates. These describe contribution areas in a shared codebase, not exclusive authorship of each subsystem. [Contribution context and version provenance](CREDITS.md) retain the distinction.

## Getting started

```bash
git clone --branch portfolio --single-branch https://github.com/Tsuruhara0724/LLM_MemoryPalace.git
```

Open the cloned folder in Unity Hub using **Unity 6000.3.12f1**. Read the [public-snapshot setup guide](Docs/Portfolio/SETUP.md) before opening `Assets/Scenes/SampleScene.unity`.

This is a **filtered source showcase**, not the complete research deployment. Licensed or unverified art, formal word pictures/audio, credentials, and participant records are omitted. Some scene/prefab references therefore need authorized assets restored or local rebuilding before an end-to-end session. The separate [delayed-test application](Tools/DelayedTestWeb/README.md) includes synthetic test fixtures.

## Repository scope

`portfolio` is an independent snapshot of development revision `17a08d4`, prepared on **2026-11-23**, with documentation and packaging changes. It has no parent development commits. Existing development branches are maintained separately; this branch is not intended to be merged back into them.

[Snapshot provenance](PORTFOLIO_PROVENANCE.json) · [Sharing boundaries](SHARING_NOTES.md) · [Third-party notices](Docs/THIRD_PARTY_ASSETS.md)

The snapshot excludes old research history. Other branches in the same GitHub repository remain accessible; this does not certify the entire repository or its historical objects as anonymized.
