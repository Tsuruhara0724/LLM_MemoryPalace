# BirdView：VR 行动轨迹

## 记录范围

默认自动记录从**进入 VR 房间**到**VR 立即测试结束**的过程，包括等待 Start Learning、学习、复习和测试。
结果收据显示后的走动、桌面房间编辑及独立 Vignette Test 不在此记录范围内。
无需打开 BirdView 窗口，也无需打开家具 gaze 开关；Quest 构建同样会记录。

每帧检查实际头显相机的位置和追踪状态，默认以 **10 Hz** 保存轨迹。
坐标为 Unity **世界坐标，单位米**，俯视图用 **X/Z 平面，+Z 朝上**。
这条路线反映用户在虚拟房间中的头显水平运动，包含物理走动、摇杆移动及已有 walking gain 的效果，
并非真实房间地板上的身体中心路线。转头不会被当成移动方向。

`Physical Walking (Standing)` 现使用[固定教室校准与 Ghost 入场](PHYSICAL_ROOM_CALIBRATION.md)，
保持真实行走 1:1，禁用额外 walking gain 和摇杆位移。校准/入场/中断阶段分别标记为
`room_calibration`、`ghost_entry`、`physical_pause`；未校准或中断期间不连接有效轨迹。

在 `MemoryPalaceExperiment` Inspector 的 **Research: BirdView** 中可以设置：

| 设置 | 默认值 | 含义 |
| --- | --- | --- |
| Enable Bird View Recording | 开启 | 独立于家具 gaze 开关 |
| Bird View Sample Rate Hz | 10 | 保存频率，范围 2–30 Hz |
| Bird View Max Sample Gap | 0.25 s | 较长观测间隔不连线 |
| Bird View Discontinuity Distance | 1.5 m | 单帧水平位移超过该值视为位置跳变，不计作连续行走 |

参数在开始时固定，保存在 JSON 元数据中。暂停、失焦、头显摘下、追踪失效、VR rig 重建及位置跳变均会中断路径。
追踪恢复时开始新 segment，不跨缺失时间补画直线。恢复前只显示灰色的最后有效位置。
缺失样本的 CSV 坐标为空，而不是伪造 `(0,0,0)`。
Editor 中切换到 BirdView/Inspector 不会因 Game 视图失焦而中断，仍检查原生头显焦点和追踪状态。

## 打开研究者窗口

Unity 菜单：**Tools > Memory Palace > BirdView**。

- **Live**：查看当前 VR 会话。用户以圆表示，绿色圆和 START 标记起点，细线及箭头表示路线和移动方向。
- **Total view / Round 1 · Furniture / Round 2 · Spanish**：总览中第一轮家具指引为蓝色实线，第二轮西班牙语指引为橙色虚线，准备、补拍、复习和测试等其他阶段为灰色。虚线让两轮完全重合的部分仍可辨认。
  选择单轮后只显示该轮路线，第二轮单独查看时使用橙色实线；START R1/R2 与 LAST R1/R2 表示所选轮次的起点和当前回放时刻之前的最后位置。
  时间滑块仍使用整个 VR 会话的时间轴；滑块在第二轮开始前时，第二轮视图为空。
  旧记录没有轮次标签时仍能看总览，但不能可靠拆分两轮，窗口会提示；不会凭轨迹位置猜测轮次。
- 家具默认显示为带编号的 2D 俯视轮廓，右侧图例列出名称，避免窄家具上文字重叠。**Names on map** 可切回名称。
  优先根据运行时模型的实际渲染范围计算位置、尺寸和旋转。
  缺失模型时使用房间规格中的近似范围。地板和墙体提供房间边界，天花板不遮挡视图。
- 箭头取自位置变化，头部朝向另存为数据。静止时不生成新的移动箭头。
- 关闭 **Live** 可查看当前轨迹快照，拖动时间滑块或点击 **Replay** 按时间回放。
- **Load session JSON**：加载 PC 或 Quest 导出的 session JSON，包括家具布局和整段轨迹，不需要原来的场景仍在运行。
- **Save SVG**：保存当前视图，包括所选轮次；回放时可导出当前时刻之前的路线。
- **Clean path** 默认开启：只对显示路径做 8 cm 容差的折线简化，保留端点、明显转弯和追踪断点。
  关闭可查看原始采样线。JSON、轨迹 CSV 和原始路径距离不受影响。
- 路线上约每 2 m 标一个箭头，并抑制屏幕上相距不足 42 px 的重复箭头；**Arrows** 可以隐藏箭头。
- **Full route / Last 30 seconds / Last 60 seconds**：显示整段路线或回放时刻之前的最近一段，适合检查重复走动区域。
  起点仍标示整个会话或所选轮次的起点。SVG 使用同一套显示选项；自动导出采用完整、简化的总览。
