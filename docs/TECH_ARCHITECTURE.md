# 技术架构 — Rescue Works（P0 / V0.1）

适用版本：Unity **6000.3.30f1 LTS**（arm64）+ URP **17.3.0** + C#，目标平台 WebGL（Brotli）。固定版本记录见 `DECISIONS.md`。

## 1. 总体结构

```
repo/
├─ unity/RescueWorks/            Unity 工程（唯一场景 Assets/RescueWorks/Scenes/Main.unity）
│  ├─ Assets/RescueWorks/
│  │  ├─ Scripts/Runtime/        运行时代码（RescueWorks.Runtime.asmdef）
│  │  │  ├─ Core/                引导、关卡、车辆、绳、建造、任务、输入、相机
│  │  │  └─ UI/                  GameUI（uGUI + TextMeshPro）、TouchHold
│  │  ├─ Scripts/Editor/         ProjectSetup（一键配置+构建）、ArtKitImporter、GlbReader、MiniJson
│  │  ├─ Tests/{Editor,PlayMode}/ 测试（EditMode 资产校验 / PlayMode 物理与流程）
│  │  ├─ Art/                    Prefabs、Materials、Source/kit_physics.json（导入产物）
│  │  ├─ Resources/Levels/*.json 关卡数据（L01_cliff_rescue.json）
│  │  ├─ ASSET_MANIFEST.json     19 GLB + 14 PNG 的资产索引（来源/面数/碰撞/节点/授权）
│  │  └─ WebGLTemplates/RescueWorks/ 自定义 WebGL 页面模板
│  └─ ProjectSettings/           图层、时间步长、质量档、图形设置
├─ art_source/                   可编辑美术源（V0.1 生成脚本；V0.2 起加 Blender）
├─ artkit_v0.1/                  交接美术包原件（不改）
├─ docs/、evidence/、release/、tools/、handoff/
```

代码规模（P0，按行数计）：运行时 20 个脚本约 5,800 行，编辑器 4 个约 1,900 行，测试 4 个约 1,300 行。

## 2. 运行时模块与职责边界

总指令的模块清单按实际需要合并/落地为：

| 模块（文件） | 职责 | 对应总指令模块 |
|---|---|---|
| `GameBootstrap` | 单例引导：加载关卡 → 组建世界 → 相机/UI/建造/任务/输入；AutoTest 自检钩子；暂停/失焦 | SaveSystem 之外的组合根 |
| `LevelLoader` + `LevelDefinition` | `Resources/Levels/*.json` → 强类型关卡数据（地形剖面、掩体、安全区、预算、星级、失败线） | 关卡配置 |
| `LevelBuilder` + `TerrainBuilder` | 数据 → 场景：地形网格（18,880 tris，含坡面/碎石台/坡道）、太阳/天空/雾、车辆/道具摆放、安全区 | PhysicsInteractionSystem 的现场生成 |
| `VehiclePhysics` | WheelCollider 车辆：悬架/轮胎摩擦曲线/驱动/制动/被拖助力/速度守卫；`Step(dt)` 可被测试手动推进 | VehicleController |
| `CableLink` / `WinchSystem` / `CableNode` | 绳路凸包求解、张力弹簧（钳制额定值）、节点矢量受力、绞盘收放与过载 | WinchSystem / AnchorSystem / PulleySystem |
| `BuildSystem` + `Placeable` | 建造模式：工具选择（Link/Anchor/Pulley/Delete）、预览有效性、预算、撤销、绳的创建 | ConstructionSystem |
| `MissionSystem` | 安全区判定（四轮入区+静止+正直）、失败（failY）、星级、重置（0.1–0.2 ms，不重载场景） | MissionSystem / ScoringSystem / DamageSystem（损伤监测 `DamageMonitor`） |
| `ControlMap` / `InputRouter` | 一张输入表（按键、组合键、屏幕按钮、HUD 键名；`ControlMap.cs`，工具键 1–5），`InputRouter` 据此把键盘和虚拟按钮并成一份输入状态，油门 / 转向按每秒的斜坡成形；失焦 / 暂停时释放 | 输入 |
| `ChaseCamera` | 追车/工程双模式、右键环绕、碰撞射线、平滑 | 相机 |
| `GameUI` | HUD（任务/张力表/计时/损伤/速度/绞盘）、建造面板、触屏按钮、结果与暂停 | UI/UX |
| `PlatformAdapter` | 平台接缝：`loadingStart/Stop`、`gameplayStart/Stop` 真实状态打点；CrazyGames SDK 在 P5 从这里接入 | PlatformAdapter |
| `ShadowOffVariants` | URP 17.3 WebGL 阴影变体缺陷的修复（构建期+运行期反射改 `m_StripShadowsOffVariants` 等） | 渲染 |
| `RwResources` + `KitLibrary` | `Resources/KitLibrary` 资产定位、图层名→掩码 | 资源索引 |

核心逻辑（`Step`）与表现分离：物理/绳/任务全部在固定 50 Hz 的 `Step(dt)` 里推进，`FixedUpdate` 只调 `Step`；测试用 `Physics.simulationMode = Script` + `Physics.Simulate(0.02)` 走同一条路径（`Vehicle_Realtime_*` 再用真实玩家循环复核）。存档系统按计划在 P2 引入。

## 3. 数据流

