# 家具资源下载来源

中文 | [English sharing version](FURNITURE_DOWNLOAD_SOURCES.en.md)

核对日期：2026-11-17。供协作者查找原始资源、核对许可及组织内共享方式。此前未确认的电视、门、窗和空调链接现已全部找到；落地灯与盆栽的来源也已由下载记录确认。

## 可分享的原始页面

| 家具 / 用途 | 资源及下载页面 | 作者 / 发布者 | 已核对的许可 |
| --- | --- | --- | --- |
| 床、椅子、桌子、衣柜、当前书架、沙发、马桶 | [Furniture Mega Pack - Free · Unity Asset Store](https://assetstore.unity.com/packages/3d/props/furniture/furniture-mega-pack-free-330002) | dlgames | Standard Unity Asset Store EULA；页面标价 FREE，License type 显示 Extension Asset |
| 电视 | [Modern Room LCD · Sketchfab](https://sketchfab.com/3d-models/modern-room-lcd-3d-model-e7d472aa33ad433e843aa81b5fc12c4c) | Areebacat123（显示名称：3D MODEL Available • Custom Orders 👍） | CC BY 4.0 |
| 门 | [Door · Sketchfab](https://sketchfab.com/3d-models/door-d6b9b84b78ae4462a6cf021b412085fe) | Arnau Rocher Alcayde | CC BY 4.0 |
| 窗 | [Window · Sketchfab](https://sketchfab.com/3d-models/window-4e596e7530d749068fa0aba2902b63df) | Yury Misiyuk / Tim0 | CC BY 4.0 |
| 空调 | [Air Conditioner · Sketchfab](https://sketchfab.com/3d-models/air-conditioner-02576ae5f86e4741808639e342012ee2) | youngchengray | CC BY 4.0 |
| 落地灯 | [PBR Floor Lamp (Free Download) · Sketchfab](https://sketchfab.com/3d-models/pbr-floor-lamp-free-download-083c9408b89949d8b201e8a1bb6ce41c) | Justin.Foley | CC BY 4.0 |
| 盆栽 | [Rhyzome Plant · Sketchfab](https://sketchfab.com/3d-models/rhyzome-plant-7191a1b935ac452987866573713e4da5) | Blizzy / jeffbas | CC BY 4.0 |
| 以前导入的书架，当前未使用 | [Bookshelf [CC0] · Sketchfab](https://sketchfab.com/3d-models/bookshelf-cc0-71af93b1d15f4f48ad836d36110626f7) | Crew Froebel / crufro | CC BY 4.0，标题中的 CC0 不代表实际许可 |

七项 Sketchfab 资源的官方 API 均返回 `license.url = http://creativecommons.org/licenses/by/4.0/` 和 `isDownloadable = true`。网页自动读取返回 403，许可核对使用的是公开官方 API；未重新下载模型文件。旧书架的本地 `license.txt` 也记录 CC-BY-4.0。

## 在组织内部如何共享

**Sketchfab 的上述 CC BY 4.0 模型：可以在实验室或组织内共享模型文件、修改和使用，也允许商业使用。** 分享时保留作者与来源、许可链接、提供的版权或许可说明，并说明修改情况；不能暗示原作者为项目背书，也不能再施加限制他人行使许可权利的条款或技术限制。此许可不按个人收取席位费。英文版附有署名模板。[CC BY 4.0 官方说明](https://creativecommons.org/licenses/by/4.0/)

**Unity 家具包：免费获取，仍受 Asset Store EULA 约束。** 允许按条款修改并集成到项目中；不等于可以把源模型作为独立资源包任意再分发。[Unity EULA 第 2.2 节](https://unity.com/legal/as-terms)

组织共享需区分许可类型：Unity 的 FAQ 说明，同一法律实体的普通资源可适用 Single Entity，跨实体有 Multi Entity 规则；Extension 则按使用者分配席位。这个具体家具包的页面当前显示 **Extension Asset**，因此不能直接承诺“一个人的下载覆盖整个实验室”。本项目交接建议每位使用者通过上面的免费页面自行获取资源并保留获取记录；若希望用一份组织许可覆盖所有人，应核对组织的实际许可/席位，必要时向 Unity 或发布者确认这个资源的分类。[Unity 许可与席位 FAQ](https://assetstore.unity.com/browse/eula-faq)

## 主家具包中当前使用的模型

下列路径以 `Assets/Furniture Mega Pack/FBX/` 为起点，由当前 Prefab 的 Unity AssetDatabase 依赖关系核对：

| 家具 | FBX |
| --- | --- |
| 床 | `Bed/Bed10.fbx`，另引用 `Cushion/Cushion25_28.fbx` |
| 椅子 | `Chair/Chair06.fbx` |
| 桌子 | `Table/Table49.fbx` |
| 衣柜 | `Closet/Closet07.fbx` |
| 书架 | `Closet/Closet16.fbx` |
| 沙发 | `Sofa/Sofa31.fbx` |
| 马桶 | `Bathroom/Toilet07.fbx` |

旧记录中的浴缸为主家具包的 BathTub03；当前 `bathtub.prefab` 已是项目内构建、调整比例的模型，没有外部 FBX 依赖。下载原始资源不会自动包含项目中调整过的 Prefab 比例和布局。

## 四项补充来源的核对记录

| 家具 | 当前本地来源（相对 `Assets/Resources/FurniturePrefabs/`） | 本地 / 原页面三角面数 |
| --- | --- | --- |
| 电视 | `modern-room-lcd-3d-model/source/room lcd.fbx` | 1176 / 1176 |
| 空调 | `dontuseAir_conditioner.fbx` | 2789 / 2789 |
| 门 | `dontuseDoor.fbx` | 1680 / 1680 |
| 窗 | `dontuse_Window_1.fbx` | 134 / 134 |

本机下载记录将 `door.zip`、`air-conditioner.zip`、`window.zip`、`modern-room-lcd-3d-model.zip` 的来源分别指向表中的模型页面，下载目标均为本项目家具目录；四个 FBX 的三角面数也与官方 API 一致。落地灯和盆栽有同样的下载记录。原 ZIP 已不存在，未作原始 ZIP 文件的哈希比较。

可复核的作者、模型 ID、许可链接、API 地址、当前本地文件 SHA-256 及精简下载记录保存在 [FURNITURE_SOURCE_EVIDENCE.json](FURNITURE_SOURCE_EVIDENCE.json)，其中不含浏览器数据库或无关浏览记录。主家具包由 `.fbx.meta` 的 `AssetOrigin` 确认产品 ID `330002`、名称和版本 `1.0`。

本表补充 2026-10-28 的 `THIRD_PARTY_ASSETS.md`：旧文将主家具包称为“商业家具”，但本次依据导入元数据确认其准确产品是 **Furniture Mega Pack - Free（dlgames，330002）**。旧文中的浴缸依赖也已随模型更新发生变化。
