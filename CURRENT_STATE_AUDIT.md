# CURRENT_STATE_AUDIT — Rescue Works（任务 T01 / 阶段 S0）

| 项 | 值 |
|---|---|
| 审计日期 | 2026-12-19 UTC（本机 2026-12-18 晚间 PST） |
| 分支 | `work/t01-audit`（从 `main` @ `d08315a0324b1b2fb24ba0029031f7ff76282697` 开出）；提交 SHA 见 `PROJECT_STATUS.md` |
| 被测源码 | 标签 `t00-baseline` = `ffcef990f7a241f404855e6f1d1c297d772ec5d4`，加上 G0 反馈后的路面闪烁修复（`TerrainBuilder` / `LevelBuilder` 一处改动和两个回归测试）。除此之外 T01 只新增文档、工具和证据 |
| 被测构建 | 当前：`release/RescueWorks_web_0.1.0_2026-12-19.zip`，SHA-256 `021a0692a83d6f6710f74ad9fd8db0a0ca1b6e705eedc1a35dcde960be72a594`（解压 10,703,172 B / 5 个文件）。审计初稿时测的是 2026-12-18 的构建（SHA-256 `b625270c49b4989e416e8de3d8c008189bcdb449bddebb9672c4cf8abe2ecb8c`），它带着 D-RENDER-1 |
| 录屏 | 当前：`~/Downloads/zcode数据/RescueWorks_recordings/2026-12-19_l01_take1/l01_gameplay_2026-12-19.mp4`（工程目录之外，不入库），SHA-256 `385be418837860529a7414a7073e954a01e06fa45d2ee8da9833485174540a50`。修复前的录屏（同一目录下 `2026-12-18_l01_take1/l01_gameplay_2026-12-18.mp4`，SHA-256 `c4e53807cdcb3be2df9eb763382a65c11cf4d33b37131715718fd60acc226618`）是 D-RENDER-1 的证据 |
| 对照文件 | `handoff/RescueWorks_MASTER_PROMPT.md`（总开发指令 v1.0）；阶段包 S0：`tasks/T01`、`qa/acceptance.csv`、`design/STAGE_DESIGN.md`、`art/README.md`；路线图 T00–T23 |
| 性质 | **开发方自检**。"已验证"只表示仓库里有对应的测试结果或日志；G0 独立验收进行中（用户试玩提出的第 1 条反馈已处理，见 §0），本文不宣称验收通过 |

状态用词：**已验证**（有测试或日志）／**部分**（功能在，但有缺口或只验证了一部分）／**未实现**（代码里没有）／**未测**（代码在，没有任何运行证据）／**失败**（有缺陷，测试不通过）／**待验收**（主观项，要用户确认）。

> **这是 S0 的快照（2026-12-19），对应 G0。** 之后做的 S1（T02–T05，2026-12-26）没有重写这份审计；现状以 `PROJECT_STATUS.md` 为准，证据在 `evidence/T02/`…`T05/`。S1 对这份审计的改动：
>
> - **缺陷**：D-TEST-1（鼠标布线没有浏览器证据）已关闭；D-CAM-1（树冠挡镜头）、D-BAL-1、D-BAL-2、D-PHYS-1 已修，并各自在浏览器里复核；T02 发现并修掉 D-PHYS-2（传送后防倾杆）。仍开放：D-SHADOW-1（P1，T06）、D-HUD-1、D-AUTO-1。新记 D-HUD-4…6（HUD 标签、速度表）和 D-LVL-1（出生点直拉能拖过整个碎石坡）。
> - **功能**：新增坡道板（工具键 5）、翻车判定与重试、输入配置表；绞盘状态机（堵转 → 警告 → 断开、入区停拉）。§2 矩阵里"部分"的条目因此有变化，但没有逐行重填——要逐行对照请看 `evidence/T05/acceptance_S1.csv`。
> - **G1 反馈（2027-01-01）**：用户确认 S1 通过并指出"车拉上来后开过去锚点不符合物理"。查明摆下的锚点 / 滑轮没有碰撞体（P0 的导入设置），参考解法的锚点还在车道正中。已修：D-PHYS-3（器材实心，参考锚点移到路肩、绳长 46 m，D-033 / D-034）、D-BAL-3（车入区后自由滑行 6.4 m 滑出安全区 → 入区即驻车制动，D-035）、D-RESET-2（重试后车轮保留转速、车自己走下台地 → 传送时车轮落定，D-036）。证据在 `evidence/T05/README.md` 开头一节。
> - **构建**：当前构建是 `release/RescueWorks_web_0.1.0_20270101.zip`（哈希见 `PROJECT_STATUS.md`）；用户在 G1 验收的是 2026-12-26 的构建，下表里的 2026-12-19 构建是 G0 验收的那一个。

## 0. G0 验收反馈（2026-12-19）

用户试玩 2026-12-18 的构建后报告"路面渲染一直在闪"。原因、修复和证据见 `evidence/T01/flicker/README.md`，要点：

- **原因**：关卡把 16 块素材路面板铺在 y = 0 的路基上，而板子的顶面也在 y = 0。两层完全共面，深度打平后谁露出来取决于浮点舍入，镜头每帧的微小移动就让整片路面翻转。全场冻结时（结算面板出现）画面完全稳定，说明不是材质或阴影在闪。
- **修复**：只把显示用的地形网格在路面板下压低（中间 4 cm、板边 1 cm），碰撞网格不动，车轮仍然贴在路面的可见表面上；没有改素材模型，没有移动任何道具。
- **验证**：两个回归测试在修复前失败（板下间隙 0.000 m；镜头微移 0.4 mm 后 8.60% 的像素变化），修复后通过（0.040 m / 0.013 m；0.04%）。浏览器录屏逐帧对比：镜头静止时整幅画面的逐帧平均差异 1.33 → 0.05。
- **全量回归**：EditMode 12/12，PlayMode 19 通过 + 1 Ignored，冒烟 19/19。新构建、新录屏见上表。

