# evidence/T03 — 钢索、锚点与绞盘（S1）

分支 `work/s1-core-physics`。T03 先于 T02 执行：用户在 G0 验收时要求"物理学层面的东西稍微调整一下"，T03 处理的正是其中三项已登记的绞盘缺陷。本目录的测试都是 Editor 里的 PhysX 仿真，跑在真实的 L01 关卡几何或一块平地测试场上；浏览器里的同一套行为（遥测、录屏）在 T05 的 Web 构建上复核，证据在 `../T05/`。

> **2027-01-01 更新（G1 反馈，`DECISIONS.md` D-034 / D-035 / D-036）**：① 绳长 42 → 46 m（参考解法的锚点移到路肩，从出生点算绳路 43.6 m），两条解法重试后钢缆仍都保留；② 车四轮入区后除了绞盘停转，被困车还拉起驻车制动（220 N·m/轮，滑行 0.33 m 停住）——没有它，车会自由滑行 6.4 m 从安全区另一头滑出去；③ 传送时车轮本来在转才落定 0.12 s（重试后车不再自己走掉，D-RESET-2）。`L01_LazyPullFromSpawn…` 的数字基本不变（25.5 s 堵转、25.8 s 警告、30.2 s 松开）。浏览器：六次救援收绳 21.9 / 21.8 s（原 23.9 / 26.6 s），过载保护按 E 后 30.8 s 断开。下文数字是 2026-12-26 的。

## 改了什么

| 行为 | 之前 | 现在 |
|---|---|---|
| 钢缆卡住时按住 E（D-PHYS-1） | 张力到额定 12 kN 后卷筒仍以 0.3 m/s 收绳：负载不动，绳却被"吃掉" | 绳在额定拉力上、且绳路不再变短 → 卷筒停转（堵转），绳长保持 |
| 过载反馈 | 只有 `OVERLOAD` 字样，不会发生别的 | 堵转 0.35 s 后 `OVERLOAD n.n s` 倒计时；倒计时内松开 E 或按 Q 放绳，钢缆保留；持续 4 s 绞盘松开钢缆（过载保护），HUD 提示去工程模式重新布线 |
| 车进安全区后仍按住 E（D-BAL-1） | 车被继续拖向卡车（Editor：入区后被拖到卡车车尾，车损 8.4%，2 星；浏览器旧构建：拖行约 4 m） | 车四轮入区后绞盘自动停止收绳、保持绳长；按住 E 与松开 E 结果相同 |
| 滑轮组方案重试后钢缆被断开（D-BAL-2） | 出生点连滑轮组需 41 m 绳 > 40 m，重试时断缆、要重新布线 | 绳长 42 m，两条参考解法的钢缆在重试后都保留 |
| 失焦 / 暂停 | 窗口失焦会暂停，但按住的键和屏幕按钮不释放，恢复后可能自己继续绞 | `InputRouter` 在失焦和暂停时释放全部按住的输入；恢复后不自行继续 |
| 设计种子值 | — | 固定步 0.02 s、每帧最多 4 个物理步、松绳卷速 1.5 m/s、入区保持 2 s、静止车速阈值 0.35 m/s、张力预警线 75%、重试 < 1 s（实测 0.1 ms） |

状态机（`WinchSystem.State`）：`Detached`（无钢缆）→ `Attached`（已布线、卷筒不动）→ `Retracting` / `PayingOut` → `Overload`（要求收绳但堵转超过 0.35 s）→ 堵转满 4 s 回到 `Detached`。力仍然只在固定物理步里由 `CableLink` 施加，视线（`LineRenderer`）只画约束算出来的结果。

设计种子的映射：`fixed_step_seconds` 0.02 = `Time.fixedDeltaTime`（未改）；`max_substeps` 4 = `Time.maximumDeltaTime` 0.08 s；`camera_smooth_seconds` 0.18 在 T02 的 `ChaseCamera`；`stable_seconds` 2 = `L01_cliff_rescue.json` 的 `winHoldTime`（原 1.2）；`target_speed_mps` 0.35 = `LevelDefinition.restSpeedMax`（原 0.45）；`winch_speed_mps` 1.5 = `WinchSystem.UnloadedSpeed`（松绳时的卷速，原 2.0；额定拉力下 0.3 m/s 不变，属引擎内标定值）；`tension_warn_fraction` 0.75 = `WinchSystem.WarnFraction`；`max_tension_fraction` 1.0 = 堵转阈值取额定拉力的 95%（带 10% 回差），过载保护在堵转 4 s 后触发；`reset_target_seconds` 1 = 实测重试 0.08–0.10 ms。

