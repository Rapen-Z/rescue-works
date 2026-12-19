# CHANGELOG — Rescue Works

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

### 已知问题

- D-SHADOW-1 实时投射阴影不可见（Editor 与 Web 一致；未决，Ignore 测试跟踪）。
- D-BAL-1 按住 E 不松丢第 3 星 / 滑轮组入区后顶钳制（机制已复现，P1 打磨）。
- D-PHYS-1 绞盘到额定拉力后不堵转（吃绳），P1。
- D-BAL-2 anchor_pulley 绳长 38.97 / 40 m：从出生点连不上，重试后需重连钢缆，P1 平衡复核。
- 打磨项：提示字号 907×510 偏小、树冠遮挡相机。
- 未测：4 GB Chromebook、Edge/Safari/Firefox、真实 CDN、触屏真机、wasm 堆内存、真实玩家。

### 设计对照（总指令 P0 退出条件）

| 条件 | 状态 |
|---|---|
| 至少两条真实成功解法 | 通过（PlayMode + 浏览器真实按键；两条都是 3 星） |
| 失败重试 ~1 s | 通过（实测 0.1–0.3 ms；2026-12-18 修复了重试后钢缆拖车的缺陷） |
| 物理稳定 | 通过（18 项 PlayMode 中 17 项通过；50 Hz 固定步长） |
| 浏览器启动 | 通过（Chrome 158 端到端；其余浏览器未测） |
| 性能问题明确且可控 | 通过（10.7 MB / 56–63 fps / 风险清单见 PERFORMANCE_REPORT §6） |