## 1. 结论

1. **现在的游戏是什么**：一个可玩的 Web 切片——首关 L01「Cliff Edge Rescue」，一辆救援卡车、一辆被困轿车、绞盘钢缆、可布置的锚点和滑轮、安全区结算、三星评价、即时重试。在本机 Chrome 158 上从加载到可玩约 0.41 s，1920×1080 下 56–67 fps，包体 10.7 MB。
2. **对照总指令 §2 的 15 个共享模块**：10 个已有代码（其中 3 个只做了一部分），5 个完全没有（经济、车库、成长、沙盒、存档）。
3. **对照"Web 1.0"目标**：车辆 1/6、工具 2/12、关卡 1/40、区域 1/4；无音频、无存档、无设置界面、无新手引导、无触屏实测。这些都在路线图 S2–S5 的任务里，不属于 S0 的缺口。
4. **未决缺陷 8 个，没有 P0**（另有 1 个在 G0 验收中发现并已修复：D-RENDER-1 路面闪烁，见 §0）。三个 P1 里，两个应在 S1 处理：绞盘时镜头被树冠遮挡（D-CAM-1），以及"用真实鼠标在工程模式里布线"这件事在浏览器里从来没有被任何测试或录屏验证过（D-TEST-1）；第三个是阴影不可见（D-SHADOW-1），要在 S2 的美术切片之前解决。
5. **模型没有降级**：工程里 19 个模型、63,964 个三角面、14 张 UI 图与收到的 V0.1 套件逐字节一致；阶段包 S0 里的旧素材包与交接包是同一个文件（SHA-256 相同），按包内要求没有导入、没有覆盖。
6. **市场与规则复核**：CrazyGames 卡车标签页仍没有"布置锚点/滑轮 + 绞盘救援"类游戏；最接近的 Tidebound Salvage 已涨到 3,383 票。平台硬性数值没有变化，另外补记 5 条此前文档没有的规定或风险（§7）。

## 2. 功能对照矩阵

代码路径都相对 `unity/RescueWorks/Assets/RescueWorks/Scripts/`。"冒烟 #n" 指 `tools/web_smoke.py` 的第 n 项检查（结果在 `evidence/T01/web_smoke/summary.json`）。"录屏 n" 指 `evidence/T01/recording_stills/` 里的静帧编号。

### 2.1 总指令 §2 的共享模块

| 总指令模块 | 工程里的对应 | 状态 |
|---|---|---|
| VehicleController | `Runtime/Core/VehiclePhysics.cs`（808 行，`DriveCommand`） | 已验证 |
| WinchSystem | `Runtime/Core/WinchSystem.cs` + `CableLink.cs`（474 行） | 已验证 |
| AnchorSystem | `Runtime/Core/BuildSystem.cs`（Anchor）+ `Placeable.cs` | 已验证 |
| PulleySystem | `Runtime/Core/BuildSystem.cs`（Pulley）+ `CableNode.cs`（`PulleySheave`） | 已验证 |
| ConstructionSystem | `Runtime/Core/BuildSystem.cs`（连线 / 锚点 / 滑轮 / 删除 / 撤销 / 预览） | 部分：组件只有锚点和滑轮 |
| PhysicsInteractionSystem | `CableLink` + `VehiclePhysics` + `RwSim`（50 Hz 固定步长） | 已验证 |
| DamageSystem | `Runtime/Core/DamageMonitor.cs` | 已验证（简化模型） |
| MissionSystem | `Runtime/Core/MissionSystem.cs` | 已验证（单关） |
| ScoringSystem | `MissionSystem.Win()`（三星规则） | 部分：没有时间或成本评价 |
| EconomySystem、GarageSystem、ProgressionSystem、SandboxSystem、SaveSystem | 无 | 未实现 |
| PlatformAdapter | `Runtime/Core/PlatformAdapter.cs`（只写日志的接口占位） | 部分 |

### 2.2 逐项对照

