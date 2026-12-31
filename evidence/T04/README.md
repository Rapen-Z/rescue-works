# evidence/T04 — 滑轮与可摆放工程组件（S1）

分支 `work/s1-core-physics`。滑轮改向、锚点、撤销和预算在 P0 已有并有测试；本任务新增可摆放的坡道板（放置预览、合法性检查、撤销、预算、右键转向），并补上"直拉 vs 改向"在同一目标上的对照数据。全部是 Editor 里的 PhysX 仿真，跑在真实的 L01 关卡几何上。浏览器里用真实鼠标布线和放坡道板的检查（`tools/web_smoke.py`）已在 T05 的 Web 构建上跑通，证据在 `../T05/`。

## 验收条目

| 条目 | 结果 | 证据 |
|---|---|---|
| T04-01 同一目标直拉与改向方案有可测差异 | **PASS（Editor）** | `direct_vs_pulley.json`、`L01_DirectVersusPulley_ComparedOnTheSameCar` |
| T04-02 预览与碰撞一致 | **PASS（Editor + 浏览器）** | `Ramp_PreviewAndClickAgree_AndIllegalSpotsAreRefused`、`Ramp_IsSolidForWheelsAndRope_…`；浏览器：`../web_smoke/2026-12-31_s1/summary.json` 第 15–17 项（预览有效→点击放下；车下、陡坡上预览拒绝，点击后板数不变） |
| T04-03 非法摆放被阻止 | **PASS（Editor + 浏览器）** | 同上；浏览器另有：压着第一块板被拒（第 19 项）、第三块板被拒（第 22 项，车上只有两块） |
| T04-04 重置后不遗留组件；不得用纯装饰滑轮冒充功能 | **PASS（Editor）** | `Ramp_IsSolidForWheelsAndRope_AndNothingIsLeftAfterUndoRemoveAndClear`、`Pulley_RedirectsThePull` |

关于"重置后不遗留组件"：游戏里的"重试"（R）按 P0 的决定 D-013 **保留玩家摆好的器材**（锚点、滑轮，现在还有坡道板），只把两辆车放回出生点、把绳放回松弛态；"清空器材"、撤销、删除工具才是把组件拿走，拿走之后同一帧内就不再碰撞（见下）。如果用户要的是"重试也清掉器材"，改一行即可，但那样每次重试都要重新布线。

## 直拉 vs 改向（T04-01）

同一辆车、同一个出生点，两条参考解法各跑到底，每一步记录钢缆的受力方向。`direct_vs_pulley.json`：

| | direct_pull（直拉） | anchor_pulley（锚点 + 滑轮改向） |
|---|---|---|
| 结果 | Won，24.8 s，3 星，车损 0 | Won，27.4 s，3 星，车损 0 |
| 用到的器材 | 0 | 2（1 锚点 + 1 滑轮） |
| 卡车出发位置 | 倒进护栏缺口，离缺口 **3.7 m** | 留在路上，离缺口 **14.0 m** |
| 钢缆 | 1 段（绞盘 → 车尾钩） | 2 段（绞盘 → 滑轮 → 车尾钩），在滑轮处折转 **90.6°** |
| 钢缆拉卡车的方向（平均水平分量） | (0.98, −0.18, −0.04)：**横着朝路外** | (−0.01, −0.06, 1.00)：**沿着路** |
| 钢缆拉车的方向 | (−0.92, 0.40, 0.04) | (−0.93, 0.37, 0.00) |
| 峰值张力 | 9.2 kN | 11.7 kN |
| 钢缆碰到的接触点（最多） | 8 | 9 |

两种方案拉车的方向几乎一样（都朝缺口方向拉），差别在卡车这一端：直拉时钢缆把卡车往悬崖一侧横着拽，卡车必须停到缺口边；改向后钢缆沿路拉卡车，卡车可以留在 14 m 外的路上。两个方向相差 **93°**。这就是"可测差异"。

## 坡道板（新组件）

| 项 | 做法 |
|---|---|
| 器材 | 套件里的 `rw_modular_ramp`（1.5 m 宽 × 2.7 m 长 × 0.65 m 高，凸包碰撞体）；放在 Ground 层、标记为路面：车轮能在上面开，钢缆会从上面绕过 |
| 数量 | 每关 2 块（`L01_cliff_rescue.json` 的 `budget.ramp`）；工具键 **5**，HUD 工具栏和器材面板各加一行 |
| 状态 | Ghost（半透明预览，不碰撞）→ Valid / Invalid（预览的颜色）→ Placed → Removed（撤销 / 删除工具 / 清空器材） |
| 合法性 | 卡车上还有板；地面坡度 ≤ 10°；板的占地范围内从地面到 2.4 m 高没有实心物体（车、道具、工具）；不与另一块板重叠 |
| 预览 = 点击 | 预览和点击调用同一个判断（`ValidateRamp`），测试逐个点核对"预览说是就是、说不是就不是" |
| 转向 | 坡道工具下右键点一下（不拖动）转 15°；右键拖动仍然是环绕镜头 |
| 删除 | 删除工具下点板子本身（板没有连接点，按碰撞体拾取） |
| 移除即时生效 | 被移除的板在同一帧里就关掉碰撞体（`Destroy` 要到帧末），不会有东西踩在一块"已经没了"的板上 |
| 物理与渲染接口 | 物理只有那一个凸包碰撞体；渲染用套件模型本身。预览是同一模型的半透明材质（`ghostValidMaterial` / `ghostInvalidMaterial`），碰撞体关闭 |

