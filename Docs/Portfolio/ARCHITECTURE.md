# Architecture overview

Project overview (`../../README.md`; omitted from this snapshot) · [Source tour](SOURCE_TOUR.md) · [Setup](SETUP.md)

The application uses one main `MemoryPalaceExperimentController` MonoBehaviour, split into partial files that share state. The split organizes concerns; it is not a set of independently deployed services. Data contracts and provider/media adapters live in separate source directories.

```mermaid
flowchart TD
    UI[Desktop preparation / uGUI] <--> Controller[Experiment controller and partials]
    VR[Quest tracking and world-space UI] <--> Controller
    Models[Experiment / room / session data] <--> Controller
    Controller --> Stories[Story prompts and LLM adapter]
    Controller --> Speech[Prepared word audio / speech services]
    Controller --> Research[BirdView / gaze / exposure recording]
    Controller --> Package[PC-to-Quest session package]
    Controller --> Export[JSON / CSV export]
    Export --> Web[Python delayed assessment]
```

## Data and behavior

- The four experiment conditions encode room authorship and story authorship independently.
- Vocabulary, stories, furniture anchors, and assessment records travel through explicit session models.
- Desktop setup and VR interaction use the same orchestration. Scene Inspector values and serialized references can override C# defaults.
- Story generation uses Unity requests and coroutines. Service names reflect the project's evolution; inspect the actual provider configuration before assuming a particular backend.
- Physical-room calibration and tracking interruptions are separate from virtual furniture selection and learning-card placement.
- JSON/CSV exports and the delayed-test service connect study stages without shipping real participant records in this snapshot.

## Tradeoffs and limits

The controller remains large, and its partials share private state. This is an implementation tradeoff, not a claim of cleanly decoupled architecture. Source checks use reflection in places, so changing members requires inspecting the partials and Editor checks together.

Offline validation cannot establish headset comfort, physical-space alignment, real tracking behavior, external API availability, or learning efficacy. Historical development notes are retained for context; the public-snapshot [setup guide](SETUP.md) governs this distribution's scope.