## 先红后绿

`../tests/red_winch_no_fix.xml`：修复前运行同一批回归测试（2026-12-26，未改动的 `WinchSystem` / `CableLink` / 关卡数据）。

| 测试 | 修复前 |
|---|---|
| `Winch_StallsAtTheRatedPullInsteadOfEatingRope` | FAIL：张力到额定后又被收走 **2.292 m** |
| `L01_ReelReleasedAtTheZoneEarnsThreeStars`（按住 E 到结算） | FAIL：**2 星**（车入区后 2 次碰撞，车损 8.4%） |
| `Mission_RetryKeepsTheRigWithoutPulling`（滑轮组） | FAIL：重试后钢缆**被断开** |
| `Winch_SlackLinePullsNothingUntilTaut` | PASS（松索本来就不产生牵引，作为回归保留） |

## 修复后的测试

`../tests/playmode-17.xml`：PlayMode 25 项，24 通过 + 1 忽略（`Rendering_PoleCastsAShadowOnTheRoad`，D-SHADOW-1，与 T03 无关）。命令：`tools/unity_headless.sh tests-playmode --no-quit -runTests -testPlatform PlayMode -testFilter "RescueWorks.Tests" -testResults evidence/tests/playmode-17.xml`。

| 测试 | 实测 |
|---|---|
| `Winch_StallsAtTheRatedPullInsteadOfEatingRope` | 负载不动：到额定后 8 s 里只再收了 **0.010 m**（卷筒停在"绳路 − 额定伸长量"处）；卷筒速度 0；状态 `Overload` |
| `Winch_OverloadWarnsBeforeTheCutOut_AndLettingGoInTimeKeepsTheLine` | 堵转 0.46 s → 警告 0.98 s；2.0 s 时松开 E：钢缆保留、警告消失；再按住：堵转 0.02 s → 警告 0.36 s → 4.02 s 松开钢缆（警告后 3.66 s）；状态序列 Retracting → Overload → Attached → Retracting → Overload → Detached；重新布线后又能拉到额定 |
| `Winch_SlackLinePullsNothingUntilTaut` | 放出 3.6 m 松绳后静置 3 s：张力 0、两车位移 0.000 m、任一节点受力 0；卡车开走 3.74 m 后才开始受力，6 s 后卡车 24.49 m、车 21.47 m（绳长差 20.89 m，即车走过的路 = 被收短的绳）；车最多比卡车快 3.28 m/s（绳上的瞬时窜动），从未被甩到卡车前面 |
| `L01_ReelReleasedAtTheZoneEarnsThreeStars` | 松开 E 与按住 E：都是 **3 星、0 次碰撞**，车停在离卡车 3.82 m 处（两 种操作结果相同） |
| `L01_ReferenceSolutions_CompleteTheRescue` | direct_pull 23.8 s / 3 星 / 峰值 9.2 kN；anchor_pulley 26.4 s / 3 星 / 峰值 11.5 kN（原 18.0 s / 19.8 s：入区保持由 1.2 s 改为 2 s，松绳卷速由 2.0 改为 1.5 m/s） |
| `Mission_RetryKeepsTheRigWithoutPulling` | 两条解法重试后钢缆都保留，松弛 0.60 m，峰值张力 0 N，1–3 s 内车移动 0.001 m，卡车离出生点 0.061 m，重试 0.08–0.10 ms |
| `L01_LazyPullFromSpawn_JamsAtTheRailAndTheWinchLetsGo` | 从出生点直拉：车被拖过碎石坡 25 m 后卡在路肩下，绳 25.5 s 起持续在额定拉力，25.9 s 过载警告，30.2 s 钢缆松开（警告后 4.3 s）；E 仍按住时卡车移动 0.006 m、张力 0；重新按参考方案布线后恢复牵引 |
| `Winch_TwentyConnectDisconnectResetCyclesLeaveNothingBehind` | 20 轮布线→拉≥1 m→四种方式收场（清空器材 / 重试保留钢缆 / 删除钢缆 / 过载保护），每轮后：钢缆对象 0、线渲染器 / 刚体 / 关节回到基线、建造系统记录为空、绞盘 `Detached`、张力 0；静置 1.5 s 车与卡车位移 ≤ 0.001 m；第 21 次布线照常拉车 |
| `Winch_FocusLossAndPauseReleaseHeldInputs` | 按住屏幕绞盘键 + 制动时失焦：暂停、输入全部释放；恢复后绞盘不自行收绳（2 s 内张力 0）；手动暂停同样释放；再按一次又能绞 |
| `Winch_TensionIsClampedAndPullsTheTruck`、`Cable_RidesOverObstaclesAndPullsAlongTheBentPath`、`Hud_BarsShowTheirValues` 等 | 通过（钳制测试的收绳时长由 12 s 改为 3 s：现在 4 s 堵转后会过载保护） |

