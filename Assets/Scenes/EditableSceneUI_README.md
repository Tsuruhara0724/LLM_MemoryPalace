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

The current click-to-learn card is generated separately at runtime; see [the developer guide](../../Docs/DEVELOPER_GUIDE.md#ui).

## Rebaking

**Tools > Memory Palace > Bake Legacy UI Into SampleScene** reads the legacy UI specification and replaces the entire `EditableSceneUI`. It does not run automatically after script refresh, to avoid overwriting manual edits.

## Fallback

Disable **Use Editable Scene UI** on `MemoryPalaceExperimentController` to use the legacy OnGUI interface. The original research repository's historical rollback tag is `pre-scene-ui-migration-20260831`; that history is not included in this clean repository.

Existing scripts still own stage transitions, room validation, JSON, LLM requests, images, TTS, VR input, scoring, and exports. The Canvas stores editable display and interaction controls.
