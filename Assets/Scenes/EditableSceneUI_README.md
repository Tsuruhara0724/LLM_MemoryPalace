# Editable Canvas Baked from the Original UI

The Canvas in `SampleScene` is not a separate redesign. The editor baker creates UGUI controls using the original `MemoryPalaceExperimentController.OnGUI` colors, dimensions, text order, and stage structure, then saves them in the scene.

- `EditableSceneUI`: desktop Canvas, the original 11 stages, and overlays.
- `EditableWorldSpaceUiTemplates`: HMD Ready, Study Panel, Persistent HUD, Word Image HUD, and Recall Panel.

## Editing

1. Select `EditableSceneUI` in Hierarchy.
2. Choose a stage under **Stage Preview** in the **Memory Palace Scene UI View** Inspector.
3. Adjust child RectTransforms, Layout Groups, Text, Image, Button, InputField, Slider, or ScrollRect components.
4. Use **World-space / HMD Template Preview** to display and position HMD templates.
5. Save `SampleScene`.

Controls bind to experiment logic by unique GameObject names. Positions, sizes, anchors, fonts, colors, images, and layout components can change; control names must remain stable. Use **Validate Unique Control Names** to find duplicates.

The focused click-to-learn card is instantiated from [VrStudyPanel.prefab](../Resources/UI/VrStudyPanel.prefab). Edit its LearningCard children directly in Prefab Mode. [VrStudyPanelView](../Scripts/Runtime/VrStudyPanelView.cs) owns serialized text/image/button references and supports both UI buttons and the existing Quest physics ray. Preserve its assigned references and button colliders when editing.

The controller's **VR Furniture Learning Panel > Vr Study Panel Prefab** field accepts that view component or a customized prefab variant. An unassigned field falls back to Resources/UI/VrStudyPanel. Runtime creates an independent instance and binds study actions; editing the prefab does not require rebaking EditableSceneUI. The world-space card opens 0.5 m in front of the selected furniture at a fixed height of 1 m and turns toward the viewer while staying in place. See [the setup and study guide](../../Docs/Onboarding/README.md#editable-ui).

## General VR study prefabs

- [VrStudyHud.prefab](../Resources/UI/VrStudyHud.prefab) contains the method-of-loci timer, learning/review controls, route progress track, subtitles, and next-step instruction overlay. Its [VrStudyHudView](../Scripts/Runtime/VrStudyHudView.cs) stores the UI references and binds the existing controller-ray actions.
- [VrStudyStartGate.prefab](../Resources/UI/VrStudyStartGate.prefab) contains the Ready/Start learning UI, with [VrStudyStartGateView](../Scripts/Runtime/VrStudyStartGateView.cs) binding its instruction text, runtime revision, and Start action.

Edit these assets in Prefab Mode. The controller exposes **VR General Study UI > Vr Study Hud Prefab / Vr Study Start Gate Prefab** for custom variants; unassigned fields load the defaults from Resources/UI. The old scene HUD/Ready templates remain for legacy authoring compatibility, but runtime uses these prefabs. Runtime adds pointer adapters and session-sized progress separators; retain authored button/progress colliders and assigned references. The default HUD keeps its existing camera-relative pose; controller attachment remains planned work.

Run **Tools > Memory Palace > Check General VR Study UI** outside Play Mode after editing. It is also included in **Run Project Checks**. This validates binding and phase interactions; headset readability/tracking still need headset checks.

## Rebaking

**Tools > Memory Palace > Bake Legacy UI Into SampleScene** reads the legacy UI specification and replaces the entire `EditableSceneUI`. It does not run automatically after script refresh, to avoid overwriting manual edits.

## Fallback

Disable **Use Editable Scene UI** on `MemoryPalaceExperimentController` to use the legacy OnGUI interface. The original research repository's historical rollback tag is `pre-scene-ui-migration-20260831`; that history is not included in this clean repository.

Existing scripts still own stage transitions, room validation, JSON, LLM requests, images, TTS, VR input, scoring, and exports. The Canvas stores editable display and interaction controls.
