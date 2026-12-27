# CHANGELOG — Rescue Works

## 未发布 — S1 核心物理与首关（T02–T05，进行中）

### T02 — 驾驶、输入配置与镜头（2026-12-26）

- **15° 坡上能起步**：驱动加了扭矩曲线（静止 1.8 倍，2.5 m/s 回到 1 倍；倒车 0.85 倍）。坡上停车 5 s 滑动 1 mm，倒车上坡 4 s 走 4.1 m，前进上坡 5.8 m。平地满油门 2 s 由 4.1 m 变为 5.5 m，最高速不变（54 km/h）。这是手感变化，请在 G1 试玩确认。
- **传送后不再被弹起（D-PHYS-2，本任务发现）**：重试或回到出生点后的第一步，防倾杆用的是传送前的车轮接地点；车横放在半空时会被转出 10.5 rad/s。现在这一步防倾杆不工作（回归测试 10.54 → 0.00 rad/s）。
- **翻车有判定和提示**：车身横过来 2 s 后提示"按 R 或重试按钮"；重试回到出生点、四轮着地；翻车不算任务失败。
- **输入配置（`ControlMap`）**：一张表管所有按键、屏幕按钮、HUD 键名和工具键。Tab 不再切换工程模式（浏览器里它移动焦点）；Enter、Backspace、F1–F15 不占用；失焦 / 暂停时释放全部输入。
- **镜头**：平滑时间 0.18 s（设计种子值）；镜头和卡车之间有树冠时这棵树不画，移开后 0.4 s 画回来（D-CAM-1，Editor 里验证，画面观感待 T05）。
- **急转与帧率**：慢车满舵半径 5.5 m；11 m/s 入弯满舵不翻；60 / 144 / 165 Hz 下同一段驾驶速度差 ≤ 0.4 m/s、航向 ≤ 2.2°。
- **测试**：PlayMode 25 → 33 项（32 通过 + 1 忽略），EditMode 12 → 16 项；`evidence/T02/`。
- **未做**：浏览器里的手感、镜头遮挡观感、触屏按钮、录屏随 T05 的 Web 构建。

### T03 — 钢索、锚点与绞盘（2026-12-26）

- **绞盘到额定拉力就停转（D-PHYS-1）**：钢缆卡住时按住 E，卷筒不再继续收绳。之前张力到 12 kN 后仍以 0.3 m/s 收绳，负载不动、绳却被吃掉（测试里 8 s 收走 2.29 m）；现在绳在额定拉力上、绳路又没有在变短，卷筒就停住（同一测试 0.01 m）。
- **过载先警示、后断开**：卡住 0.35 s 后张力计旁出现 `OVERLOAD n.n s` 倒计时；倒计时内松开 E 或按 Q 放绳，钢缆保留；按满 4 s 绞盘松开钢缆，并提示去工程模式重新布线。重新布线后照常牵引。
- **车进安全区后不再拖车（D-BAL-1）**：四轮入区后绞盘保持绳长，按住 E 与松开 E 结果相同（都是 3 星、0 次碰撞；之前按住是 2 星）。
- **绳长 42 m（D-BAL-2）**：滑轮组方案从出生点需要 41 m，重试后钢缆保留，不用重连。
- **失焦与暂停释放输入**：窗口失焦或暂停时清掉所有按住的键和屏幕按钮，恢复后不会自己继续驾驶或绞盘。
- **设计种子值**：每帧最多 4 个物理步（`Time.maximumDeltaTime` 0.08 s）、松绳卷速 1.5 m/s、入区保持 2 s、静止车速阈值 0.35 m/s。
- **测试**：PlayMode 20 → 25 项（24 通过 + 1 忽略）；先在未修复的代码上跑红（`evidence/tests/red_winch_no_fix.xml`）；新增 20 轮连接 / 断开 / 重置无残留、失焦释放输入、过载时序、松索不牵引等测试和每 0.1 s 的张力日志（`evidence/T03/`）。
- **未做**：浏览器里的同一套行为（遥测、录屏）随 T05 的 Web 构建复核。

## 0.1.0 — P0 / V0.1

首个可玩 Web 垂直切片。全量清单见 `PROJECT_STATUS.md`（通过 / 失败 / 未测）。

### 2026-12-05 → 2026-12-12 — 首个可玩版本

