# Editable scene UI

The scene uses uGUI bindings over the same experiment controller. Desktop stages and overlays are linked to project-authored prefabs under `Assets/Prefabs/UI/`.

Keep control GameObject names unique and preserve their binding names. Edit the matching prefab or apply instance overrides intentionally. Rebaking the legacy UI replaces scene-authored changes; it is not a routine refresh step.

The filtered portfolio omits visual materials referenced by some scene/prefab instances. See the [public setup guide](../../Docs/Portfolio/SETUP.md) before running or rebuilding UI.
