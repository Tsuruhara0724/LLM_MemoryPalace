# Word Images

The runtime loads local images using `Resources.Load<Texture2D>("WordImages/{word}")`. Keep lowercase Spanish filenames, including accents, such as `estrella.png`. `WordImageCatalog` normalizes case/spacing and invalid filename characters.

If a word image is absent, the loader tries `_placeholder.png`. If that is absent too, the controller uses a programmatic blank image for development. A blank or placeholder is not an approved research stimulus.

The original README recorded 10/32 formal-pool images and 22 candidates awaiting addition. That was a historical preparation status, not a verified count for this checkout. The shared development snapshot excludes word-image PNGs; verify locally restored images against the frozen study materials.

Keep the [source/attribution record](ATTRIBUTION.md) with the assets. It includes OpenMoji attribution and local replacements whose source records are pending. The broader [asset inventory](../../../Docs/THIRD_PARTY_ASSETS.md#gaps-in-word-image-records) preserves the later historical 47-image audit, licensing gaps, and sharing exclusions; the old coverage statements do not establish current provenance.

Replacement images must keep their Spanish resource names and update attribution with creator, source page/direct asset URL, license, acquisition details, and local edits. Preserve approved formal stimuli unless an explicit task changes them.