```
L01_cliff_rescue.json ─LevelLoader→ LevelDefinition ─LevelBuilder.Build→ BuiltLevel
      │                                                        │
      │                     （TerrainBuilder 生成网格 + LevelBuilder 摆放车辆/道具/安全区）
      ▼                                                        ▼
MissionSystem（判定/星级）◄── BuildSystem（绳/锚点/滑轮）◄── InputRouter（玩家输入）
      │                                                        ▲
      └── WinchSystem（张力/收放）──► CableLink（绳路/受力）──► VehiclePhysics（车辆）
```

关卡数据独立于代码：新增关卡 = 新 JSON（地形剖面 + 摆放 + 预算 + 星级规则），无需改代码；`Level_L01_DataIsValid` / `Level_L01_DragPathIsClimbable` 在 EditMode 校验数据完整性（拖拽路径可爬坡）。

## 4. 渲染与质量档

| 项 | Mobile 档（WebGL 默认，索引 0） | PC 档（Standalone 默认，索引 1） |
|---|---|---|
| 阴影 | 主光 1 cascade、1024²、soft 关、附加光阴影关 | 4 cascades、2048²、soft 开、附加光阴影开 |
| MSAA / renderScale | 1 / 0.8 | 4 / 1.0 |
| HDR / 深度纹理 | 开 / 关 | 开 / 开 |
| 阴影距离 | 50 | 70 |

- 全局：Linear 色彩空间、固定步长 0.02（`TimeManager`）、Depth Priming 强制关闭（Mac URP 黑屏问题，CrazyGames 官方 issue 列表）。
- 后处理：全局 Volume（`Assets/RescueWorks/Settings/PostProcess.asset`）= Neutral Tonemapping + ColorAdjustments + Vignette + Bloom（两档相同）。
- 图层：Ground(8) / Vehicle(9) / Tool(10) / Prop(11)，绳接触掩码依赖 Ground+Prop。
- **URP 17.3 WebGL 已知缺陷与修复**：URP 总是剥离"阴影关闭"变体并强制开阴影关键字；没有投射阴影的附加光时，比较采样器会绑到默认颜色纹理，Chrome 拒绝所有 URP Lit 绘制 → 场景全空（桌面 GPU 不报错）。修复 = `ShadowOffVariants` 在构建前（Editor）与运行时（`GameBootstrap.Awake`）反射把 `m_StripShadowsOffVariants` / `m_StripAdditionalLightOffVariants` 置 false；构建日志记录 `shadowsOffVariantsKeptOn=3`。详见 `DECISIONS.md` D-003。

## 5. WebGL 构建管线

- 入口：`RescueWorks.Editor.BuildCommands.BuildWebRelease`（菜单 `Rescue Works/Build/WebGL (release, Brotli)`）。
- `ProjectSetup.ApplyWebGlSettings(release)` 逐项设置并回报（IL2CPP、.NET Standard、High stripping、Brotli、ExplicitlyThrownExceptionsOnly、WASM2023、dataCaching、哈希文件名、64/768 MB 内存、OptimizeSize、无 splash/Unity logo、`PROJECT:RescueWorks` 模板、legacy Input Manager）；未知的成员名以警告记录而非失败（Unity 小版本间 API 改名容错）。
- 模板 `Assets/WebGLTemplates/RescueWorks/index.html`：canvas 铺满 iframe（`width/height: 100%`）、无全屏按钮、无 Unity logo、Brotli、进度条用套件配色、错误横幅保留在屏上；缺模板文件直接抛异常终止构建。
- 构建报告：`evidence/logs/build_web_<时间戳>.json`（文件清单、字节数、设置、时长）；构建产物 `release/web/`。
- 本地验证：`tools/serve_web.py`（Brotli Content-Encoding + `application/wasm` MIME，来自 `release/web` 目录而不 chdir，可跨重建持续服务）→ `tools/web_smoke.py`（headless Chrome CDP over pipe，真实按键通关）→ `tools/web_console.sh`（裸控制台采集）→ `tools/web_probe/`（GL 逐程序探针，仅测试用）。

## 6. 测试架构

| 层 | 位置 | 机制 |
|---|---|---|
| 资产/数据校验 | `Tests/Editor/AssetTests.cs`、`RenderSetupTests.cs` | 直接读 Prefab/JSON/RendererData 断言（12 项） |
| 物理/流程 | `Tests/PlayMode/GameplayTests.cs`、`VehicleTests.cs` | 真实关卡 + `Physics.Simulate` 手动推进，关键结论另有真实玩家循环复核（20 项，19 通过 + 1 Ignore；`evidence/tests/playmode-16.xml`） |
| 浏览器 | `tools/web_smoke.py`（19 项检查） | headless Chrome + CDP 管道：真实 keyDown/keyUp、截图、控制台（含浏览器自身的 WebGL 报错）、传输/帧率 |

测试结果 XML 落 `evidence/tests/`，冒烟输出落 `evidence/web_smoke/<日期>/`。

## 7. 平台接缝（为 CrazyGames SDK 预留）

- `PlatformAdapter` 现在打点真实状态（`gameplayStart` 只在真实可玩时触发一次，暂停/结束打 `gameplayStop`）；P5 接 SDK 时换成 `CrazySDK` 调用，模块边界不变。
- 存档将走 CrazyGames 数据模块（1 MB、去抖）；当前无存档（P2 计划），不伪造"已支持"。
- 页面模板已满足：无全屏按钮、canvas 铺满 iframe、键盘事件 preventDefault 空格/方向键、右键菜单屏蔽。