| # | 功能（来源） | 代码位置 | 证据 | 缺口 | 任务 | 状态 |
|---|---|---|---|---|---|---|
| A1 | 打开即进入可交互现场，无注册、无片头 | `Runtime/Core/GameBootstrap.cs:58,77`、`Runtime/Core/LevelBuilder.cs:65`、`Assets/WebGLTemplates/RescueWorks/` | 冒烟 #1（就绪 425 ms，`state=Running`）；录屏 00 | 没有标题页、选关、"继续"；自测开关随构建发布（D-AUTO-1） | T05、T07 | 已验证 |
| A2 | 新手引导：在玩法内、可跳过、键盘覆盖层（官方质量指南） | `Runtime/UI/GameUI.cs:604`（上下文提示） | `evidence/web_smoke/2026-12-18_l01/01_start_1920x1080.png` | 只有 HUD 文字提示，没有分步引导；没有新手观察记录 | T07 | 部分 |
| A3 | 前 15 s 首次操作、60 s 内首次救援 | 同上 | 冒烟：按提示操作 21.3 s 通关 | 脚本按键，不是新玩家数据 | T07、T19 | 未测（真人） |
| B1 | 第三人称后上方镜头 | `Runtime/Core/ChaseCamera.cs:22-26,44`（跟随距离 8.8 m、高度 3.6 m） | 录屏 00、01 | 树冠遮挡绞盘中的卡车；开局不易看到被困车（D-CAM-1） | T02 | 部分 |
| B2 | 键盘驾驶：WASD / 方向键、Space 刹车 | `Runtime/Core/InputRouter.cs:72-79`、`VehiclePhysics.cs:456` | 冒烟 #2（2.5 s 内 9.55 m，18.4 km/h）、#3；PlayMode `Vehicle_TruckDrivesBrakesAndReverses`、`Vehicle_Realtime_TruckDrivesAndTheCarRollsDownhill` | 手感未经真人评价 | T02 | 已验证（功能） |
| B3 | 悬架、抓地、被拖动 | `VehiclePhysics.cs`（WheelCollider，50 Hz） | PlayMode `Suspension_RestHeightFollowsTheTargetNotTheSpring`、`Vehicle_ReleasedCarParksOnGentleSlopeAndRollsOnSteepOne`、`Vehicle_TowedCarRollsWhereverTheCablePullsIt` | 144 / 165 Hz 屏幕一致性未测 | T02、T18 | 已验证（Editor） |
| B4 | 触屏大按钮 / 虚拟摇杆 | `Runtime/UI/TouchHold.cs`、`GameUI.cs:432`（只在触屏设备上创建） | 无 | 没有任何设备上的运行证据 | T07 | 未测 |
| B5 | 手柄（总指令里是可选项） | 无 | — | 未实现 | T13 | 未实现 |
| B6 | 设置：灵敏度、重绑、音量、减弱震动、可读性 | 无（工程里没有任何设置界面或存取代码） | — | 未实现 | T07 | 未实现 |
| C1 | 工程模式：进出、斜俯视、旋转缩放 | `Runtime/Core/BuildSystem.cs:118,550`、`ChaseCamera` 的 Orbit 模式（偏航 38°、俯仰 50°、距离 30 m） | 冒烟 #4、#5；录屏 02 | 右键拖拽、滚轮缩放未经真实鼠标事件验证 | T02、T04 | 部分 |
| C2 | 可见连接点、工具预览、有效 / 无效提示 | `BuildSystem.cs:629,658`（`ValidateAnchor`、`UpdateHoverAndGhost`） | 截图 `03_build_mode.png`（静态） | 预览和有效性判断只有代码，没有测试断言 | T04 | 部分 |
| C3 | 放置锚点、夹滑轮、连线、删除 | `BuildSystem.cs:420`（`CreateLink`）、`CableNodeKind` 五类节点 | PlayMode `Pulley_RedirectsThePull`、`L01_ReferenceSolutions_CompleteTheRescue`；冒烟 #6–#11 | 测试和录屏都经自测键 F8 / F9 调用同一套方法；**真实鼠标点击布线从未在浏览器里验证**（D-TEST-1） | T04 | 部分 |
| C4 | 预算 / 材料限制 | `LevelDefinition.BudgetData`（默认锚点 2、滑轮 2）、`BuildSystem.AnchorsLeft` | HUD 余量；解法 2 用 2 件工具 | 超出预算时拒绝摆放，没有测试 | T04 | 部分 |
| C5 | 撤销 | `BuildSystem.cs:497`（Z 或 Ctrl/Cmd+Y） | 无 | 没有测试，没有浏览器验证 | T04 | 未测 |
| C6 | 其余工程组件：斜坡、支撑、防滑板、木板、钢板、千斤顶… | 无（`ToolType` 只有 Anchor、Pulley） | — | 未实现；套件里的 `rw_modular_ramp`、`rw_traction_plate` 只作场景道具 | T04、T13 | 未实现 |
| D1 | 钢索：真实受力、绕过障碍、曲线渲染 | `Runtime/Core/CableLink.cs`、`WinchSystem.cs:89` | PlayMode `Winch_TensionIsClampedAndPullsTheTruck`、`Cable_RidesOverObstaclesAndPullsAlongTheBentPath`；浏览器张力 7.5 / 12.0 kN | 到额定拉力后卷筒仍收绳、不堵转（D-PHYS-1） | T03 | 已验证（功能） |
| D2 | 过载提示 | `WinchSystem.IsOverloaded`、`GameUI.cs:638` | 冒烟 #11（峰值 12.0 kN）；截图 `07_solution2_rigged.png` | — | T03 | 已验证 |
| D3 | 打滑、翻车提示 | 无 | — | 未实现（翻车只会导致不结算或坠落失败） | T03 | 未实现 |
| D4 | 滑轮真实改变牵引方向并有收益 | `BuildSystem.cs`、`CableLink.cs` | PlayMode `Pulley_RedirectsThePull`；解法 anchor_pulley 三星；录屏 07–09 | — | T04 | 已验证 |
| D5 | 绞盘收 / 放（E / Q） | `InputRouter.cs:88-89`、`WinchSystem.cs` | 冒烟 #7、#10；录屏 04、08 | 入区后继续收绳会把车拖行约 4 m 撞上卡车（D-BAL-1） | T03 | 已验证（功能） |
| E1 | 首关：山路悬崖、被困蓝车、锚点 / 滑轮、安全区 | `Resources/Levels/L01_cliff_rescue.json`、`LevelBuilder.cs:65,314` | 录屏全片；EditMode `Level_L01_DataIsValid`、`Level_L01_DragPathIsClimbable` | 只有 1 关 | T05、T08 | 已验证 |
| E2 | 至少两条实质不同的成功解法 | 关卡 JSON 的 `solutions` | PlayMode `L01_ReferenceSolutions_CompleteTheRescue`、`L01_LazyPullFromSpawn_DoesNotComplete`（反例）；冒烟 #7、#10；录屏 | — | T03–T05 | 已验证 |
| E3 | 车辆真实回到安全区才结算 | `MissionSystem.cs:103,140`（在区内、正立、静止并保持 `winHoldTime`） | PlayMode `Mission_RescueCountsOnlyInsideTheSafeZone` | — | T05 | 已验证 |
| E4 | 星级：完成、最少工具、零损伤 | `MissionSystem.cs:162`（`Win`）、`StarGoals` | PlayMode `L01_ReelReleasedAtTheZoneEarnsThreeStars`；冒烟 #14 | "快速"评价：字段 `timeTargetSec` 已定义但没有使用 | T08、T09 | 已验证（三种里缺一种） |
| E5 | 失败与即时重试 | `GameBootstrap.cs:364`（`ResetMission`）、`MissionSystem.Reset` | PlayMode `Mission_FailsWhenTheCarFallsAndResetsInstantly`；冒烟 #8、#12（0.2 / 0.3 ms） | — | T05 | 已验证 |
| E6 | 重试保留布置、不产生拉力 | `CableLink.cs:147`（`Reslack`） | PlayMode `Mission_RetryKeepsTheRigWithoutPulling`；修复前的红色结果 `evidence/tests/red_retry_no_fix.xml`；冒烟 #9、#13 | 解法 2 重试后钢缆被断开，需要重连（D-BAL-2） | T03 | 已验证 |
| E7 | 没有人物伤亡、血腥内容 | 场景里没有人形模型 | 录屏 | — | — | 已验证 |
| E8 | 关卡流程：结算后快速进入下一关 | 无 | — | 未实现 | T09 | 未实现 |
| F1 | 物理稳定、不发散 | `RwSim`（50 Hz）、`VehiclePhysics` 的速度守卫 | PlayMode `Game_BootsInRealtimeAndRunsStable`；浏览器 56–63 fps | 低配真机（4 GB Chromebook）未测 | T18 | 已验证（本机） |
| F2 | 不可恢复卡死的出路 | 坠落判负 + R 重试 | PlayMode `Mission_FailsWhenTheCarFallsAndResetsInstantly` | 翻车后没有"复位"操作，只能整关重试 | T03 | 部分 |
| G1 | V0.1 套件 19 个 GLB + 14 张 PNG 全部导入，有 Prefab 和索引 | `Editor/ArtKitImporter.cs`、`ASSET_MANIFEST.json` | EditMode 12/12；`evidence/T01/model_comparison.json` | — | T06 | 已验证 |
| G2 | 原始模型没有被降级 | 同上 | 同上：19/19 一致（§5） | — | — | 已验证 |
| G3 | 实时阴影 | `Runtime/Core/ShadowOffVariants.cs` | PlayMode `Rendering_PoleCastsAShadowOnTheRoad`（Ignore） | 投射阴影不可见（D-SHADOW-1） | T06 | **失败（缺陷未决）** |
| G4 | LOD、烘焙光照、压缩贴图 | 无 | — | 未实现。当前单场景约 6.4 万面用不到 LOD；UI 贴图未压缩（256 px）；没有光照图 | T17 | 未实现 |
| G5 | 统一视觉基准截图 | — | 录屏静帧 00–10 | 是否"满意"要由用户确认（G0 验收项） | T06 | 待验收 |
| G6 | 音效、音乐 | 无（工程里没有 `AudioSource`） | — | 未实现 | T07 | 未实现 |
| H1 | HUD：任务卡、张力表、损伤条、工具余量、结算面板、提示 | `Runtime/UI/GameUI.cs:232,364,394,576` | PlayMode `Hud_BarsShowTheirValues`；12 张冒烟截图；录屏 | 907×510 下字偏小（D-HUD-1） | T07 | 已验证（功能） |
| H2 | 画面和 UI 不像网页后台 | — | 截图、录屏 | 主观项，G0 验收 | — | 待验收 |
| I1 | 可复现的 Web 构建 | `Editor/ProjectSetup.cs:442-466`（`BuildCommands.BuildWebRelease`） | `evidence/logs/build_web_20261218-194957.json`（Succeeded，52 s） | — | T05、T17 | 已验证 |
| I2 | 包体 | Brotli、IL2CPP（High stripping、OptimizeSize）、WASM 2023 | 10,705,120 B / 5 个文件；传输 10,701,393 B / 4 个请求 | 没有分包；内容变多后需要 Addressables | T17 | 已验证 |
| I3 | 加载与帧率 | — | 本机 localhost：就绪 425–437 ms；1920×1080 下 56–63 fps；rAF 59.9 | 真实 CDN、10 Mbps 冷启动未测 | T17 | 已验证（本机） |
| I4 | 页面模板：铺满、无全屏按钮、相对路径 | `Assets/WebGLTemplates/RescueWorks/` | EditMode `Render_WebTemplateFillsThePageAndHasNoFullscreenButton`；冒烟 #15–#19 | — | T17 | 已验证 |
| I5 | Windows 构建（总指令 §4） | 无（本机只装了 WebGL 构建模块） | — | 未实现；路线图里没有对应任务卡 | 待定 | 未实现 |
| J1 | 键盘输入 | `Runtime/Core/InputRouter.cs` | 冒烟 #2–#14 | — | — | 已验证 |
| J2 | 失焦自动暂停 | `GameBootstrap.cs:255,515-531` | 无 | 浏览器里切换标签页的行为没有测过 | T18 | 未测 |
| J3 | 自动存档、版本迁移、异常恢复 | 无 | — | 未实现 | T09 | 未实现 |
| J4 | CrazyGames SDK 与 gameplayStart | `Runtime/Core/PlatformAdapter.cs`、`GameBootstrap.cs:174`（关卡加载完成即触发） | 冒烟计时项 `gameplayStartMs` | 没有接 SDK | T20 | 未实现 |
| J5 | 经济、车库、基地成长、沙盒、每日挑战、收藏 | 无 | — | 未实现 | T10、T11 | 未实现 |
| J6 | 遥测与分析 | 无 | — | 未实现；符合总指令"不接入未授权追踪器" | T20、T22 | 未实现 |

