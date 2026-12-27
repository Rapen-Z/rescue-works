# 测试计划 — Rescue Works（P0 / V0.1）

原则：结论区分 **通过 / 失败 / 未测**；自动化优先（可重复、可归档）；手感、画面、多解法等主观项人工验证并如实记录。

最新一轮（2026-12-19，构建 `evidence/logs/build_web_20261219-005651.json`）：**EditMode 12/12、PlayMode 19 通过 + 1 Ignore、浏览器冒烟 19/19**。被取代的中间结果在 `evidence/tests/iterations/` 与 `evidence/web_smoke/iterations/`，结论只引用下面列出的文件。

## 1. 自动化测试矩阵

### 1.1 Unity EditMode（12 项，全部通过）

运行：
```sh
tools/unity_headless.sh tests-editmode --no-quit -runTests -testPlatform EditMode \
  -testFilter "RescueWorks.Tests" -testResults "$PWD/evidence/tests/editmode.xml"
```
最新结果：`evidence/tests/editmode-13.xml`（2026-12-19，12/12）。

| 测试 | 验证内容 |
|---|---|
| `AssetManifest_IsWrittenAndCountsMatch` | ASSET_MANIFEST.json 与磁盘上的资产一一对应 |
| `ImportedPrefabs_MatchSourceTriangleCounts` | 导入不丢面（对照 GLB 源面数） |
| `CarPrefab_HasFourWheelsAndTwoHooks` / `TruckPrefab_KeepsFunctionalNodesAtModelledPositions` | 功能节点（车轮/绞盘/拖钩）在建模位置 |
| `VehiclePrefabs_StandOnTheGroundPlane` | 车辆落地高度正确 |
| `KitLibrary_ContainsEveryStandaloneAsset` | 资产库引用齐全 |
| `Level_L01_DataIsValid` / `Level_L01_DragPathIsClimbable` | 关卡数据完整；救援拖拽路径坡度可爬 |
| `Project_GameLayersExist` | Ground/Vehicle/Tool/Prop 图层存在 |
| `ToolsAndSurfaceProps_HaveNoSolidColliders_VehiclesAndObstaclesDo` | 碰撞体归属正确 |
| `Render_AllRendererDataAssetsKeepShadowsOffVariants` | 每个 RendererData 保留阴影关闭变体（WebGL 空场景缺陷的防线） |
| `Render_WebTemplateFillsThePageAndHasNoFullscreenButton` | 模板 canvas 100%、无全屏按钮、无 alert、Brotli、无 splash |

### 1.2 Unity PlayMode（20 项：19 通过 + 1 Ignore）

```sh
tools/unity_headless.sh tests-playmode --no-quit -runTests -testPlatform PlayMode \
  -testFilter "RescueWorks.Tests" -testResults "$PWD/evidence/tests/playmode.xml"
```
最新结果：`evidence/tests/playmode-16.xml`（2026-12-19）。机制：真实关卡 + `Physics.Simulate(0.02)` 确定性推进；`Vehicle_Realtime_*` 与 `Game_BootsInRealtimeAndRunsStable` 用真实玩家循环复核。同一解法的任务计时在多次运行间有 0.4 s 左右的波动（如 anchor_pulley 20.9–21.3 s；原因未查，推测与开机后真实帧里的初始微动有关）。