参考解法的逐 0.5 s 轨迹：`reference_solutions_2026-12-26.txt`。

## 张力日志

`tension/*.csv`，每 0.1 s 一行：`scenario,t_s,tension_N,spool_m,path_m,load_ratio,reel_in,reel_out,contacts`。

| 文件 | 场景 |
|---|---|
| `…L01_ReferenceSolutions_…csv` | `l01_direct_pull`、`l01_anchor_pulley`：两条参考解法全程 |
| `…L01_ReelReleasedAtTheZone_…csv` | `l01_direct_pull_released`、`l01_direct_pull_held`：同一解法松开 E / 按住 E，两列数值在入区后重合 |
| `…L01_LazyPullFromSpawn_…csv` | `l01_lazy_pull`：额定拉力上的堵转（`spool_m` 不再下降）直到松开 |
| `…Winch_OverloadWarns…csv` | `overload_key_held_2s`、`overload_key_released`、`overload_key_held_to_cutout`、`overload_rerigged`：平地测试场 |
| `…Winch_StallsAtTheRatedPull…csv` | `stall_stump`：卡在树桩上 8 s，卷筒停转 |
| `…Winch_SlackLinePullsNothingUntilTaut…csv` | `slack_idle`、`slack_tow`：松索静置、卡车开走拖车 |

## 过程中的一处返工

第一版堵转模型把绳长的下限定为"绳路 − 额定张力 ÷ 绳刚度"（0.046 m）。跑参考解法时整次救援被压到 0.25 m/s、75 s 还通不了关：这根"钢缆"的张力主要来自阻尼项（16000 N·s/m），带载时本来就有约 0.1 m 的伸长，下限把正常的收绳也卡住了。改为"绳在额定拉力上、且绳路没有在变短"才算卡住，参考解法恢复到 24–26 s。那一轮的测试 XML 被后续运行覆盖，没有单独保留。

## 观察到但没有改的

- **"直线硬拉"并不是卡在护栏上**：从出生点直拉，车会被斜着拖过整个碎石坡（约 25 m），一直爬到路肩下面才卡住。也就是说不使用碎石坡道、不让钢缆沿坡道走，车照样能被拖上来大半程。这是关卡设计问题（护栏缺口的引导作用比设计弱），不在 T03 范围内，留给关卡任务处理。
- **起拉的瞬间**：绳由松到紧时有一次约 0.3 s 的额定张力冲击（车在 0.5 s 内起步到 1.1–1.4 m/s）。这是收绳速度撞上张紧绳路的真实结果，没有改；如果试玩觉得太猛，可以加缓起（把可用的拉力在前 0.5 s 内从低拉到额定）。
- 浏览器（T05，2026-12-26 构建）：按住 E 到底与到位后松开 E 都是 3 星；每次救援后 R 重试，钢缆保留、张力 0（6 次）；出生点直拉按住 E：堵转标志从 t≈15 s 起时有时无（车在碎石坡上刮着走），t≈34 s 起过载倒计时，按 E 后 30.9 s 绞盘松开钢缆，HUD 提示重新布线（`../web_smoke/2026-12-31_s1/` 第 46–47 项，截图 `10_overload_warning.jpg`）。与 Editor 里的时序（25.5 s 起持续堵转、25.9 s 警告、30.2 s 松开）不是同一组数字：浏览器里那次车走得更远才卡住。
