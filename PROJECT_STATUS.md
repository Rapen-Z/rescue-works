# PROJECT_STATUS — Rescue Works

- Updated UTC: 2027-01-01 21:30 UTC（本机 2027-01-01 13:30 ）
- Engine / version / platform: Unity 6000.3.30f1 LTS（arm64 macOS）/ URP 17.3.0 / 目标平台 WebGL（IL2CPP、Brotli）；产品版本 0.1.0
- Stable branch / SHA: `main` / `d08315a0324b1b2fb24ba0029031f7ff76282697`（基线标签 `t00-baseline` = `ffcef990f7a241f404855e6f1d1c297d772ec5d4`；其后 `main` 上只有记录状态用的提交）
- Working branch / SHA: `work/s1-core-physics`（从 `work/t01-audit` 的 `5ed26ea4a20e17901085b6625429b3be49bfb86a` 开出）。S1 的提交：T03 `2cd2fc195b6b346e9d3e6d8f3d4bf1ecb061f6c5`、T02 `5c3c9fd072b2a153027d8f1967b5a55235746a7b`、T04 `e900c06dd03fc3bf89b8798fa05acee1028b6aa8`、T05 `b268afa9d18d1b71ac41f2f0124e42b27f3169cc`、推送记录 `51a3c57d0e90ee4cf4e64de39ff6a12a69e74978`；2027-01-01 处理 G1 反馈的提交 `fe86b3baafbc3ed32ad5ae3bb0a1a5493b13c26a`（其后只有记录推送结果的提交）。`main` 合并等用户授权
- Remote push: `main` **PASS**；`work/t01-audit` **PASS**；`work/s1-core-physics` **PASS**（2026-12-31 16:48 UTC 推到 `b268afa9…`；2027-01-01 21:24 UTC 推到 `fe86b3baafbc3ed32ad5ae3bb0a1a5493b13c26a`，远端 SHA 与本地一致）。仓库 https://github.com/Rapen-Z/rescue-works（公开，用户决定）
- Current stage / task / subtask: **S0 完成（T00 + T01），G0 通过；S1（T02–T05）完成，G1 通过（用户 2027-01-01 确认），G1 的反馈已处理并有证据。** 没有合并到 `main`，没有发布，没有公开部署。下一步：打开阶段包 S2（T06 起）
- Task status: T00 **PASS**；T01 **PASS（开发方自检）**；G0 **PASS**（用户确认）；T02、T03、T04、T05 **PASS（Editor + 浏览器自检）**；G1 **PASS**（用户 2027-01-01 确认，附反馈，已处理）
- Current playable entry / build SHA-256 / source commit: `release/RescueWorks_web_0.1.0_20270101.zip`（`index.html` 在根目录；解压版 `release/web/`，不在 Git 里）/ `c84e979518e1843c411a44d3a8a9c87d45f3ea8c28935d0ccaa9ba39202647ce` / `fe86b3baafbc3ed32ad5ae3bb0a1a5493b13c26a`（G1 反馈的提交；构建之后 `Assets/` 没有再改动）。用户验收时试玩的是 2026-12-26 的构建（SHA-256 `6a0cdd63…0f62`）
- Last verified playable version: 上述 2027-01-01 构建：Unity EditMode 21/21、PlayMode 37 通过 + 1 Ignored；浏览器冒烟 52/52、真实的失败与重试 24/24（Chrome 158，Apple M6，localhost）；录屏 121.0 s。**用户还没有试玩这个构建**（G1 的反馈是按物理事实处理的，改动手感要等用户下一次试玩）

## 现状一句话

首关 L01「Cliff Edge Rescue」在浏览器里完整可玩，物理行为按实测改过了两轮：S1（15° 坡上能起步；重试 / 传送后不再被弹起；绞盘到额定拉力就停转，卡住先警示、再松开钢缆；车四轮进安全区后不再拖车；坡道板）；G1 反馈之后（**摆下的锚点和滑轮对车辆是实心的**；参考解法的锚点移到路肩上、绳长 46 m；**被困车四轮入区即驻车制动**，不再向前滑 6 m；**重试后车轮落定**，车不会自己走下台地）。两条结构不同的解法在浏览器里各救援 3 次、都是 3 星；真实的任务失败与重试 10 次全部一次成功。G0 时的 49 项功能对照在 `CURRENT_STATE_AUDIT.md`（S0 快照）。**没有宣称的：用户还没有试玩 2027-01-01 的构建；入区驻车制动的手感、器材实心后的碰撞观感都只有自动检查。**