**合计 49 项**：已验证 23（其中 7 项注明"功能 / Editor / 本机"，表示只验证了功能正确性）、部分 7、未实现 12、未测 4（A3、B4、C5、J2）、失败 1（G3）、待验收 2（G5、H2）。

## 3. 构建 / 运行记录（可重现）

### 3.1 环境

Unity 6000.3.30f1 LTS（arm64 macOS）、URP 17.3.0、uGUI 2.0 + TextMeshPro、Test Framework 1.6.0；IL2CPP；Brotli。测试机器：Apple M6（12 线程）、Chrome 158、headless、DPR 1。

### 3.2 命令

```sh
# 1. 构建（约 1 分钟；输出整体替换 release/web/）
tools/unity_headless.sh build-web -executeMethod RescueWorks.Editor.BuildCommands.BuildWebRelease

# 2. 打包与哈希（index.html 在压缩包根目录）
(cd release/web && zip -r ../RescueWorks_web_0.1.0_$(date +%Y%m%d).zip . -x '*.DS_Store')
shasum -a 256 release/RescueWorks_web_0.1.0_$(date +%Y%m%d).zip

# 3. 启动（必须用会发送 Content-Encoding: br 的服务器；端口 8765）
python3 -I tools/serve_web.py release/web --port 8765
# → http://127.0.0.1:8765/        自检模式：加 ?autotest=1

# 4. Unity 测试
tools/unity_headless.sh tests-editmode --no-quit -runTests -testPlatform EditMode -testFilter "RescueWorks.Tests" -testResults "$PWD/evidence/tests/editmode.xml"
tools/unity_headless.sh tests-playmode --no-quit -runTests -testPlatform PlayMode -testFilter "RescueWorks.Tests" -testResults "$PWD/evidence/tests/playmode.xml"

# 5. 浏览器冒烟（19 项，真实按键事件）
python3 -I tools/web_smoke.py "http://127.0.0.1:8765/?autotest=1" --out evidence/web_smoke/<date>_l01

# 6. 录屏（逐帧抓取 + Blender 编码；Blender 只用于编码）
python3 -I tools/web_record.py "http://127.0.0.1:8765/?autotest=1" --out <take_dir>
/Applications/Blender.app/Contents/MacOS/Blender -b --python tools/encode_recording.py -- <take_dir> <out.mp4> --fps 30

# 7. 模型对比（不需要 Unity）
python3 -I tools/kit_vs_project.py . --out evidence/T01/model_comparison.json
```