- **Furniture gaze totals**：按总秒数排序展示每件家具在完整学习阶段的总注视时长、次数和当前是否被注视。
  未看过的家具保留 0；这个表不受轨迹轮次、回放滑块或最近时间范围影响。**Save totals CSV** 可单独保存当前汇总表。

这个窗口仅用于 Unity Editor 的研究者显示，不进入参与者头显画面。
Quest 独立运行时可在完成实验后取回 JSON，在 Editor 中回放，或直接打开导出的 SVG。

## 导出

复用现有实验结果导出时机和目录：PC 的项目根目录 `ExperimentExports/`，
Quest 的 `Application.persistentDataPath/ExperimentExports/`。
通常在立即测试结束时生成：

```text
session_<participant>_<timestamp>.json          # 原结果中新增 birdView
session_<participant>_<timestamp>_trajectory.csv
session_<participant>_<timestamp>_birdview.svg
```

SVG 是独立的矢量俯视图，可在浏览器打开、缩放或导入报告；JSON 用于保留完整记录和回放。
CSV 每个保存样本一行，包含 participant/session/room ID、相对时间、实验阶段、有效状态、segment ID、
XYZ 位置、头部朝向、水平移动方向、当时注视的家具 ID（可用时）及中断原因。
CSV 末尾新增 `learning_round`：`1` 为第一轮家具指引，`2` 为第二轮西班牙语指引，`0` 为其他阶段。
JSON 的 `birdView.schemaVersion` 为 `2`，新会话的 `recordsLearningRounds` 为 `true`，每个采样含 `learningRound`。
旧记录没有该标记，其 `0` 应理解为未分类，不能当成已确认的非学习阶段。
轮次切换会保留切换前后的采样；筛选只影响显示，不删改原始 JSON/CSV。

`birdView` 还包含 `layout`、`startedAtUtc`、`durationSeconds`、`validTrackingSeconds`、
`totalDistanceMeters`、`completed` 及采样配置。
路径距离根据有效的同一 segment 内保存点计算，包含头部水平小幅运动；低采样率可能低估弯曲路径。
窗口的 `m shown` 按当前轮次与时间范围计算，不跨被隐藏的样本连线；完整会话的 `totalDistanceMeters` 保持独立。
家具是简化的占地轮廓，不逐像素重建家具形状或桌腿间空隙。

为与家具注视记录对齐：

```text
BirdView 时间 = gaze 片段时间 + birdView.learningStartSeconds
```

`learningStartSeconds` 和 `learningEndSeconds` 标记 VR 时间轴中的学习区间；
未进入学习则为 `-1`。既有 gaze 仍只统计学习阶段，既有学习事件接口保持不变。

开始新会话会清零。VR rig 的中途重建不会清空已有轨迹。
这些文件随实验结果导出，不是崩溃恢复日志；强制终止尚未导出的实验不会自动留下完整结果。

## 验证与入口

**Tools > Memory Palace > Check BirdView Recording** 检查采样频率、世界坐标、转头与移动的区别、
暂停和跳变断线、实际家具尺寸及旋转、SVG/CSV/JSON、回放截断及覆盖准备/学习/测试的生命周期。
已加入 **Run Project Checks**。检查使用合成记录，不写入参与者实验目录。

2026-11-14 验证：Unity 6000.3.12f1 编译通过；BirdView 的 49 条断言、已有家具 gaze 的
65 条断言及完整项目回归检查均通过。已在 Editor 窗口查看合成轨迹的实际绘制结果。

合成预览位于外层工作区 `outputs/birdview-preview/`，不是实验结果。
仍需在实际 Quest 上验证佩戴状态、系统菜单中断、虚拟移动路径和设备导出。

2026-11-16 更新：增加显示简化、稀疏箭头、编号图例、最近时间视图和 gaze 总时长页。
Unity 编译通过；61 条 BirdView、72 条 gaze 和 104 条家具米制尺寸检查通过。
使用实际导出的 1,943 个轨迹采样、84 个注视片段和 14 件家具验证导入与汇总。
旧记录使用录制时的家具轮廓；之后修改 prefab 尺寸不会改变历史记录的布局。

代码入口：

- `Assets/Scripts/Runtime/MemoryPalaceExperimentController.BirdView.cs`：实验生命周期接入。
- `Assets/Scripts/Services/BirdViewRecorder.cs`：轨迹采样与 CSV。
- `Assets/Scripts/Services/BirdViewLayout.cs`：房间和家具俯视轮廓。
- `Assets/Scripts/Services/BirdViewDrawing.cs`：实时窗口与 SVG 共享的绘制逻辑。
- `Assets/Editor/BirdViewWindow.cs`：研究者窗口、导入和回放。