| 测试 | 最新实测值 |
|---|---|
| `Vehicle_TruckDrivesBrakesAndReverses` | 2 s 前进 4.13 m；满刹 0.58 m 内停住；倒车 2.90 m |
| `Vehicle_TowedCarRollsWhereverTheCablePullsIt` | 被拖车 5 s 跟随 9.22 m，驻车卡车位移 0.000 m，峰值张力 18.0 kN |
| `Vehicle_ReleasedCarParksOnGentleSlopeAndRollsOnSteepOne` | 12° 坡停住（0.001 m），20° 坡 3 s 溜 13.18 m |
| `Suspension_RestHeightFollowsTheTargetNotTheSpring` | 静止高度误差 0.8 mm；弹簧 ×4 不变 |
| `Vehicle_Realtime_TruckDrivesAndTheCarRollsDownhill` | 真实循环 dz=9.23 m；25° 坡车 3 s 滚 14.96 m |
| `Cable_RidesOverObstaclesAndPullsAlongTheBentPath` | 绳越障：直弦 13.58 m vs 绳路 14.25 m，2 个接触点，力沿折线 |
| `Pulley_RedirectsThePull` | 滑轮改向：车 −Z 5.89 m，卡车不动 |
| `Winch_TensionIsClampedAndPullsTheTruck` | 峰值钳制 24.0 kN、过载标志、反力 −23,978 N 施加于卡车、驻车位移 ≤ 0.02 m |
| `L01_ReferenceSolutions_CompleteTheRescue` | direct_pull 任务计时 19.5 s、anchor_pulley 21.3 s（其中绞盘阶段 18.0 s / 19.8 s），均 3 星，车损 2.3% / 2.4% |
| `L01_ReelReleasedAtTheZoneEarnsThreeStars` | 入区即松开 E：3 星，车损 2.3%（1 次碰撞，在坡道上）；**按住 E 到结束：2 星，车损 8.4%**——第 2 次碰撞发生在 t=17.9 s、车已在安全区内（+6.1%）；浏览器同一工况的结果面板为车 8%、卡车 4%，即车被收绳拖到钢缆收尽处撞上卡车车尾 |
| `L01_LazyPullFromSpawn_DoesNotComplete` | 直线硬拉 60 s 未通关（卡在崖边，峰值 12.0 kN） |
| `Mission_FailsWhenTheCarFallsAndResetsInstantly` | 失败判定 + 重置 0.1 ms 回初始位姿 |
| `Mission_RescueCountsOnlyInsideTheSafeZone` | 四轮入区并驻停 1.2 s 才结算 |
| `Mission_RetryKeepsTheRigWithoutPulling` | 重置后无任何拉力：direct_pull 的钢缆保留且松弛（0.60 m 松量，张力 0 N，车 1–3 s 位移 0.001 m）；anchor_pulley 的钢缆因 41 m > 40 m 被断开并有提示，锚点/滑轮保留；两套布置重置后都能再次拉动被困车 |
| `Game_BootsInRealtimeAndRunsStable` | 真实循环 3 s 无 NaN、无坠落、gameplayStart 恰 1 次；加载 76 ms |
| `Hud_BarsShowTheirValues` | 张力条宽度 = 张力/额定（7.0 kN / 12 kN → 0.580），损伤条宽度 = 损伤比例（0.558 → 0.558；0.023 → 0.023）；静止时三条均为 0 |
| `Rendering_ShadowKeywordsFollowTheRealShadowCasters` | 渲染一帧后主光阴影关键字跟随真实光源开/关；附加光阴影关键字保持关闭 |
| `Rendering_PoleCastsAShadowOnTheRoad` | **Ignore（未决缺陷 D-SHADOW-1）**：立杆应在地面投下阴影（亮度差 ≥15%）。当前实测 Editor 与 Web 均无可见阴影，故以 Ignore 状态记录缺陷，修复后取消 Ignore |
| `Rendering_TerrainSeenUnderTheRoadTilesSitsBelowTheirTopFace` | 路面板下方的可见地形低于板面（中间 0.040 m、板边 0.013 m；要求 ≥ 0.025 m / 0.008 m），碰撞面保持真实高度（D-RENDER-1） |
| `Rendering_RoadDoesNotChangeWhenTheCameraMovesByAFractionOfAPixel` | 镜头只移动 0.2–0.4 mm 后，变化超过 14/255 的像素占 0.04%（上限 0.1%）；修复前是 8.60% |

回归测试的"红"证据（测试确实能抓到缺陷）：`evidence/tests/red_retry_no_fix.xml` 是在**关闭重试修复**的情况下运行 `Mission_RetryKeepsTheRigWithoutPulling` 的结果——松弛量 −0.11 m、张力 12,000 N、3 s 内车位移 13.957 m、卡车 19.794 m，断言失败。同一目录下的 `red_road_flicker_no_fix.xml` 是**修复路面闪烁（D-RENDER-1）之前**运行两个新回归测试的结果：路面板下方的可见地形比板面低 0.000 m；镜头只移动 0.4 mm 就有 8.60% 的像素变化（修复后 0.04%）。

### 1.3 浏览器冒烟测试（19 项检查，全部通过）

```sh
python3 -I tools/serve_web.py release/web --port 8765 --log evidence/logs/web_requests_2026-12-19.jsonl &
python3 -I tools/web_smoke.py "http://127.0.0.1:8765/?autotest=1" --out evidence/web_smoke/2026-12-19_l01
```
机制：独立临时 profile 的 headless Chrome（DevTools 管道），真实 `Input.dispatchKeyEvent` 按键；URL 带 `?autotest=1`（自检遥测 + F8/F9 脚本化解法）。流程：驾驶/倒车 → 建造模式开关 → 解法 1（F8 + 按住 E 到结算）→ R 重试 → 解法 2（F9 + 按住 E 到结算）→ R 重试 → 解法 1 再来一遍、入区即松开 E（按 HUD 提示操作）→ 907×510 与 1920×1080 → 帧率与传输。输出：`summary.json`、`console.jsonl`、`chrome_stderr.log`、12 张 PNG。任何一项失败退出码非 0。