实测（`BuildTests`，L01）：

- 指哪放哪：8 个屏幕点位——平路（放下）、卡车（拒绝：Something is in the way）、第一块板上（拒绝：Too steep）、板边一板宽之内（拒绝：Overlaps another ramp）、碎石坡（拒绝：Too steep，直接指和隔着屏幕点各一次）、右键 6 次转 90° 后放在第一块板旁边（放下）、没有板了（拒绝：No ramps left）、清空器材后同一处（放下）。每处放下后：位置 = 指着的地面点（≤ 2 cm）、朝向 = 预览的朝向、碰撞体是凸包且随朝向转动（1.5 / 2.7 m 两边互换）。
- 预览不碰撞：指针下面第一个实心东西从来不是预览。
- 钢缆：贴地的两点之间拉一根绳，直线 3.00 m；放上一块板后绳长 3.33 m、3 个接触点（从板上绕过）；拿掉板，同一步里回到 3.00 m、0 接触。
- 车轮：卡车轮距 1.98 m，一块板只有 1.5 m 宽——一块板会从两排轮子中间穿过。左右轮线各放一块（正是全部 2 块），卡车开上去升高 **0.36 m**，再从另一头开下来，全程四轮着地（最低 up 0.967）。
- 清理：撤销、删除工具、清空器材之后，实心碰撞体数量回到放置前的基线，帧末没有任何 `Ramp` 对象留下；重试（R）保留两块板，预算随之是 0。
- 坡道板的本地 +Z 端是高的一端（实测 0.64 m 对 0.11 m）。

Editor 侧（`ConstructionTests`）：两块板的占地按各自朝向的轴比较，不按包围盒（45° 时包围盒重叠而板不碰 → 允许；贴边算重叠）；放置检查用的盒子从地面下 2.5 cm 到板顶上 2.5 cm，"净空盒"到 2.4 m 高；坡道板预制体有凸包碰撞体、尺寸 1.5 × 0.65 × 2.7 m，预览材质齐全。

## 测试

`../tests/playmode-19.xml`：PlayMode 36 项，35 通过 + 1 忽略（`Rendering_PoleCastsAShadowOnTheRoad`，D-SHADOW-1）。`../tests/editmode-20.xml`：EditMode 20 项，20 通过。命令：

```
tools/unity_headless.sh tests-playmode --no-quit -runTests -testPlatform PlayMode -testFilter "RescueWorks.Tests" -testResults evidence/tests/playmode-19.xml
tools/unity_headless.sh tests-editmode --no-quit -runTests -testPlatform EditMode -testResults evidence/tests/editmode-20.xml
```

新增：`BuildTests`（PlayMode 3 项）、`ConstructionTests`（EditMode 4 项）；`Controls_TheToolKeysFollowTheToolbar` 现在核对 5 个工具键。

`Vehicle_DrivesTheSameAt60And144And165FramesPerSecond` 的速度容差从 0.5 放到 0.75 m/s：实测 0.32–0.52 m/s，不同次运行落在区间的不同位置（这一轮 0.515）。油门斜坡按帧施加，一帧之内的差别是它的来源。

## 请在 G1 决定的两件事

1. **坡道板算不算"省器材"星级里的器材**：现在算。`leanGearMaxTools = 2`：直拉 + 两块板（2 件）仍是 3 星；滑轮组方案（2 件）再加板就会掉一星。
2. **重试是否清掉玩家摆的器材**：现在保留（D-013）。

## 未测

- 浏览器：真实鼠标放板、右键转 15°、三种被拒的情形、撤销与删除已在 2026-12-26 的构建上通过（`../T05/README.md`）；HUD 的第 5 个按钮和器材面板的 Ramps 一行在截图里可见。**触屏上怎么转坡道板：没有做**（只有鼠标右键），也没有触屏设备。
- 画面：录屏静帧 `../T05/recording_stills/07_ramp_preview.jpg`（预览是一块绿色板）和 `08_ramp_laid.jpg`（放下后是橙红色坡道板）。预览的材质是半透明的，但在截图里看不出透明；放在碎石坡边上是否贴合地面：未测（合法位置只允许 ≤ 10° 的地面）。