### 3.3 结果（全部对应上表的被测构建与源码）

| 检查 | 环境 | 结果 | 证据 |
|---|---|---|---|
| Web 构建 | 本机 Unity batchmode | **PASS**：Succeeded，0 错误 3 警告，52.6 s，10,703,172 B / 5 文件 | `evidence/logs/build_web_20261219-005651.json` |
| Unity EditMode | 12 项 | **PASS 12 / 12** | `evidence/tests/editmode-13.xml` |
| Unity PlayMode | 20 项 | **PASS 19**，1 项 Ignored（D-SHADOW-1 的阴影测试） | `evidence/tests/playmode-16.xml` |
| 回归测试的红色状态 | 关闭 D-RESET-1 修复后运行 | **FAIL（预期）**：张力 12,000 N，车被拖 13.96 m | `evidence/tests/red_retry_no_fix.xml` |
| 回归测试的红色状态（路面） | 修复 D-RENDER-1 之前运行两个新测试 | **FAIL（预期）**：板下间隙 0.000 m；镜头微移后 8.60% 像素变化 | `evidence/tests/red_road_flicker_no_fix.xml` |
| 浏览器冒烟（当前构建） | Chrome 158，1920×1080 与 907×510，2026-12-19 01:09 | **PASS 19 / 19**；就绪 413 ms | `evidence/web_smoke/2026-12-19_l01/` |
| 浏览器冒烟（2026-12-18 构建） | 同上，2026-12-18 | **PASS 19 / 19**；当时的截图是单帧，所以没有发现路面闪烁 | `evidence/web_smoke/2026-12-18_l01/`、`evidence/T01/web_smoke/` |
| 录屏 | Chrome 158，1280×720，逐帧 4,375 张 / 72.9 s / 60 fps | **两次救援都成功，都是三星** | `evidence/T01/recording.json`、`recording_stills/`（修复前的录屏摘要和静帧在 `evidence/T01/iterations/`） |
| 模型对比 | 脚本 + EditMode | **PASS**：19 / 19 一致 | `evidence/T01/model_comparison.json` |
| 路面稳定性（D-RENDER-1） | 录屏逐帧比较（镜头静止的 140 帧）+ PlayMode | **PASS**：逐帧平均差异 1.33 → 0.05；测试里像素变化 8.60% → 0.04% | `evidence/T01/flicker/` |

冒烟里三次绞盘工况（任务计时）：直拉、按住 E 不松——31.6 s，2 星；滑轮组、按住 E 不松——29.0 s，3 星，其中 9 s 顶在 12 kN 上限；直拉、入区即松开 E——21.6 s，3 星。两次重试后都没有拉力（0.0 kN），车停在起点 0.00 m 内。

录屏里的操作顺序：加载 → 前进、倒车 → 开关工程模式 → 套用解法 1（直拉）→ 按住 E 绞盘、入区后松开 → 结算面板 → 重试 → 套用解法 2（锚点 + 滑轮）→ 绞盘 → 结算面板 → 重试（钢缆被断开，HUD 说明原因）。**录屏和冒烟一样，布线用的是自测键 F8 / F9**，走的是玩家点击背后的同一套方法，但不是鼠标操作本身（见 D-TEST-1）。

### 3.4 阶段包要求的记录项