## 推送记录

| 时间（UTC） | 分支 | 结果 | 核对方式 |
|---|---|---|---|
| 2026-12-19 07:31 | `main`（`d08315a`）、标签 `t00-baseline` | PASS | `gh api repos/Rapen-Z/rescue-works/commits/main --jq .sha` 与本地一致 |
| 2026-12-19 08:13 | `work/t01-audit`（`436460f7dacdbbe1b5f90a3fbaa9f0e07d7eecf1`） | PASS | `gh api repos/Rapen-Z/rescue-works/branches/work/t01-audit --jq '.commit.sha'` 与本地一致；其后推送的只改状态文件的提交同样核对一致，最终 SHA 见任务回报 |
| 2026-12-31 16:48 | `work/s1-core-physics`（`b268afa9d18d1b71ac41f2f0124e42b27f3169cc`：T03 `2cd2fc1`、T02 `5c3c9fd`、T04 `e900c06`、T05 `b268afa9` 四个提交一起推上去；之前只在本地） | PASS | `gh api repos/Rapen-Z/rescue-works/branches/work/s1-core-physics --jq '.commit.sha'` 与本地一致；其后只改本文件的提交 `51a3c57d…` 同样核对 |
| 2026-12-27 02:52 | `work/t01-audit`（`6a482cefff80396da9238f266cf5f40c37ff8874`，路面闪烁修复 + 新构建的证据与文档） | PASS | `gh api repos/Rapen-Z/rescue-works/branches/work/t01-audit --jq '.commit.sha'` 与本地一致；其后一个只改本文件的提交同样核对一致，最终 SHA 见任务回报 |
| 2027-01-01 21:24 | `work/s1-core-physics`（`fe86b3baafbc3ed32ad5ae3bb0a1a5493b13c26a`：G1 反馈——器材实心、锚点移位、驻车制动、车轮落定、新构建与全部证据，89 个文件） | PASS（第一次推送在上传约 5 分钟后被代理以 HTTP 408 断开，远端未变；加大 `http.postBuffer` 后重试一次成功，约 8 分钟） | `gh api repos/Rapen-Z/rescue-works/branches/work/s1-core-physics --jq '.commit.sha'` = `fe86b3baafbc3ed32ad5ae3bb0a1a5493b13c26a`，与本地一致 |

## Task board

| ID | Status | Evidence / commit | Remaining |
|---|---|---|---|
| T00 | PASS | `BASELINE.md`、`TASK_LOG.md`、`evidence/T00/`；提交 `ffcef990f7a241f404855e6f1d1c297d772ec5d4`，已推送 | 构建 ZIP 尚未作为 Release 附件发布（需用户确认） |
| T01 | PASS（开发方自检） | `CURRENT_STATE_AUDIT.md`、`evidence/T01/`（重新运行的冒烟 19/19、录屏与静帧、模型对比、验收表、竞品与规则复核）；分支 `work/t01-audit` | G0 已通过；录屏与构建 ZIP 是否作为 Release 附件发布待用户确认 |
| T02 | PASS（Editor + 浏览器自检） | 坡道停车 / 坡起、平地起步 / 刹车 / 倒车、急转不翻、60 / 144 / 165 Hz、翻车判定 + 重试、传送后防倾杆（D-PHYS-2）、`ControlMap` 输入配置、镜头平滑 0.18 s、树冠遮挡隐藏（D-CAM-1）；`evidence/T02/`、`playmode-20.xml`、`editmode-21.xml`；浏览器：冒烟第 2–4 项、录屏 15.65 s 连续驾驶（`evidence/T05/`） | 驾驶手感是主观项，等用户试玩；触屏按钮未测 |
| T03 | PASS（Editor + 浏览器自检） | 绞盘状态机、额定即堵转、过载先警示后断开、入区停拉 + 驻车制动、绳长 46 m、失焦释放输入；`evidence/T03/`、`playmode-20.xml`；浏览器：冒烟第 26–47 项（6 次救援后重试张力 0，过载 30.8 s 断开） | G1 已通过；驻车制动的手感待用户试玩 |
| T04 | PASS（Editor + 浏览器自检） | 坡道板：预览 / 合法性 / 预算 2 / 右键转向 / 撤销 / 删除，实心（车轮、钢缆），移除无残留；锚点 / 滑轮也实心（G1 反馈，D-033）；直拉 vs 改向对照数据（2027-01-01 重测）；`evidence/T04/`、`playmode-20.xml`、`editmode-21.xml`；浏览器：冒烟第 15–24 项（真实鼠标）、录屏静帧 07–08 | G1 留给用户决定的：坡道板是否计星级、重试是否清器材；触屏转向未做 |
| T05 | PASS（开发方自检 + G1 用户确认） | Web 构建与 SHA-256（2027-01-01）、浏览器冒烟 52/52、真实的失败与重试 24/24、录屏 121.0 s 与 16 张静帧、验收表 14 项；`evidence/T05/`、`evidence/web_smoke/2027-01-01_g1/`、`evidence/web_smoke/2027-01-01_l01_failures/` | 构建 ZIP 和录屏 MP4 是否作为 Release 附件发布待用户确认 |
| T06–T23 | NOT_STARTED | T06 的头号技术项是阴影（D-SHADOW-1，P1，G2 之前） | 打开阶段包 S2 |

