# Furniture Prefab Replacement

Put replacement furniture prefabs here using the same file name as the room anchor `modelKey`.

Examples:

- `bed.prefab`
- `wardrobe.prefab`
- `desk.prefab`
- `chair.prefab`
- `bookshelf.prefab`
- `bathtub.prefab`
- `sofa.prefab`
- `television.prefab`
- `air_conditioner.prefab`
- `window.prefab`
- `door.prefab`
- `lamp.prefab`
- `plant.prefab`
- `toilet.prefab`

If a prefab is missing, the runtime uses the built-in low-poly procedural model.

Recommended prefab convention:

- Front faces local `-Z`, matching the current low-poly fallback.
- Keep any source-axis correction and import-unit conversion on the prefab root; runtime preserves its rotation and scale.
- Scene position saved on the prefab root is ignored.
- Runtime uses the prefab root's authored rotation and scale without automatic resizing.
- Runtime aligns floor furniture to the floor and wall furniture to the wall without changing its proportions.
- Adjust each replacement's uniform size in the Prefab Inspector if needed.

Meter-scale baseline (1 Unity unit = 1 meter; each Builder floor tile is 1 x 1 m).
This collaboration checkout excludes the dependent commercial furniture models. The table
records their measured target sizes, not a claim that those assets are installed here. The
included procedural bathtub is sized to the same target envelope. After restoring authorized
replacement prefabs locally, run **Tools > Memory Palace > Apply Meter Sizes To Installed Furniture**
outside Play Mode to apply the target sizes. Missing/unusable prefabs are skipped; no model
assets are downloaded or redistributed. This explicit action changes prefab root scales while
preserving their rotations and GUIDs, and can intentionally adjust axes (for example the sofa).

Sizes below are mesh bounds after the prefab's root scale and source-axis correction.
The Builder reads those bounds for the preview box, anchor size, floor alignment, and full-cell
placement reservation. It rounds the X/Z dimensions up to whole cells and swaps them on a
90-degree rotation. The colored box shows the actual object size, not the rounded reservation.
Changing a prefab's root scale updates its Builder dimensions too; restart Play Mode after
editing nested mesh geometry. Prefer uniform scaling to preserve source proportions; the sofa
is intentionally shortened to 1.50 m while retaining its height and using a 0.85 m depth.

| Prefab | Visible size X x Y x Z (m) | Size reference |
| --- | --- | --- |
| Door | `1.002 x 2.100 x 0.187` | 2.10 m height |
| Bed | `1.179 x 0.712 x 1.800` | 1.80 m total length, including frame |
| Wardrobe | `1.374 x 1.800 x 0.629` | 1.80 m height |
| Desk | `1.256 x 0.750 x 0.623` | 0.75 m height |
| Chair | `1.000 x 1.265 x 0.750` | 1.00 m horizontal long side; source proportions preserved |
| Bookshelf | `0.885 x 1.800 x 0.719` | 1.80 m height |
| Bathtub | `1.700 x 0.592 x 0.771` | 1.70 m length |
| Sofa | `1.500 x 0.810 x 0.850` | 1.50 m length, 0.85 m depth; height retained |
| Television | `1.220 x 0.717 x 0.120` | 1.22 m width |
| Air Conditioner | `0.900 x 0.232 x 0.200` | 0.90 m width |
| Window | `1.200 x 1.259 x 0.068` | 1.20 m width |
| Floor Lamp | `0.428 x 1.650 x 0.428` | 1.65 m height |
| Plant | `0.645 x 1.200 x 0.660` | 1.20 m height |
| Toilet | `0.357 x 0.800 x 0.632` | 0.80 m cistern height |

Player scale uses the same meters. Eye height and its UI/Inspector calibration retain their
existing behavior and defaults; furniture scaling does not change eye height.
Head/controller movement and tracking-space transforms remain unscaled.
Shoes default to 0.10 m wide, 0.07 m high, and
0.26 m heel-to-toe, with centers 0.20 m apart; `VR Walking Shoe Size` is editable on the controller.
The joystick movement capsule has a 0.24 m radius; its bottom follows the floor and its top
follows eye height plus 0.10 m. Visible feet are illustrative, not foot-tracked.

Shared prefab size changes also affect existing Example rooms and saved room geometry;
reopen a self-room in Builder and check placements before reusing it. Room JSON layout,
IDs and prefab GUIDs are unchanged. These references are plausible study-room sizes,
not measurements of a specific participant or their real furniture.