最新结果：`evidence/web_smoke/2026-12-19_l01/summary.json`（2026-12-19，当前构建）。

| 检查 | 最新实测 |
|---|---|
| 加载与遥测 | unityReady 413 ms，gameplayStart 340 ms |
| W 前进 / S 倒车 | 2.5 s 前进 9.46 m（峰值 18.4 km/h）；倒车 3.45 m |
| B 开/关建造模式 | mode=Build → Drive |
| 解法 1，按住 E 到结算 | 17.7 s 绞盘，遥测峰值 7.5 kN，**Won 31.6 s，2 星**（入区后仍被收绳拖行 4 m 并碰撞，见 D-BAL-1） |
| 重试后无拉力 ×2 | 解法 1：钢缆保留、张力 0.0 kN、车距起点 0.00 m；解法 2：钢缆因"Not enough cable (41 m needed)"断开、锚点/滑轮保留、张力 0.0 kN |
| 解法 2，按住 E 到结算 | 25.8 s，峰值 12.0 kN，**Won 29.0 s，3 星**（入区在 18.3 s，其后 9 s 顶在钳制） |
| 解法 1，入区即松开 E | **Won 21.6 s，3 星**，峰值 8.7 kN（结算读数），0 s 顶钳制 |
| 907×510 / 1920×1080 | canvas 铺满两个官方 iframe 尺寸 |
| 无启动错误横幅 / WebGL 拒绝绘制 / 未捕获异常 | 全部 0 |
| 帧率 | 驾驶 56–67，绞盘 56–63；rAF 59.8–59.9（两种尺寸，最大帧间隔 19 ms） |
| 传输 | 4 请求 / 10,699,445 B（≤ 50 MB 硬指标） |

"红"证据：2026-12-12 构建的旧遥测（`evidence/web_smoke/2026-12-12_l01/console.jsonl`）按同一判据回放（`retry_defect_replay.json`）——重试后第一条遥测张力 12.0 kN，1.3 s 时车已离开起点 5.75 m，判据不通过。

辅助工具：`tools/web_console.sh <url> <秒> <日志>`（纯控制台采集）；`tools/web_gl_dump.py` + `tools/web_probe/`（GL 逐程序统计、阴影贴图/常量读取，仅测试用）。

### 1.4 自动化没有覆盖、靠截图复核发现的问题（记录方法局限）

2026-12-18 的三处缺陷都不是测试先发现的：重试拖车（读遥测发现）、HUD 进度条恒满与提示文案错误（逐张看截图发现）。前两者事后都有回归测试；**画面/排版类问题仍只有人工看图**，P1 起每次构建后必须过一遍 12 张截图并记录。2026-12-19 的路面逐帧闪烁（D-RENDER-1）同样是用户试玩发现的：单张截图看不出翻转。现在每次录屏后用 `tools/frame_flicker.py` 比较相邻帧（结果在 `evidence/T01/flicker/`），作为固定检查。

## 2. 人工验证清单（P0 已做 / 未做）

| 项 | 状态 | 说明 |
|---|---|---|
| 键鼠手感（驾驶/建造/绞盘） | 已做（开发自查） | 截图证据在 `evidence/web_smoke/`；外部玩家手感未收集 |
| 两条解法的真实可玩性 | 已做 | 冒烟测试用真实按键完成三次 |
| 文本在 907×510 可读 | 部分通过 | 截图可读，但左上提示字号偏小（已列入打磨清单） |
| 触屏 | **未测** | 触屏按钮已实现（`GameUI.BuildTouchControls`），无真机验证；移动端未宣称支持 |
| Safari / Firefox / Edge | **未测** | 仅 Chrome 158 验证 |
| 4 GB Chromebook | **未测** | 无设备（CrazyGames T7） |
| 音频 | **未实现** | 场景中只有 AudioListener，无声源；P2 计划 |
| 设置（音量/灵敏度/静音） | **未实现** | P2 计划 |

## 3. 缺陷登记