## Latest tested results（当前构建 2027-01-01；Unity 测试跑在最终源码上，2027-01-01 19:22 UTC；浏览器测试 2027-01-01）

| Test | Environment / command | PASS / FAIL / NOT_RUN | Evidence |
|---|---|---|---|
| Unity EditMode（21 项） | `tools/unity_headless.sh editmode-21 --no-quit -runTests -testPlatform EditMode -testFilter "RescueWorks.Tests" -testResults …` | PASS 21/21（含 `Controls_*` 4 项、`ConstructionTests` 4 项、`ToolBoxes_MatchTheKitAndTheModels`） | `evidence/tests/editmode-21.xml` |
| Unity PlayMode（38 项） | `tools/unity_headless.sh playmode-20 --no-quit -runTests -testPlatform PlayMode -testFilter "RescueWorks.Tests" -testResults …` | PASS 37，1 Ignored（D-SHADOW-1） | `evidence/tests/playmode-20.xml` |
| 器材实心（G1 反馈，D-PHYS-3） | PlayMode `Gear_IsSolidToVehicles_AndTheReferencePulleyStandsClearOfTheTowedCar`（修复前先跑红） | PASS：卡车车头最多挤进立柱 0.04 m 停住、up = 1.000；12 kN 拉拽的车保险杠停在立柱前，4 s 后过载断开；参考解法车头离锚点底板 4.5 m。红：碾过锚点驶出 25.16 m | `evidence/tests/playmode-20.xml`、`evidence/tests/red_gear_not_solid.xml` |
| 入区驻车制动（D-BAL-3） | 同上第三段 + `L01_ReelReleasedAtTheZoneEarnsThreeStars`、`L01_ReferenceSolutions_CompleteTheRescue` | PASS：入区 1.483 m/s → 0.5 s 后 0.02 m/s，滑行 0.33 m；两条解法 3 星 | `evidence/tests/playmode-20.xml`、`evidence/T05/README.md`（无驻车制动时的滑行轨迹） |
| 重试后车轮落定（D-RESET-2） | PlayMode `Mission_AfterAFallAndRetryTheCarStaysOnItsBench`（修复前先跑红） | PASS：重置后一步车轮 0 rpm、水平速度 0.000，7 s 内最多 0.03 m。红：7 s 内 14.3 m、再次掉下 | `evidence/tests/playmode-20.xml`、`evidence/tests/red_reset_car_rolls_off.xml` |
| 驾驶实测（坡道、平地、急转、帧率、翻车、镜头遮挡） | PlayMode `DrivingTests`（5 项，平地测试场）+ `Truck_Rollover…`、`Camera_HidesATree…`（L01） | PASS：数字见 `evidence/T02/README.md` | `evidence/T02/README.md` |
| 绞盘实测（堵转、过载、松索、20 轮无残留、失焦） | PlayMode `Winch_*` 6 项、`L01_LazyPull…`、`L01_ReelReleased…` | PASS：数字见 `evidence/T03/README.md`；出生点直拉 25.5 s 堵转、25.8 s 警告、30.2 s 松开 | `evidence/T03/README.md`、`evidence/T03/tension/` |
| 直拉 vs 改向（T04-01） | PlayMode `L01_DirectVersusPulley_ComparedOnTheSameCar` | PASS：卡车离缺口 3.8 对 14.3 m，钢缆 1 段对 2 段（折转 100.2°），拉卡车方向相差 102.6°，22.8 s 对 22.7 s | `evidence/T04/direct_vs_pulley.json` |
| 坡道板预览 / 合法性 / 清理（T04-02…04） | PlayMode `BuildTests` 3 项 + EditMode `ConstructionTests` 4 项 | PASS：8 个点位预览与点击一致；钢缆 3.00 → 3.33 → 3.00 m；两块板卡车升高 0.36 m；移除后碰撞体回基线 | `evidence/T04/README.md` |
| 回归测试"红"状态（绞盘 / 传送防倾杆 / 重试拉力 / 路面） | 历次修复之前的运行，原样保留 | FAIL（符合预期） | `evidence/tests/red_winch_no_fix.xml`、`red_teleport_kick_no_fix.xml`、`red_retry_no_fix.xml`、`red_road_flicker_no_fix.xml` |
| 浏览器冒烟（52 项） | `python3 -I tools/web_smoke.py "http://127.0.0.1:8765/?autotest=1" --out …`（headless Chrome 158，Apple M6，localhost，1920×1080） | PASS 52/52（2027-01-01 构建） | `evidence/web_smoke/2027-01-01_g1/summary.json` + 33 张截图 |
| 浏览器：真实的任务失败与重试（24 项） | `python3 -I tools/web_smoke.py … --scenario failures --out …`（自动驾驱开下崖 → 失败 → R，10 个循环） | PASS 24/24：TargetFell 8、TruckFell 2，10 次全部一次成功；重试最慢 0.3 ms（第一轮旧转向方式 22/24，见 `TASK_LOG.md`） | `evidence/web_smoke/2027-01-01_l01_failures/` |
| 工程模式的鼠标布线（D-TEST-1） | 冒烟第 7–24 项：真实鼠标事件布线（含路肩上放锚点）、放板、右键转向、撤销、删除 | PASS | 同冒烟 |
| 录屏（T05） | `tools/web_record.py` 逐帧抓取 + Blender 编码，1280×720，30 fps | PASS：真实失败（TargetFell）+ 重试、鼠标布线、放板、两次救援 3 星（121.0 s）；11 项分析检查全部为真 | `evidence/T05/recording.json`、`recording_stills/`（16 张）；MP4 在工程目录之外 |
| Web 构建 | `tools/unity_headless.sh build-web -executeMethod RescueWorks.Editor.BuildCommands.BuildWebRelease` | PASS（10,716,958 B / 5 文件，ZIP 10,631,859 B；53.7 s；0 错误；3 条 Unity 自带 TextMeshPro 的 IL2CPP 提示） | `evidence/logs/build_web_20270101-112639.json` |
| 模型对比（T01，2026-12-19） | `python3 -I tools/kit_vs_project.py . --out evidence/T01/model_comparison.json` | PASS：19 / 19 一致，63,964 面 | `evidence/T01/model_comparison.json` |
| 路面稳定性（D-RENDER-1） | `tools/frame_flicker.py` 比较录屏相邻帧；PlayMode 两项回归（在 `playmode-20.xml` 里仍通过） | PASS：镜头静止时逐帧平均差异 1.33 → 0.05；像素变化 8.60% → 0.04% | `evidence/T01/flicker/`、`playmode-20.xml` |
| 4 GB Chromebook 实机 | — | NOT_RUN（无设备） | — |
| Edge / Safari / Firefox | — | NOT_RUN（未安装 / 未做） | — |
| 真实 CDN、10 Mbps 冷启动 | — | NOT_RUN | — |
| 触屏真机 | — | NOT_RUN | — |
| 手柄 | 未实现 | NOT_RUN | — |
| 真人试玩（手感） | — | NOT_RUN（用户试玩过 12-26 构建并提出 G1 反馈；2027-01-01 构建未试玩） | — |