| 记录项 | 值 |
|---|---|
| 当前场景摄像机 | `ChaseCamera`：跟随距离 8.8 m、高度 3.6 m；工程模式 Orbit 默认偏航 38°、俯仰 50°、距离 30 m |
| 测过的分辨率 | 1920×1080、1280×720（录屏）、907×510（CrazyGames 最小 iframe）；DPR 1 |
| 引擎版本 | Unity 6000.3.30f1 LTS，URP 17.3.0 |
| 当前构建大小 | 10,703,172 B（5 个文件）；ZIP 10,617,841 B |
| 画面满意度 | 由用户确认（阶段包原文："当前美术满意度由用户提供，不代表功能通过"） |

## 4. 缺陷表

分级口径（本审计确定，取代此前文档里不一致的 P1/P2 标注）：

- **P0 阻断**：无法游玩、数据丢失、构建失败、违规。进入任何阶段门之前都必须清零。
- **P1 阶段门**：必须在括号里的阶段门之前处理，否则该门不应通过。
- **P2 发布候选**（G6 之前）。
- **P3 打磨 / 待试玩定夺**。

| ID | 级别 | 现象 | 复现 | 影响 | 状态 | 处理任务 |
|---|---|---|---|---|---|---|
| D-RENDER-1 | （已修） | 路面逐帧闪烁：素材路面板的顶面与地形路基面同在 y = 0，两层面共面争夺深度 | 开着游戏看路面；全场冻结时不闪 | 整条路每帧在两种外观之间翻转 | **Fixed**（2026-12-19）：显示用的地形网格在路面板下压低，碰撞网格不变；回归 `Rendering_TerrainSeenUnderTheRoadTilesSitsBelowTheirTopFace`、`Rendering_RoadDoesNotChangeWhenTheCameraMovesByAFractionOfAPixel`；见 `evidence/T01/flicker/` | — |
| D-TEST-1 | **P1（G1）** | 工程模式的真实鼠标操作在浏览器里没有验证证据 | 冒烟和录屏都用 F8 / F9 布线；Unity 测试直接调用方法 | 核心卖点"自己布置锚点和滑轮"的交互路径（悬停高亮、预览、点击、右键旋转、撤销、预算拒绝）没有证据 | Open（本次审计新发现） | T04：给冒烟加真实鼠标事件的布线流程 |
| D-CAM-1 | **P1（G1）** | 绞盘时树冠挡住卡车；开局不易看到被困车 | 直拉解法绞盘中段 | 核心操作过程看不清 | Open | T02 |
| D-SHADOW-1 | **P1（G2）** | 卡车、立杆都不投射阴影，阴影 pass 却在运行 | Editor 与 Web 一致 | 画面发平，商业级美术切片过不了 | Open；13 项实验未解决（2026-12-12） | T06：继续查，或改用假阴影 / 烘焙 AO |
| D-BAL-1 | P2 | 按住 E 不松：车入区后被拖行约 4 m 撞上卡车车尾，丢一星 | 冒烟工况 1 | 不看提示的玩家会丢星 | Open；HUD 已改为提示"松开 E" | T03 |
| D-PHYS-1 | P2 | 钢缆绷到额定张力后卷筒仍以 0.3 m/s 收绳 | 钢缆卡住时按住 E | 受力不合理，是 D-BAL-1 的根因之一 | Open | T03 |
| D-HUD-1 | P2 | 907×510 下左上提示字小，"Winch"标签与卡车重叠 | 截图 `08_gameplay_907x510.png` | 官方最小尺寸下可读性 | Open | T07 |
| D-AUTO-1 | P2 | 自测开关随发布构建编译：网址带 `?autotest=1` 即每秒打印遥测，F8 / F9 一键布线通关 | 给页面地址加参数 | 公开版本可被跳过玩法；调试日志外露 | Open（本次审计新发现） | T17 / T21：改成只在开发构建里编译 |
| D-BAL-2 | P3 | 解法 2 的绳路从出生点量是 41 m，超过 40 m 绳长：从出生点连不上，重试后钢缆被断开 | 按解法 2 通关后按 R | 需要重新连线，有 HUD 说明 | Open；等试玩反馈再定（绳长加到 42 m，或保持） | T03 |
| D-RESET-1 | （已修） | 重试后钢缆绷紧，无人操作把两车拖走 | — | — | **Fixed**（`ffcef99`），回归测试先红后绿 | — |
| D-HUD-2 | （已修） | 张力条、损伤条恒满 | — | — | **Fixed**（`ffcef99`） | — |
| D-HUD-3 | （已修） | 入区后提示错误；断缆提示看不清 | — | — | **Fixed**（`ffcef99`） | — |

**P0：无。**

## 5. 模型对比（禁止降级）

`python3 -I tools/kit_vs_project.py . --out evidence/T01/model_comparison.json`，结果 `ok: true`：

- 19 个 GLB：当前文件的 SHA-256 与收到当天的记录（`evidence/logs/artkit_hashes.json`）、与交接包 `handoff/RescueWorks_ArtKit_v0.1.zip` 里的副本三者一致。
- 三角面：GLB 实际值、`ASSET_MANIFEST.json`、首次校验（`evidence/logs/glb_validation.json`）三处相同，合计 63,964。
- Unity 内的 Prefab 与 GLB 源面数一致：EditMode `ImportedPrefabs_MatchSourceTriangleCounts` 通过。
- 14 张 UI PNG：工程里的副本与套件逐字节相同。
- 阶段包 S0 的 `art/baseline_art/RescueWorks_ArtKit_v0.1.zip` 与交接包是同一个文件（SHA-256 `f7b81abc…bb10`）。按 `art/README.md`（"仅旧素材参考；本阶段不改美术"，新增 GLB 数量 0）**没有导入、没有覆盖**。

最大的两个模型：场景参考 32,292 面、救援卡车 12,248 面。

## 6. 未测项