| ID | 严重度 | 描述 | 状态 |
|---|---|---|---|
| D-SHADOW-1 | 中（视觉） | 实时投射阴影不可见：Editor 与 Web 的阴影 pass 都在跑（GL 日志证实 caster 写入 1024² 深度图、Lit 以 LEQUAL 采样），13 项开关实验（soft/hard、强度、bias、cascade 数、阴影距离、store actions、SRP batcher、light layers、native render pass、renderer features、独立相机）均无效；Web 端强制所有深度比较失败画面会变暗，证明接收端确实读到贴图，但贴图内容为空 | **未决**，以 `Rendering_PoleCastsAShadowOnTheRoad`（Ignore）跟踪；不影响 P0 玩法验收 |
| D-RESET-1 | 高（玩法） | 重试后钢缆保持上一局收短的长度并绷到 12 kN 额定拉力，无人操作就把复位的车和卡车拖走（浏览器：1.3 s 内车离开起点 5.75 m；Editor：3 s 内车 13.96 m、卡车 19.79 m）。2026-12-12 的冒烟"重试通过"只看了 `state=Running`，没看张力，所以漏过 | **已修复（2026-12-18）**：`CableLink.Reslack` 重放绳；放不下时断开并在 HUD 提示。回归：PlayMode + 冒烟两次"重试后无拉力" |
| D-HUD-2 | 中（HUD） | 张力条与两条损伤条始终画满：无贴图的 `Image` 忽略 `fillAmount`。只有数字和颜色是对的，此前所有截图复核都没发现 | **已修复（2026-12-18）**：按值缩放矩形；`Hud_BarsShowTheirValues` |
| D-HUD-3 | 低（HUD） | 车入区后仍按住 E 时，提示先命中"过载——改变拉力方向"或"收松绳"，而不是"松开 E 让它停稳"；重试断缆提示文字深色压深色底 | **已修复（2026-12-18）**：入区提示优先；提示改米白粗体 |
| D-RENDER-1 | 高（画面） | 路面逐帧闪烁：素材路面板的顶面与地形路基面同在 y = 0，两层面共面争夺深度，镜头每帧的微小移动就让整片路面在深色沥青与地形灰色之间翻转。用户在 G0 验收试玩时发现；冒烟和截图都没抓到，因为截图是单帧 | **已修复（2026-12-19）**：只把显示用的地形网格在路面板下压低（`TerrainBuilder.ShelfDip`），碰撞网格不变，模型不动。回归：PlayMode 两项（先红后绿）+ 录屏逐帧对比（镜头静止时逐帧平均差异 1.33 → 0.05） |
| D-BAL-1 | 低（平衡） | 按住 E 不松：直拉时车入区后仍以松绳速度（最高 2.0 m/s）被拖行约 4 m，在钢缆收尽处撞上卡车车尾（车 +6.1%、卡车 4%）→ 丢第 3 星；滑轮组入区后钢缆在滑轮段顶到 12 kN 钳制约 9–11 s 才结算 | 机制已复现（`L01_ReelReleasedAtTheZoneEarnsThreeStars`）；按提示松开 E 即 3 星（浏览器 21.9 s）。P1 打磨候选：入区后卷筒限速、额定拉力下堵转（见 D-PHYS-1） |
| D-PHYS-1 | 低（物理） | 绞盘到额定拉力后仍以 0.3 m/s 收绳（"吃绳"），而不是堵转；松开 E 后绳仍绷着，需按 Q 放绳才能卸力 | P1：改成带滞回的堵转（到额定即停、张力降到 90% 以下恢复）；需重测两条解法与手感 |
| D-BAL-2 | 低（关卡） | anchor_pulley 的绳路 38.97 m（卷筒 39.54 m）/ 40 m：卡车从出生点不前进就连不上（量起 41 m），重试后钢缆被断开需重连 | P1 平衡复核：绳长 42 m 可让该布置在重试后保留钢缆，但会放宽"停车位置"约束，待试玩数据决定 |
| D-HUD-1 | 低 | 左上提示文字在 907×510 偏小；"Winch" 标签与卡车重叠 | 打磨清单（P1） |
| D-CAM-1 | 低 | 树冠可遮挡追车相机（绞盘截图中挡住卡车前半）；初始视角下被困车不易发现 | 打磨清单（P1） |

## 4. 后续阶段测试计划（纲要）

- **P1**：真机触屏（iPhone/Android 浏览器）、Edge/Safari、外部试用者首次操作观察（总指令 §6）、手感迭代（含 D-BAL-1 / D-PHYS-1 的重测）、每次构建后的截图复核。
- **P2**：存档/读档回归、长时间会话内存曲线、更多关卡的数据校验自动化（每关 JSON 必须有两条已验证解法才合入）。
- **P3**：4 GB Chromebook 实机、10 Mbps 网络剖面、P50/P95 帧时间、CrazyGames 官方 Preview 工具。
- **P4**：提交材料核对（封面三尺寸、预览视频双机位）、SDK 事件冒烟。