## 通过（有测量证据）

| 项 | 证据 |
|---|---|
| 首关真实可玩：驾驶、建造（钢缆 / 锚点 / 滑轮 / 坡道板 / 删除）、绞盘、结算、星级、重试（最慢 1.0 ms） | `playmode-20.xml`、`evidence/web_smoke/2027-01-01_g1/`（52/52） |
| 摆下的锚点和滑轮对车辆是实心的；参考解法的器材不在被拖车的路线上 | `Gear_IsSolidToVehicles_AndTheReferencePulleyStandsClearOfTheTowedCar`（红 `red_gear_not_solid.xml` → 绿）、`ToolBoxes_MatchTheKitAndTheModels` |
| 被困车四轮入区后停住并保持；重试后车轮落定、车不会自己走掉 | 同上第三段、`Mission_AfterAFallAndRetryTheCarStaysOnItsBench`（红 `red_reset_car_rolls_off.xml` → 绿） |
| 两条结构不同的解法在浏览器里各救援 3 次，都是 3 星（收绳 21.9 s / 21.8 s）；Editor 对照 22.8 s / 22.7 s；出生点直拉以过载断开收场（反例） | 冒烟第 26–47 项、`L01_ReferenceSolutions_CompleteTheRescue`、`L01_LazyPullFromSpawn_JamsAtTheRailAndTheWinchLetsGo` |
| 浏览器里按 HUD 提示操作（到位后松开 E）与按住 E 到底结果相同：都是 3 星；每次重试后无拉力，钢缆与器材保留 | 冒烟第 26–45 项 |
| 真实的任务失败与重试 10 次全部一次成功：坠落导致失败（TargetFell 8、TruckFell 2），R 后两辆车回到出生点（最慢 0.3 ms）并停住 | `evidence/web_smoke/2027-01-01_l01_failures/`（24/24） |
| 驾驶：15° 坡上停车与坡起、平地起步 / 刹车 / 倒车、急转不翻、60 / 144 / 165 Hz 一致、翻车判定与重试、传送后不被弹起（D-PHYS-2） | `evidence/T02/README.md`、`playmode-20.xml` |
| 绞盘：到额定拉力堵转、过载先警示后断开、入区停拉（D-PHYS-1、D-BAL-1）、绳长 46 m（D-BAL-2 之后再次加长，D-034）、20 轮无残留、失焦释放输入 | `evidence/T03/README.md`、`playmode-20.xml` |
| 坡道板：预览 = 点击、非法摆放被拒、钢缆从板上绕过、两块板让卡车升高 0.36 m、移除后无残留 | `evidence/T04/README.md`、`playmode-20.xml`、`editmode-21.xml` |
| Web 构建 10,716,958 B / 5 文件（ZIP 10,631,859 B），加载到可玩 0.34–0.36 s（localhost），53–67 fps，0 WebGL 错误 | `evidence/logs/build_web_20270101-112639.json`、`evidence/T05/README.md`、`docs/PERFORMANCE_REPORT.md` |
| 资产索引与授权记录（19 Prefab + 14 PNG，全部项目自有或随 Unity 许可） | `ASSET_MANIFEST.json`、`docs/ASSET_LICENSES.md` |
| 工程里的模型就是收到的 V0.1 套件，没有降级（T01）；阶段包 S1 里的素材包与交接包是同一个文件（SHA-256 `f7b81abc…fbb10`），没有新素材 | `evidence/T01/model_comparison.json`（19 / 19）、EditMode `ImportedPrefabs_MatchSourceTriangleCounts` |
| 当前画面与操作有实录（T05）：冷启动、驾驶、失败、重试、鼠标布线、坡道板、两次 3 星救援 | `evidence/T05/recording.json`、`recording_stills/`（16 张） |
| 路面不再逐帧翻转（D-RENDER-1） | `evidence/T01/flicker/`（修复前后对比）；`Rendering_RoadDoesNotChangeWhenTheCameraMovesByAFractionOfAPixel`（`playmode-20.xml`） |

