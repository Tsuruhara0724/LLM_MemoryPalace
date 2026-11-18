# Furniture assets: downloads and licenses

English | [中文](FURNITURE_DOWNLOAD_SOURCES.md)

Verified on 17 November 2026. This list identifies the furniture used in the Memory Palace VR project and explains the practical requirements for sharing it within a lab or organization.

## Original asset pages

| Used for | Original download page | Creator / publisher | License |
| --- | --- | --- | --- |
| Bed, chair, desk, wardrobe, current bookshelf, sofa, toilet | [Furniture Mega Pack - Free](https://assetstore.unity.com/packages/3d/props/furniture/furniture-mega-pack-free-330002) | dlgames | Standard Unity Asset Store EULA; listing currently shows **Extension Asset** |
| Television | [Modern Room LCD](https://sketchfab.com/3d-models/modern-room-lcd-3d-model-e7d472aa33ad433e843aa81b5fc12c4c) | [Areebacat123](https://sketchfab.com/Areebacat123); display name: 3D MODEL Available • Custom Orders 👍 | CC BY 4.0 |
| Door | [Door](https://sketchfab.com/3d-models/door-d6b9b84b78ae4462a6cf021b412085fe) | [Arnau Rocher Alcayde](https://sketchfab.com/ArnauRocherAlcayde) | CC BY 4.0 |
| Window | [Window](https://sketchfab.com/3d-models/window-4e596e7530d749068fa0aba2902b63df) | [Yury Misiyuk / Tim0](https://sketchfab.com/Tim0) | CC BY 4.0 |
| Air conditioner | [Air Conditioner](https://sketchfab.com/3d-models/air-conditioner-02576ae5f86e4741808639e342012ee2) | [youngchengray](https://sketchfab.com/youngchengray) | CC BY 4.0 |
  | Floor lamp | [PBR Floor Lamp (Free Download)](https://sketchfab.com/3d-models/pbr-floor-lamp-free-download-083c9408b89949d8b201e8a1bb6ce41c) | [Justin.Foley](https://sketchfab.com/Justin.Foley) | CC BY 4.0 |
| Plant | [Rhyzome Plant](https://sketchfab.com/3d-models/rhyzome-plant-7191a1b935ac452987866573713e4da5) | [Blizzy / jeffbas](https://sketchfab.com/jeffbas) | CC BY 4.0 |
| Previously imported bookshelf; not the current bookshelf | [Bookshelf [CC0]](https://sketchfab.com/3d-models/bookshelf-cc0-71af93b1d15f4f48ad836d36110626f7) | [Crew Froebel / crufro](https://sketchfab.com/crufro) | **CC BY 4.0**, despite the model title |

The Unity pack is currently free. All seven Sketchfab records currently report CC BY 4.0 and `isDownloadable: true` in Sketchfab's official public API. The old bookshelf's bundled `license.txt` also specifies CC BY 4.0. No model was re-downloaded during this check.

## Can we share these within the organization?

**The listed CC BY 4.0 models can be copied, shared, modified and used within the organization, including commercially.** There is no per-user seat fee under this license. When sharing, preserve the creator credit, source and license links, supplied notices, and a description of changes. Do not imply the creator endorses your project or impose extra legal or technical restrictions on the licensed material. These conditions also apply when distributing the files outside the organization. See the [official CC BY 4.0 summary](https://creativecommons.org/licenses/by/4.0/) and [full license](https://creativecommons.org/licenses/by/4.0/legalcode.en).

**The Unity pack follows different rules.** Its EULA permits qualifying use and modification within a larger project, including distribution embedded in that project; it does not grant unrestricted redistribution of a standalone asset collection. See [Unity EULA, section 2.2](https://unity.com/legal/as-terms).

Unity's [official licensing FAQ](https://assetstore.unity.com/browse/eula-faq) distinguishes Single Entity, Multi Entity and Extension licenses. Ordinary Single Entity coverage concerns one legal entity; Extension assets require a seat for each user. This particular pack currently displays **Extension Asset**, even though it contains 3D furniture. We therefore cannot assume that one person's acquisition covers the entire lab. The practical handoff is for each user to acquire the free pack directly and retain that record. If relying on a shared organizational entitlement instead, verify its seats and the listing's classification with Unity or the publisher.

## Attribution when sharing the Sketchfab models

Keep the asset table above, its author/source links, the CC BY 4.0 link, and any supplied notices with the shared files. Add an accurate change note for each model, for example:

> “Door” by Arnau Rocher Alcayde, from [Sketchfab](https://sketchfab.com/3d-models/door-d6b9b84b78ae4462a6cf021b412085fe), licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: [describe the modifications in the shared copy, or state “none” if unchanged].

Replace the bracketed change note before distributing. Apply the same pattern to the other models using the creators and links in the table.

## Project-specific details

The Unity pack's local import metadata identifies product **330002**, version **1.0**. Current model selections are Bed10, Cushion25_28, Chair06, Table49, Closet07, Closet16, Sofa31 and Toilet07. Their paths are listed in the Chinese companion document.

The current bathtub is constructed within the project and has no external FBX dependency. An older version used BathTub03 from the pack. Downloading the originals does not reproduce the project's adjusted prefab dimensions, materials and room layout automatically.

## How the sources were verified

Project-specific download records connect the six current Sketchfab models to these exact model pages and to archives downloaded into the project's furniture directory. For the television, door, window and air conditioner, local FBX triangle counts also match the official model metadata: 1176, 1680, 134 and 2789 respectively. The old bookshelf includes its original URL in `license.txt`.

Author and license fields were checked through `https://api.sketchfab.com/v3/models/{model_id}` because automated access to the model webpages returned 403. The original ZIPs are no longer present, so no archive hash comparison was performed. A compact [source and license evidence file](FURNITURE_SOURCE_EVIDENCE.json) records the public API URLs, license fields, local file hashes and project-related download evidence. It excludes browser databases and unrelated history.

This updated list supersedes the furniture-source gaps in the older `THIRD_PARTY_ASSETS.md` / `.en.md` audit. That audit described the main pack as commercial furniture; the exact installed product is **Furniture Mega Pack - Free**, still subject to the Asset Store EULA.