| 项 | 原因 | 计划 |
|---|---|---|
| 4 GB Chromebook 真机 | 没有设备；模拟设备的结果不算数 | T18 |
| Edge、Safari、Firefox | 未安装 / 未做 | T18 |
| 真实 CDN、10 Mbps 冷启动 | 没有部署；只有本机 localhost 数字 | T17 |
| 触屏真机、横屏 | 没有设备；代码路径没跑过 | T07 |
| 手柄 | 未实现 | T13 |
| 144 / 165 Hz 屏幕 | 没有设备；设计上用固定步长 | T18 |
| 切换标签页、窗口失焦后的暂停与恢复 | 没测 | T18 |
| wasm 堆内存长时间增长 | 只看到 JS 堆约 18.5 MB；wasm 堆没有量 | T17 |
| 工程模式的鼠标布线、撤销、预算拒绝 | 没有真实输入的证据（D-TEST-1） | T04 |
| 音频 | 没有音频 | T07 |
| 新手独立通关、真人试玩（20–30 人） | 需要用户组织 | T07、T19 |
| 名称商标检索（USPTO / WIPO） | 需要人工完成 | 发布前 |
| Windows 构建 | 没装模块，路线图没有任务卡 | 待用户决定 |
| CrazyGames Preview 工具 | 未提交、未接入 | T20 |
| 长时间游玩的稳定性 | 没做 | T18 |

## 7. 平台规则复核（2026-12-19）

实际读取的官方页面：`requirements/intro`、`/technical`、`/gameplay`、`/quality`、`/game-covers`、`/ads`、`/resources/basic-launch-metrics`、`/resources/getting-to-the-first-frame`、`/resources/unity-custom-build`、`/sdk/intro`、`/faq`。本轮**没有**重读：`data-dictionary`、`artwork-experiments`、`unity-addressables-guide`、Steam 的两个页面。

**没有变化的硬性数值**：首包 ≤ 50 MB；总包 ≤ 250 MB、≤ 1500 个文件；没有 SDK 时总包 ≤ 50 MB；外部托管加载到可玩 ≤ 20 s；iframe 最小 907×510；DPR 1 下可读；Basic Launch 至少 7 天、500 次游玩，SDK 可选、广告关闭；封面 3 张（1920×1080、800×1200、800×800）；预览视频 15–20 s、≤ 50 MB。与 `docs/CRAZYGAMES_REQUIREMENTS.md` 一致。

**此前文档没有、这次补记的规定**（已写入该文档 §11）：

1. FAQ："You can only restart during the first 7 days of your Basic Launch"，而且每个游戏只能重启一次。→ T21 / T22：准备好再提交。
2. FAQ：Unity 6.6 及以上可以开启渐进加载（"make your game start faster"）。→ 现在是 6000.3，用不上；升级引擎时在 T17 重新评估。
3. 总览页：Full Launch 要求有静音设置（"Mute audio setting"）。→ 现在没有音频也没有设置界面，T07 要带上。
4. 加载指南：平台统计的加载时间和体积算到游戏调用 `gameplayStart` 为止，这个时刻要代表"真正的游戏开始"。→ 现在是在关卡加载完成时立即触发（`GameBootstrap.cs:174`），接 SDK 时（T20）要确认触发时机。
5. 质量页写明"Escape closes fullscreen"。工程模式用 Esc 退回上一步，在平台全屏状态下这个按键可能到不了游戏。T20 用 Preview 工具验证，必要时给一个替代按键。

**需要用户知道的一条**：总览页建议接入 ByteBrew 做更细的分析。总指令要求不接入未授权的追踪器，所以**没有接入**，本阶段也不打算接入；平台后台自带的指标（玩家数、平均游玩时长、游玩转化、留存、收入）足够 Basic Launch 使用。

## 8. 竞品核对结果

原调研（2026-12-05）只是起点。本轮实际访问的页面与结果：

| 游戏 | 链接 | 本轮结果 | 与 2026-12-05 相比 |
|---|---|---|---|
| Tidebound Salvage | https://www.crazygames.com/game/tidebound-salvage | 在线；9.1 分；桌面 + 移动 + 平板；Godot；E 发射钢缆、Q 收、Z 放 | 9.2 → 9.1；票数 2,148 → 3,383 |
| Offroad Delivery | https://www.crazygames.com/game/offroad-delivery-uqn | 在线；9.1 分；仅桌面；HTML5；按住 E 把车绞向前方的树，R 呼叫拖车复位 | 票数 1,239 → 1,661 |
| City Constructor | https://www.crazygames.com/game/city-constructor | 在线；8.5 分；Unity 2022；2D；桌面 + 移动 + 平板 | 8.2 → 8.5 |
| Build & Drive | https://www.crazygames.com/game/build-drive-jnh | 在线；9.0 分；Unity 6；拼装车辆跑障碍关 | 8.8 → 9.0 |
| Construct a Bridge | https://www.crazygames.com/game/construct-a-bridge | 在线；7.9 分；HTML5；10 关；18,193 票 | 票数 18,114 → 18,193 |
| CrazyGames 卡车标签页 | https://www.crazygames.com/t/truck | 首屏 14 款游戏，名称和简介里没有 winch、rescue、tow、cable、crane | 无变化 |
| Hold My Winch! | Steam（搜索结果） | 商店页标注 2027 年发售 | 未变 |
| Working Load: Tactical Dispatch | https://backplane-studios.itch.io/working-load-tactical-dispatch | 仍在 itch.io，状态"开发中" | 未变 |
| Steam 参照作（RoadCraft、SnowRunner、Teardown、Poly Bridge 3）、Mechacraft.io、Ridgebound、Winching Simulator、Winch It、Deadbolt Salvage | — | **本轮没有复核** | 沿用 2026-12-05 记录 |

注意评分口径：CrazyGames 页面现在标注评分"基于最近 6 个月"，所以和 12 月 5 日的数值不完全可比。评分不代表留存或收入；累计票数不代表当前流量。