## Defects

分级口径（T01 确定，见 `CURRENT_STATE_AUDIT.md` §4）：P0 阻断；P1 必须在括号里的阶段门之前处理；P2 发布候选（G6）之前；P3 打磨或待试玩定夺。**P0：无。** S1 关闭或修复：D-TEST-1、D-CAM-1（观感待试玩）、D-BAL-1、D-BAL-2、D-PHYS-1，加上 T02 发现并修掉的 D-PHYS-2。G1 反馈处理：D-PHYS-3（用户发现）、D-BAL-3、D-RESET-2（后两个是处理时发现）。S1 新记：D-HUD-4…6、D-LVL-1。

| ID | 级别 | Reproduce | State / fix commit |
|---|---|---|---|
| D-PHYS-3 | （已修） | 摆下的锚点 / 滑轮对车辆不是实体：卡车以 10 m/s 从锚点上碾过；参考解法里被拖上来的车最后停在自己的滑轮顶上。用户在 G1 验收时指出（"开过去锚点这个不符合物理"） | **Fixed**（2027-01-01，T05 G1 反馈，D-033）：放置时加盒形碰撞体（锚点：底板盒 + 立柱盒；滑轮：滑轮盒），预览不加；参考解法的锚点移到路肩 (−4.0, 0, 0)，绳长 46 m（D-034）。回归 `Gear_IsSolidToVehicles_AndTheReferencePulleyStandsClearOfTheTowedCar`（红 → 绿：25.16 m → 0.04 m）；EditMode `ToolBoxes_MatchTheKitAndTheModels` |
| D-BAL-3 | （已修） | 被困车四轮入区、绞盘停转后自由滑行 6.4 m，从 7.4 m 长的安全区另一头滑出去，任务完不成（处理 D-PHYS-3 把锚点挪开车道后暴露；此前被"车压在滑轮上"掩盖） | **Fixed**（2027-01-01，D-035）：入区即驻车制动（`VehiclePhysics.ParkingBrake`，220 N·m/轮）：滑行 0.33 m 停住；HUD 提示改为"车已在安全区，驻车制动已拉起——松开 E"。手感待用户试玩 |
| D-RESET-2 | （已修） | 车被撞下台地、任务失败、按 R 之后：车回到出生点却以约 0.5 m/s 自己往前走，6.6 s 后再次掉下台地（重录时发现）。`WheelCollider` 的转速写不进去，`SetPose` 只清了车体速度，路面把车轮的转速变成了车的前进 | **Fixed**（2027-01-01，D-036）：传送时车轮本来在转才落定 0.12 s（6000 N·m 制动 + 暂去轮胎抓地，然后立刻恢复）。回归 `Mission_AfterAFallAndRetryTheCarStaysOnItsBench`（红：14.3 m → 绿：0.03 m） |
| D-RENDER-1 | （已修） | 路面逐帧闪烁：素材路面板的顶面与地形路基面同在 y = 0，两层面共面争夺深度；镜头一动整条路就在深色沥青和地形灰之间翻转。用户在 G0 验收试玩时发现 | **Fixed**（2026-12-19，提交见 `TASK_LOG.md`）：显示用的地形网格在路面板下压低，碰撞网格不变；回归 `Rendering_TerrainSeenUnderTheRoadTilesSitsBelowTheirTopFace`、`Rendering_RoadDoesNotChangeWhenTheCameraMovesByAFractionOfAPixel`；`evidence/T01/flicker/` |
| D-TEST-1 | （已关闭） | 工程模式的真实鼠标布线（悬停、预览、点击、右键旋转、撤销、预算拒绝）在浏览器里没有任何测试或录屏证据；冒烟和录屏都按 F8 / F9 | **Closed**（2026-12-26，T05）：`tools/web_smoke.py` 用真实鼠标事件布线、放板、撤销、删除（冒烟第 7–24 项，`evidence/web_smoke/2027-01-01_g1/`）；录屏里也有鼠标布线和放板 |
| D-CAM-1 | （已修；观感待试玩） | 绞盘时树冠挡住卡车（截图 `05_winching.png`）；开局不易看到被困车 | **Fixed**（2026-12-26，T02）：树冠触发体 + 镜头射线 → 挡住的树不画，0.4 s 后恢复；`Camera_HidesATreeThatStandsBetweenItAndTheTruck`（125 棵松树）。浏览器录屏的遥测里驾驶时最多隐藏 2 棵（`evidence/T05/recording.json`）。"开局不易看到被困车"这一半没有改；树冠隐藏 / 恢复的观感没有由人眼评估，等试玩 |
| D-SHADOW-1 | P1（G2） | Editor 或 Web：卡车、立杆都没有投射阴影，阴影 pass 却在跑 | Open；`Rendering_PoleCastsAShadowOnTheRoad`（Ignore）；T06 |
| D-BAL-1 | （已修） | 直拉时按住 E 到结算：车入区后被拖行约 4 m 撞上卡车车尾，2 星 | **Fixed**（2026-12-26，T03）：车四轮入区后绞盘停止收绳；按住 E 与松开 E 都是 3 星、0 次碰撞；`L01_ReelReleasedAtTheZoneEarnsThreeStars`（先红后绿）。浏览器：两种操作各 3 次，都是 3 星 |
| D-PHYS-1 | （已修） | 钢缆卡住时按住 E：张力到 12 kN 后卷筒仍以 0.3 m/s 收绳 | **Fixed**（2026-12-26，T03）：到额定拉力且绳路不再变短时卷筒停转（2.29 m → 0.01 m）；卡住 0.35 s 警告、4 s 松开钢缆；`Winch_StallsAtTheRatedPullInsteadOfEatingRope`（先红后绿）。浏览器：按 E 后约 31 s 断开，HUD 有倒计时 |
| D-PHYS-2 | （已修） | 重试 / 传送后的第一步，防倾杆用的是传送前的车轮接地点：车横放在半空时被转出 10.5 rad/s，自己翻回轮子朝上（T02 的翻车测试发现） | **Fixed**（2026-12-26，T02）：传送后的第一步防倾杆不工作、行程钳制 0–1；回归 `Vehicle_TeleportDoesNotKickTheBody`（10.54 → 0.00 rad/s，红 `evidence/tests/red_teleport_kick_no_fix.xml`） |
| D-HUD-1 | P2 | 907×510 下左上提示字小；"Winch" 标签与卡车重叠（截图 `08_gameplay_907x510.png`） | Open；T07 |
| D-AUTO-1 | P2 | 页面地址加 `?autotest=1`：每秒打印遥测，F8 / F9 一键布线通关；自测开关随发布构建编译 | Open（2026-12-19 审计发现）；T17 / T21 |
| D-BAL-2 | （已修） | anchor_pulley 从出生点连不上（41 m > 40 m），重试后钢缆被断开需重连 | **Fixed**（2026-12-26，T03）：绳长 42 m；2027-01-01 锚点移远后加到 46 m，重试后两条解法的钢缆都保留；`Mission_RetryKeepsTheRigWithoutPulling`（先红后绿）。浏览器：每次重试后张力 0 |
| D-RESET-1 | （已修） | 重试后不按键：钢缆绷到 12 kN，3 s 内车 13.96 m、卡车 19.79 m | **Fixed**（`ffcef990f7a241f404855e6f1d1c297d772ec5d4`）：`CableLink.Reslack`；回归 `Mission_RetryKeepsTheRigWithoutPulling` |
| D-HUD-2 | （已修） | 看张力条 / 损伤条：任何数值下都是满的 | **Fixed**（`ffcef990f7a241f404855e6f1d1c297d772ec5d4`）：`GameUI.BarFill`；回归 `Hud_BarsShowTheirValues` |
| D-HUD-3 | （已修） | 车入区后按住 E：提示叫玩家"改变拉力方向" | **Fixed**（`ffcef990f7a241f404855e6f1d1c297d772ec5d4`） |
| D-HUD-4 | P2 | 锚点上挂着滑轮时，两个名称标签画在同一位置（"Anchor 1 / Pulley 1" 叠在一起） | Open（2026-12-26 复核截图时记下）；`evidence/web_smoke/2027-01-01_g1/07_winch_released2.jpg`；T07 |
| D-HUD-5 | P3 | 行驶模式下仍画着连接点名称（Winch / Front tow hook / Rear tow hook） | Open（P0 起就有，2026-12-26 记下）；T07 |
| D-HUD-6 | P3 | 任务失败、世界冻结后，右下角的速度表仍显示坠落瞬间的车速 | Open（2026-12-31）；`evidence/T05/recording_stills/04_failure_lost.jpg`（55 km/h）；T07 |
| D-LVL-1 | P2（关卡） | 从出生点直拉的"错误"钢缆能把车斜着拖过整个碎石坡（约 25 m）才卡住，护栏缺口的引导作用比设计弱；路肩太陡，卡车开下崖只能走碎石坡道 | Open（2026-12-26，T03 观察；`evidence/T03/README.md`）；留给关卡任务（T08 起） |