- **关卡 L01「Cliff Edge Rescue」**：数据驱动（`Resources/Levels/L01_cliff_rescue.json`）——山地悬崖现场、被困轿车、护栏缺口、碎石坡道、安全区；两条结构不同的已验证解法（direct_pull / anchor_pulley）+ 反例（直线硬拉不可通）。
- **核心系统**：`VehiclePhysics`（WheelCollider 悬架/摩擦曲线/被拖助力/速度守卫）、`CableLink`/`WinchSystem`（绳路凸包、张力弹簧钳制额定值、过载警示、矢量受力）、`BuildSystem`（钢缆/锚点/滑轮/删除、预算、撤销）、`MissionSystem`（四轮入区结算、星级、0.1 ms 重置）、`ChaseCamera`、`GameUI`（HUD/建造面板/触屏按钮）、`InputRouter`、`PlatformAdapter`。
- **Web 构建**：Brotli 发布配置（IL2CPP/OptimizeSize/哈希文件名/WASM2023/无 splash）、自定义页面模板、构建报告 JSON 落盘。
- **修复 URP 17.3 WebGL 空场景缺陷**（`ShadowOffVariants`，构建前+运行时）。
- **工具**：`unity_headless.sh`、`serve_web.py`（Brotli/MIME 正确、跨重建稳定）、`web_smoke.py`、`web_console.sh`、`web_gl_dump.py` + `web_probe/`、`validate_glb.py`、`prepare_artkit.py`。
- **文档**：游戏/物理/关卡/技术/测试/性能/美术/授权/市场/竞品/CrazyGames 矩阵/Steam/留存；`ASSET_MANIFEST.json`（19 GLB + 14 PNG）。

### 2026-12-18 — P0 收尾（T00 基线之前）

**修复**

- **D-RESET-1 重试后钢缆绷紧拖走车辆**：重试保留布置，但上一局收短的绳没有被重新放出，重置后立刻绷到 12 kN 额定拉力，无人操作就把两车拖走（Editor：3 s 内车 13.96 m、卡车 19.79 m；浏览器旧构建：1.3 s 内车离开起点 5.75 m）。现在 `CableLink.Reslack` 按新绳路重放绳；放不下时断开钢缆、保留锚点/滑轮并在 HUD 提示。2026-12-12 的冒烟检查只看了 `state=Running`，没看张力，所以漏过。
- **D-HUD-2 张力条与损伤条恒满**：无贴图的 `Image` 忽略 `fillAmount`，三条进度条在任何数值下都画满。改为按值缩放矩形。
- **D-HUD-3 提示与文案**：车入区后按住 E 时提示改为"松开 E 让它停稳"（原来先命中"过载——改变拉力方向"）；重试断缆提示改为米白粗体（原来深色压深色底）。

**新增测试与证据**

- PlayMode：`Mission_RetryKeepsTheRigWithoutPulling`、`Hud_BarsShowTheirValues`、`L01_ReelReleasedAtTheZoneEarnsThreeStars`（18 项：17 通过 + 1 Ignore）。
- 浏览器冒烟 16 → **19 项**：每次重试后检查"无拉力"（钢缆保留且松弛 / 断开且有提示），以及"入区即松开 E 得 3 星"的基线工况。
- 红证据：`evidence/tests/red_retry_no_fix.xml`（关闭修复运行回归测试）、`evidence/web_smoke/2026-12-12_l01/retry_defect_replay.json`（旧构建遥测按新判据回放）。

**更正的记录**

- 2026-12-12 记为平衡问题"解法 2 全程顶 12 kN 钳制（坡段太陡）"不成立：那是 D-RESET-1 让车偏离起点 7 m 后才布线造成的，爬坡段实际 6–7.8 kN。真实问题是入区后仍按住 E：直拉时车被拖行约 4 m 撞上卡车车尾（车损 8%、卡车 4%，丢第 3 星）；滑轮组入区后 9 s 顶在钳制。
- 解法计时口径：任务计时 19.5 s / 21.3 s（绞盘阶段 18.0 s / 19.8 s），旧文档混用了两个时钟。
- 关卡几何：崖肩为四段、水平 3.4 m 内下降 3.6 m（最陡 57.5°）；坡道 35.0°、弦长 15.87 m；旧文档的"63° 崖壁、~33° 坡道"有误。
- 构建报告里 `totalSizeBytes` 只统计入口页（4,927 B），改名为 `unitySummarySizeBytes`；实际输出以 `outputBytes` 为准，构建日志同步改为打印实测体积和警告数。

**工程管理**

- 按用户的续开发手册（`游戏规划/`，2026-12-15）执行 **T00**：本地备份、Git 基线（`main`）、构建以 ZIP + SHA-256 单独交付（不再入库）、`BASELINE.md` / `TASK_LOG.md` / 模板化 `PROJECT_STATUS.md`、`evidence/T00/`。
- 仓库按用户决定建为**公开**：<https://github.com/Rapen-Z/rescue-works>，基线 = 标签 `t00-baseline`（根提交 `ffcef990…`），首次推送已核对远端 SHA。公开前清洗了证据中的主目录路径，提交身份改用 GitHub noreply 邮箱（`DECISIONS.md` D-017）。

### 2026-12-19 — T01 现状审计（S0，停在 G0）

**新增文档**

- `CURRENT_STATE_AUDIT.md`：49 项功能对照（功能 → 代码位置 → 证据 → 缺口 → 任务 ID：已验证 23、部分 7、未实现 12、未测 4、失败 1、待验收 2）；可重现的构建 / 运行记录；缺陷表（统一分级：未决 8 个，P0 0 个、P1 3 个、P2 4 个、P3 1 个）；未测项；模型对比；平台规则与竞品复核；可跳过实现的后续任务；G0 送审材料。