**结论没有变**：实际访问过的浏览器游戏里，没有一款同时具备"玩家自己布置锚点和滑轮""可控的绞盘钢缆""驾驶救援车完成救援"。最接近的两款各缺一半——Tidebound Salvage 有缆绳张力但没有陆地驾驶和可布置的锚点；Offroad Delivery 有绞盘和驾驶，但绞盘是一键自救，不能布置。三个差异化机制保持不变：可布置的锚点 / 滑轮改变受力方向；同一关有多条可验证的解法；绞盘张力是玩家要读、要控制的量。**以上都是读页面得出的，没有试玩任何一款**；"更好玩"需要真人数据。

## 9. 可以跳过实现的后续任务

依据手册："已实现并有可复现证据的任务可以跳过实现，但仍须验收。"下面是建议，是否跳过由 G0 验收决定。

| 任务 | 建议 | 理由 | 仍然要做的 |
|---|---|---|---|
| T02 车辆驾驶与镜头手感 | **部分跳过** | 驾驶：`VehiclePhysics` + 6 项 `Vehicle_*` / `Suspension_*` 测试 + 浏览器真实按键 + 录屏 | 镜头（D-CAM-1）；输入配置（灵敏度、重绑，现在没有） |
| T03 钢索、锚点与绞盘 | **部分跳过** | 模块、测试场景、遥测都在：`CableLink`、`WinchSystem`、`BuildSystem` + 6 项 PlayMode | 绞盘物理打磨（D-PHYS-1、D-BAL-1、D-BAL-2）；打滑 / 翻车提示 |
| T04 滑轮与可摆放工程组件 | **部分跳过** | 滑轮改向有测试和解法 2 的对照证据 | 真实鼠标布线的验证（D-TEST-1）；撤销和预算的测试；其余工程组件 |
| T05 首关可玩闭环与 Web 构建 | **基本跳过** | 首关、Web ZIP + SHA-256、19 项冒烟、录屏都已有 | 按任务卡逐项验收；G1 报告；关卡流程（下一关）是否属于本卡，以 S1 任务卡为准 |
| T17 Web 构建与性能优化 | **部分跳过** | 可复现构建脚本、构建报告、性能报告已有 | 分包；真实 CDN；低配真机；自测开关移出发布构建 |
| T18 浏览器、输入、稳定性和自动回归 | **部分跳过** | EditMode / PlayMode / 冒烟三层自动回归已有 | 浏览器矩阵、触屏、失焦、长时间稳定性 |
| T06 美术、T07 新手 / HUD / 音效 / 触控、T08 五关、T09–T16、T19–T23 | **不建议跳过** | 没有实现，或只有占位 | 全部 |

## 10. 阶段包设计输入的映射

- `design/missions.json`：40 条任务，山区 9、森林 10、河流 10、工业区 11；全部是 `DESIGN_ONLY`、`test_status: NOT_RUN`、`requires_scene_binding: true`。文件自带说明："Design input only … Not import-ready runtime level data"。它的字段（`goal_zh`、`candidate_solutions_zh`、`first_clear_coins`、`optional_goals`…）和运行时的 `LevelDefinition`（地形、出生点、工具、解法、星级、预算）不是同一种结构。**没有导入**，等 T09（任务数据化）做映射。M01"悬崖汽车回到安全区"对应现有的 L01，但 L01 是按 P0 的关卡设计做的，不是从这条数据生成的。
- `design/STAGE_DESIGN.md`：保留优先、不导入不覆盖旧素材、记录摄像机 / 分值 / 引擎版本 / 构建大小。已照做（§3.4、§5）。
- `art/`：新增 GLB 0 个；旧素材包与交接包相同。未导入、未覆盖。

## 11. 风险与下一步

**风险**

1. D-TEST-1：如果鼠标布线在浏览器里有问题，现在不知道。S1 第一件该做的事。
2. D-SHADOW-1 已花 13 项实验没有结论；到 S2 需要设一个止损点，转做假阴影。
3. 所有性能数字都来自一台高端台式机 + localhost；平台上真实的加载和帧率没有数据。
4. 没有真人试玩数据。"多条解法是否好玩""入区后松开 E 是否直觉"都是设计判断。
5. 自测开关在公开构建里（D-AUTO-1）。
6. 名称商标没有查。

**NEXT_ACTION（精确到下一步）**

S0 到此为止，停在 **G0**，等用户验收。验收通过后从阶段包 S1 的第一张任务卡（T02）开始；建议 T02/T04 开工时先补 D-TEST-1 的鼠标布线冒烟检查。**不要合并 `work/t01-audit` 到 `main`**，等验收结论。

## 12. G0 送审材料

- 仓库：<https://github.com/Rapen-Z/rescue-works>（公开）；分支 `work/t01-audit`；完整 SHA 见 `PROJECT_STATUS.md`。
- 构建：`release/RescueWorks_web_0.1.0_2026-12-19.zip`（本地文件，不入库）；SHA-256 `021a0692a83d6f6710f74ad9fd8db0a0ca1b6e705eedc1a35dcde960be72a594`。运行方法见 §3.2。2026-12-18 的 ZIP（SHA-256 `b625270c…ecb8c`）是修复前的构建，只作对照。
- 录屏：`l01_gameplay_2026-12-19.mp4`（本地文件）；SHA-256 `385be418837860529a7414a7073e954a01e06fa45d2ee8da9833485174540a50`；静帧在 `evidence/T01/recording_stills/`。
- 测试：§3.3。缺陷：§4。未测：§6。验收表：`evidence/T01/acceptance_S0.csv`。
- 已知未完成项：§2 里所有"部分 / 未实现 / 未测"，§4 的 8 个未决缺陷，§6 的未测项。