## Asset/license and tool blockers

- 资产：全部为 V0.1 套件程序化生成或 Unity 自带；TextMeshPro 字体 OFL 1.1。**名称商标（USPTO / WIPO）未查**，须人工完成后再做任何公开提交。
- 付费生成服务（Meshy 按 Coding Plan 计费；Tripo 账号未授权）未使用，等待用户授权。
- V0.2 及以后的美术尚未生产（Blender 已安装，目前只用来给录屏编码）。`游戏规划/RescueWorks_Stage_Packs_All/` 是用户提供的分阶段任务包：S0、S1 已解压到工程外的隔离目录（`rw_stage_packs/S0`、`S1`），两包里的素材包与交接包是同一个文件（SHA-256 相同），没有新素材可导入；S2–S7 的包（新 GLB / 图标 / 序列帧 / WAV）**未解包、未校验、未进工程**。
- 推送：`main`、`work/t01-audit` 已 PASS；`work/s1-core-physics` 已 PASS（2026-12-31 与 2027-01-01，见"推送记录"）。仓库 https://github.com/Rapen-Z/rescue-works 。构建 ZIP 和录屏 MP4 只在本地：要给外部审查者下载，需要作为 Release 附件发布（等用户确认）。
- 平台规则复核（2026-12-19）：硬性数值未变；ByteBrew 分析服务按总指令**没有接入**，要接需用户同意；名称商标仍未查。