**新增工具与证据**

- `tools/web_record.py`（Chrome 逐帧抓取）和 `tools/encode_recording.py`（Blender 编码）：当前画面与操作的实录 72.8 s，两次救援都是 3 星。MP4 与原始帧在工程目录之外，不入库。
- `tools/kit_vs_project.py`：工程里的 19 个模型、63,964 个三角面、14 张 UI 图与收到的 V0.1 套件逐字节一致，没有降级。
- `evidence/T01/`：重新运行的浏览器冒烟 19/19、录屏元数据与 11 张静帧、模型对比、阶段包验收表 5 项（开发方自检）、竞品与规则复核记录。
- `docs/CRAZYGAMES_REQUIREMENTS.md` §11、`docs/COMPETITOR_ANALYSIS.md` §5：2026-12-19 复核。平台硬性数值未变，补记 5 条此前没有记录的规定或风险；读过的浏览器竞品里仍没有"布置锚点 / 滑轮 + 绞盘救援"类游戏。

**没有改动**：`unity/` 下的任何文件。被测构建仍是 `release/RescueWorks_web_0.1.0_2026-12-18.zip`。

### 2026-12-19 — G0 验收反馈：路面闪烁（D-RENDER-1）

用户试玩 2026-12-18 的构建时发现"路面渲染一直在闪"。

- **原因**：关卡把 16 块素材路面板（`rw_road_segment_8m`，顶面在板子自身的原点高度）铺在 y = 0 的路基上。两层完全共面，每个像素属于深度比较的胜者，而胜负随镜头每帧的微小移动翻转，整条路就在深色沥青和地形灰色之间跳。之前的冒烟和截图复核没有发现，因为截图是单帧。
- **修复**：只把显示用的地形网格在路面板下压低（`TerrainBuilder.ShelfDip`：中间 4 cm、板边 1 cm、板外 1 m 内回到原高度）；碰撞网格保持真实高度，车轮仍贴在路面的可见表面上。素材模型和道具都没有动。
- **验证**：PlayMode 新增 `Rendering_TerrainSeenUnderTheRoadTilesSitsBelowTheirTopFace`（几何间隙）和 `Rendering_RoadDoesNotChangeWhenTheCameraMovesByAFractionOfAPixel`（画面稳定性），修复前失败、修复后通过（红色结果 `evidence/tests/red_road_flicker_no_fix.xml`）。浏览器录屏逐帧对比（新工具 `tools/frame_flicker.py`）：镜头静止时整幅画面的逐帧平均差异 1.33 → 0.05。全量回归 EditMode 12/12、PlayMode 19 + 1 Ignored、冒烟 19/19。
- **交付**：`release/RescueWorks_web_0.1.0_2026-12-19.zip`（10,703,172 B / 5 文件；SHA-256 见同名 `.sha256`），新录屏 72.9 s（`evidence/T01/recording.json`）。证据与前后对比在 `evidence/T01/flicker/`。

### 已知问题

分级口径见 `CURRENT_STATE_AUDIT.md` §4。**P0：无。**

- **P1（G1 之前）**：D-TEST-1 工程模式的真实鼠标布线在浏览器里没有任何验证证据（冒烟和录屏都用 F8 / F9 布线）；D-CAM-1 绞盘时树冠挡住卡车。
- **P1（G2 之前）**：D-SHADOW-1 实时投射阴影不可见（Editor 与 Web 一致；13 项实验未解决）。
- **P2（发布候选之前）**：D-BAL-1 按住 E 不松，车入区后被拖行约 4 m 撞上卡车、丢第 3 星；D-PHYS-1 绞盘到额定拉力后不堵转；D-HUD-1 907×510 下提示字偏小；D-AUTO-1 自测开关随发布构建编译。
- **P3**：D-BAL-2 anchor_pulley 绳路 41 m > 40 m：从出生点连不上，重试后钢缆被断开需重连。
- **未测**：4 GB Chromebook、Edge / Safari / Firefox、真实 CDN、触屏真机、失焦暂停、wasm 堆内存、鼠标布线、真人试玩、名称商标、Windows 构建。

### 设计对照（总指令 P0 退出条件）

| 条件 | 状态 |
|---|---|
| 至少两条真实成功解法 | 通过（PlayMode + 浏览器真实按键；两条都是 3 星） |
| 失败重试 ~1 s | 通过（实测 0.1–0.3 ms；2026-12-18 修复了重试后钢缆拖车的缺陷） |
| 物理稳定 | 通过（18 项 PlayMode 中 17 项通过；50 Hz 固定步长） |
| 浏览器启动 | 通过（Chrome 158 端到端；其余浏览器未测） |
| 性能问题明确且可控 | 通过（10.7 MB / 56–63 fps / 风险清单见 PERFORMANCE_REPORT §6） |
