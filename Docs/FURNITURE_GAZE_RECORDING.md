# 家具注视记录 / Furniture head-gaze recording

## 测量定义

记录的是 **head gaze（头显相机中心朝向）**，不是眼动追踪或视觉注意力的直接测量。
VR 学习开始后，每帧在 `LateUpdate` 以实际 `runtimeCamera` 的世界位置和前方方向发射射线。
同一时刻最多记录一件家具，命中子 Collider 时归并到家具的稳定 `anchorId`。

复用现有贴合家具模型的 Collider，不修改 prefab、不新增大包围盒、不更改物理碰撞设置。
也支持已登记家具的 trigger collider。墙壁、前方家具和可见学习 UI 会阻挡后方家具的计时；
检测独立于单词绑定、点击选中、2.2 m 交互距离和故事播放顺序。
全部家具都进入列表，未看过的家具保留 `0`。

UI 使用可见 Graphic 的矩形判断遮挡，包括手柄 HUD、图片、学习卡片、拍照预览和闪光。
`raycastTarget=false` 的可见图形也会遮挡；禁用/透明图形不会。
这是矩形级近似，不逐像素判断图片透明区域、文字间隙或 UI mask 裁剪。
射线命中仍受模型 Collider 精度影响；Unity 不报告起点位于 Collider 内部时对该 Collider 的普通射线命中。

## 使用

1. 按原流程进入 VR 学习，点击 **Start Learning** 后自动开始记录。
2. 选中 `MemoryPalaceExperiment`，展开 Inspector 的 **Research: Furniture Head Gaze**。
   `Vr Furniture Gaze > Summaries` 显示每件家具的 `isLooking`、累计秒数和连续注视次数。
   `Segments` 显示每个连续片段。
3. 打开 Scene 视图的 Gizmos 可查看调试射线：青色表示命中家具，灰色表示未计入家具。
   不创建参与者可见的 LineRenderer。若 Game 视图启用了开发用 Gizmos，也可能显示调试线；正式运行请关闭。
4. 按原实验流程完成并导出。无需额外手动给家具添加组件。

研究者也可打开 **Tools > Memory Palace > BirdView > Furniture gaze totals**：
直接查看每件家具完整学习阶段的累计秒数、连续注视次数和当前注视状态，按总时长降序排列。
加载导出的 JSON 后同样可查看。此表不受 BirdView 回放时间或最近 30/60 秒过滤影响。
**Save totals CSV** 导出当前表格（session ID、家具 ID、名称、总秒数、次数）；
自动实验导出的 totals CSV 还包括 participant、condition、room 和追踪元数据。

配置默认值：启用记录；射线最长 **100 m**；相邻有效样本间隔超过 **0.25 s** 时中断连续性。
距离与最大采样间隔在开始时固定，并写入记录元数据。

## 时间与数据

以开始学习时的 `Time.realtimeSinceStartupAsDouble` 为零点，保存双精度秒数。
有效的相邻样本采用前一个目标持有区间：`[前一帧时间, 当前帧时间)`。
切换目标时结束上一片段并开始下一片段，避免重复分配时间。
没有最短停留阈值；极短/零时长片段也保留，`lookCount` 不是眼动 fixation 数量。

等待 Start、测试阶段和新 session 不累计旧数据。应用暂停/失焦、`timeScale=0`、
追踪失效以及 Meta 头显摘下/系统界面失焦时中断；恢复后重新开始片段。
对于非 Meta XR，使用运行时可提供的头部追踪和佩戴状态。无法得到有效位姿时不伪造数据。
失效时只保留到最后一个有效样本，较长帧间隔也不补算，因此数据是保守的离散采样估计。
结束学习会结算有效尾段。`validTrackingSeconds` 包含有效追踪时看空白/UI 的时间，
所以家具时长总和应小于等于该值；`elapsedSeconds` 包含暂停间隔，适合未来轨迹对齐。

JSON 在原 `ExperimentSessionExport` 中新增：