## Uncommitted changes / unsaved artifacts

- G1 反馈的文件都提交在 `work/s1-core-physics` 上（以 `git status` 为准）。工作区里另有 5 个处于"已删除、未提交"状态的旧文件：`evidence/web_smoke/iterations/` 下 P0 时期被取代的两轮冒烟的 `summary.json`、`console.jsonl` 和目录说明。它们不是任何工具或提交删的，我没有动它们——**恢复还是删除请用户决定**（`git checkout -- evidence/web_smoke/iterations` 可恢复）。
- 工程目录之外：备份 ZIP（见 `BASELINE.md` §2）；录屏 MP4 与原始帧（`~/Downloads/zcode数据/RescueWorks_recordings/2027-01-01_g1_take2/`，以及 12-26 的 `2026-12-26_s1_take1/`）；2027-01-01 被取代的几轮冒烟 / 录屏和失败路线的试跑输出（同一目录下 `superseded_2027-01-01/`、`failure_trial_2027-01-01/`）；`.tools_dl/`（安装包与缓存，被忽略，不入库）。

## NEXT_ACTION

**打开阶段包 S2，从 T06 开始，按任务卡逐个执行，到 G2 停下等用户验收。**

依据：用户 2027-01-01 确认 G1 通过（"可以吧"），反馈已按上面四处改动处理并留了证据，并要求"继续下一步"。

仍等用户决定（不阻塞 S2）：① 是否把 S0 + S1 的工作分支合并到 `main`；② 坡道板是否计入"省器材"星级（现在计入）；③ 重试是否清掉玩家摆的器材（现在保留，D-013）；④ 是否把构建 ZIP 和录屏 MP4 作为 Release 附件发布。

方便时请试玩 2027-01-01 的构建（`release/RescueWorks_web_0.1.0_20270101.zip`：解压到一个空目录，`python3 -I tools/serve_web.py <目录> --port 8765`，Chrome 打开 `http://127.0.0.1:8765/`），重点看：锚点 / 滑轮现在挡车、参考解法 2（F9）的锚点在路肩上、车进安全区后自己停住（驻车制动）。需要独立审查时，送审材料清单在 `evidence/T05/README.md` 末尾。