- `furnitureGazeRecording`：版本、测量方式、UTC 开始时间、时钟、是否开始/正常完成、有效追踪时长与配置。
- `furnitureGazeSummaries`：`anchorId`、`furnitureLabel`、`modelKey`、`isLooking`、`totalLookingSeconds`、`lookCount`。
- `furnitureGazeSegments`：`anchorId`、`startSeconds`、`endSeconds`、`durationSeconds`、`endReason`。

原结果导出旁保存以下 UTF-8 CSV（相同 session 文件前缀）：

```text
session_<participant>_<timestamp>_furniture_gaze_totals.csv    # 每件家具一行，完整学习阶段累计
session_<participant>_<timestamp>_furniture_gaze.csv           # 保留旧文件名，与 totals 内容一致
session_<participant>_<timestamp>_furniture_gaze_segments.csv  # 每个连续片段一行
```

每行有 participant/session/condition/room 标识。PC 路径为项目根目录的 `ExperimentExports/`；
Quest 路径为 `Application.persistentDataPath/ExperimentExports/`。
数据随现有结果导出流程写盘，通常在立即测试完成时；这是会话结果记录，不是崩溃恢复日志。
中途导出是独立快照，不会使当前片段断开。未开始的记录可通过 `started=false` 与有效的零注视记录区分。

`totalLookingSeconds` / CSV 的 `total_looking_seconds` 是该 `anchorId` 所有有效片段
`durationSeconds` 的和；`lookCount` 是片段数。运行时增量累加，导出和导入时从片段重建核对。
同名但不同 ID 的家具分别统计，未看过的家具仍保留 0，追踪丢失间隔不计入。
旧记录即使只有片段，也可在 BirdView 导入时恢复汇总；家具名称和未访问项由录制布局补齐。

## BirdView 对接

BirdView 已实现，使用更宽的“VR 房间进入到测试结束”记录范围，详见 [BirdView 使用说明](BIRDVIEW_RECORDING.md)。
以下学习阶段事件保持兼容：

- `VrStudyRecordingStarted(RoomSpecDefinition)`：开始时的房间数据副本，含全部家具位置、旋转、尺寸及模型 key，可用于俯视 2D 布局。
- `VrStudyPoseSampled(VrStudyPoseSample)`：与 gaze 共用的时间、世界位置、朝向、追踪有效性、连续性和当前家具 ID。
- `VrStudyRecordingEnded(double)`：学习记录结束时间。

BirdView 共用头部位姿有效性判断，并保存学习开始时在 VR 时间轴中的偏移。
`birdView.learningStartSeconds + gaze 片段时间` 可与轨迹样本对齐。
BirdView 开关独立于 gaze，移动方向由水平位移计算。既有事件仍随家具研究记录的
Start Learning 生命周期触发；订阅方应在记录开始前挂接并在销毁时解除订阅。

## 验证

菜单 **Tools > Memory Palace > Check Furniture Gaze Recording**：
确定性时长、跨家具切换与回访、未访问家具、暂停/追踪中断/长帧、片段汇总一致性、JSON/CSV、
墙壁遮挡、子 Collider、trigger、射线缓冲扩容、UI 遮挡和生命周期事件。
此检查也包含在 **Run Project Checks** 中，需在非 Play 模式运行。

2026-11-13 验证：Unity 6000.3.12f1 编译通过；家具注视的 65 条断言及完整
`ProjectQualityChecks.Run()` 均通过。检查在当前 Editor 中运行，未进入 Play Mode。

仍需实际 Quest 验证：佩戴/摘下头显、系统菜单、学习卡片和手柄 HUD 遮挡、长时间学习性能，
以及从设备取回导出文件。Editor 离线检查不证明实际硬件追踪行为。

2026-11-16 更新：72 条 gaze 检查通过；包括多次回访累加、同名不同 ID、零访问家具、
片段重建、无效时长过滤及旧数据恢复。实际记录的 14 个汇总值与 84 个片段之和一致（CSV 按 6 位小数输出）。

实现入口：

- `Assets/Scripts/Runtime/MemoryPalaceExperimentController.VrResearch.cs`
- `Assets/Scripts/Services/FurnitureGazeRecorder.cs`
- `Assets/Scripts/Services/FurnitureGazeRaycaster.cs`
- `Assets/Scripts/Data/FurnitureGazeModels.cs`
