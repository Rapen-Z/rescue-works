# PROJECT_STATUS — Rescue Works

- Updated UTC: 2026-12-27 05:12 UTC（本机 2026-12-26 21:12 ）
- Engine / version / platform: Unity 6000.3.30f1 LTS（arm64 macOS）/ URP 17.3.0 / 目标平台 WebGL（IL2CPP、Brotli）；产品版本 0.1.0
- Stable branch / SHA: `main` / `d08315a0324b1b2fb24ba0029031f7ff76282697`（基线标签 `t00-baseline` = `ffcef990f7a241f404855e6f1d1c297d772ec5d4`；其后 `main` 上只有记录状态用的提交）
- Working branch / SHA: `work/s1-core-physics`（从 `work/t01-audit` 的 `5ed26ea4a20e17901085b6625429b3be49bfb86a` 开出；`main` 合并等用户授权）
- Remote push: `main` **PASS**；`work/t01-audit` **PASS**（远端 SHA 与本地一致）。仓库 https://github.com/Rapen-Z/rescue-works（公开，用户决定）
- Current stage / task / subtask: **S0 完成（T00 + T01）；G0 通过**（用户 2026-12-27 确认"可以"，并要求把物理层面的问题稍微调整后再继续）。路面闪烁（D-RENDER-1）已修复。**现在执行 S1（T02–T05），到 G1 停下**
- Task status: T00 **PASS**；T01 **PASS（开发方自检）**；G0 **PASS**（用户确认）；S1 进行中：T03、T02、T04 **PASS（Editor）**
- Current playable entry / build SHA-256 / source commit: `release/RescueWorks_web_0.1.0_2026-12-19.zip`（`index.html` 在根目录；解压版 `release/web/`，不在 Git 里）/ `021a0692a83d6f6710f74ad9fd8db0a0ca1b6e705eedc1a35dcde960be72a594` / `work/t01-audit` 上修复 D-RENDER-1 的提交（见 `TASK_LOG.md`；基线 `ffcef990…` 之上只改了这一处）。2026-12-18 的 ZIP（`b625270c…ecb8c`）是修复前的构建，只作对照
- Last verified playable version: 上述构建，2026-12-19 01:09 本机冒烟 19/19（Chrome 158，Apple M6，localhost），同一构建录屏 72.9 s

## 现状一句话

首关 L01「Cliff Edge Rescue」在浏览器里完整可玩：驾驶、建造模式（钢缆 / 锚点 / 滑轮 / 删除）、绞盘（12 kN 额定、过载警示）、安全区结算、星级、重试；两条结构不同的解法都是 3 星。现状、缺口与缺陷的完整清单在 `CURRENT_STATE_AUDIT.md`（49 项功能对照：已验证 23、部分 7、未实现 12、未测 4、失败 1、待验收 2）。**尚未通过任何阶段门**（G0 进行中：用户试玩发现的路面闪烁已修复，见 `evidence/T01/flicker/`）。

## 推送记录

| 时间（UTC） | 分支 | 结果 | 核对方式 |
|---|---|---|---|
| 2026-12-19 07:31 | `main`（`d08315a`）、标签 `t00-baseline` | PASS | `gh api repos/Rapen-Z/rescue-works/commits/main --jq .sha` 与本地一致 |
| 2026-12-19 08:13 | `work/t01-audit`（`436460f7dacdbbe1b5f90a3fbaa9f0e07d7eecf1`） | PASS | `gh api repos/Rapen-Z/rescue-works/branches/work/t01-audit --jq '.commit.sha'` 与本地一致；其后推送的只改状态文件的提交同样核对一致，最终 SHA 见任务回报 |
| 2026-12-27 02:52 | `work/t01-audit`（`6a482cefff80396da9238f266cf5f40c37ff8874`，路面闪烁修复 + 新构建的证据与文档） | PASS | `gh api repos/Rapen-Z/rescue-works/branches/work/t01-audit --jq '.commit.sha'` 与本地一致；其后一个只改本文件的提交同样核对一致，最终 SHA 见任务回报 |

## Task board

| ID | Status | Evidence / commit | Remaining |
|---|---|---|---|
| T00 | PASS | `BASELINE.md`、`TASK_LOG.md`、`evidence/T00/`；提交 `ffcef990f7a241f404855e6f1d1c297d772ec5d4`，已推送 | 构建 ZIP 尚未作为 Release 附件发布（需用户确认） |
| T01 | PASS（开发方自检） | `CURRENT_STATE_AUDIT.md`、`evidence/T01/`（重新运行的冒烟 19/19、录屏与静帧、模型对比、验收表、竞品与规则复核）；分支 `work/t01-audit` | G0 验收进行中：第 1 条反馈（路面闪烁 D-RENDER-1）已修复；录屏与构建 ZIP 是否作为 Release 附件发布待用户确认 |
| T02 | PASS（Editor 自检；浏览器复核在 T05） | 坡道停车 / 坡起、平地起步 / 刹车 / 倒车、急转不翻、60 / 144 / 165 Hz、翻车判定 + 重试、传送后防倾杆（D-PHYS-2）、`ControlMap` 输入配置、镜头平滑 0.18 s、树冠遮挡隐藏（D-CAM-1）；`evidence/T02/`、`evidence/tests/playmode-18.xml`、`editmode-19.xml` | Web 构建上的手感、镜头观感、触屏按钮（T05）；G1 验收（驱动扭矩曲线是手感变化） |
| T03 | PASS（Editor 自检；浏览器复核在 T05） | 绞盘状态机、额定即堵转、过载先警示后断开、入区停拉、绳长 42 m、失焦释放输入；`evidence/T03/`、`evidence/tests/playmode-17.xml`；提交见 `TASK_LOG.md` | Web 构建上的遥测与录屏（T05）；G1 验收 |
| T04 | PASS（Editor 自检；浏览器复核在 T05） | 坡道板：预览 / 合法性 / 预算 2 / 右键转向 / 撤销 / 删除，预览与点击同一判断，实心（车轮、钢缆），移除无残留；直拉 vs 改向对照数据（卡车离缺口 3.7 对 14.0 m，拉卡车方向相差 93°，滑轮处折转 90.6°）；`evidence/T04/`、`playmode-19.xml`、`editmode-20.xml` | Web 构建上的真实鼠标放板（D-TEST-1 的一部分）；G1 决定坡道板是否计星级、重试是否清器材 |
| T05 | NOT_STARTED | P0 已有：首关、Web ZIP / 哈希、19 项冒烟、录屏（T01 补上） | 验收；G1 报告 |
| T06–T23 | NOT_STARTED | T06 的头号技术项是阴影（D-SHADOW-1，P1，G2 之前） | 等用户验收 G0 后发 S1 的任务卡 |

## Latest tested results（当前构建，2026-12-19）

| Test | Environment / command | PASS / FAIL / NOT_RUN | Evidence |
|---|---|---|---|
| Unity EditMode（20 项，T04 之后） | `tools/unity_headless.sh tests-editmode --no-quit -runTests -testPlatform EditMode -testResults …` | PASS 20/20（含 `Controls_*` 4 项、`ConstructionTests` 4 项） | `evidence/tests/editmode-20.xml` |
| Unity PlayMode（36 项，T04 之后） | `tools/unity_headless.sh tests-playmode --no-quit -runTests -testPlatform PlayMode -testFilter "RescueWorks.Tests" -testResults …` | PASS 35，1 Ignored（D-SHADOW-1） | `evidence/tests/playmode-19.xml` |
| 直拉 vs 改向（T04-01） | PlayMode `L01_DirectVersusPulley_ComparedOnTheSameCar` | PASS：卡车离缺口 3.7 对 14.0 m，钢缆 1 段对 2 段（折转 90.6°），拉卡车方向相差 93° | `evidence/T04/direct_vs_pulley.json` |
| 坡道板预览 / 合法性 / 清理（T04-02…04） | PlayMode `BuildTests` 另 2 项 + EditMode `ConstructionTests` 4 项 | PASS：8 个点位预览与点击一致；钢缆 3.00 → 3.33 → 3.00 m；两块板卡车升高 0.36 m；移除后碰撞体回基线 | `evidence/T04/README.md` |
| 回归测试"红"状态（传送后的防倾杆） | 拿掉 D-PHYS-2 的修复后运行 `Vehicle_TeleportDoesNotKickTheBody` 和翻车测试 | FAIL（符合预期：横放在半空 10.54 rad/s；被弹回轮子朝上） | `evidence/tests/red_teleport_kick_no_fix.xml` |
| 驾驶实测（坡道、平地、急转、帧率、翻车、镜头遮挡） | PlayMode `DrivingTests`（5 项，平地测试场）+ `Truck_Rollover…`、`Camera_HidesATree…`（L01） | PASS：数字见 `evidence/T02/README.md` | `evidence/T02/README.md` |
| 回归测试"红"状态（绞盘） | 修复 D-PHYS-1 / D-BAL-1 / D-BAL-2 之前运行同一批测试 | FAIL（符合预期：吞绳 2.292 m；按住 E 2 星；滑轮组重试断缆） | `evidence/tests/red_winch_no_fix.xml` |
| 回归测试"红"状态 | 关闭 D-RESET-1 修复后运行 `Mission_RetryKeepsTheRigWithoutPulling` | FAIL（符合预期：张力 12,000 N，车 13.96 m） | `evidence/tests/red_retry_no_fix.xml` |
| 回归测试"红"状态（路面） | 修复 D-RENDER-1 之前运行两个新测试 | FAIL（符合预期：板下间隙 0.000 m，镜头微移后 8.60% 像素变化） | `evidence/tests/red_road_flicker_no_fix.xml` |
| 浏览器冒烟（19 项） | `python3 -I tools/web_smoke.py "http://127.0.0.1:8765/?autotest=1" --out …`（headless Chrome 158） | PASS 19/19 | `evidence/web_smoke/2026-12-19_l01/summary.json` + 12 张截图 |
| 浏览器冒烟（19 项，2026-12-18 构建） | 同上，2026-12-18 | PASS 19/19（截图是单帧，当时没有发现路面闪烁） | `evidence/T01/web_smoke/summary.json`、`evidence/web_smoke/2026-12-18_l01/` |
| 录屏（T01） | `tools/web_record.py` 逐帧抓取 + Blender 编码，1280×720 | PASS：两次救援都成功、都是 3 星（72.9 s） | `evidence/T01/recording.json`、`recording_stills/`（11 张）；MP4 在工程目录之外 |
| 模型对比（T01） | `python3 -I tools/kit_vs_project.py . --out evidence/T01/model_comparison.json` | PASS：19 / 19 一致，63,964 面 | `evidence/T01/model_comparison.json` |
| 路面稳定性（D-RENDER-1） | `tools/frame_flicker.py`（Blender 里运行）比较录屏的相邻帧；PlayMode 两项回归 | PASS：镜头静止时逐帧平均差异 1.33 → 0.05；测试里像素变化 8.60% → 0.04% | `evidence/T01/flicker/`、`playmode-16.xml` |
| 工程模式的鼠标布线 | — | NOT_RUN（冒烟和录屏都用 F8 / F9 布线） | D-TEST-1 |
| Web 构建 | `tools/unity_headless.sh build-web -executeMethod RescueWorks.Editor.BuildCommands.BuildWebRelease` | PASS（10,703,172 B / 5 文件） | `evidence/logs/build_web_20261219-005651.json` |
| 4 GB Chromebook 实机 | — | NOT_RUN（无设备） | — |
| Edge / Safari / Firefox | — | NOT_RUN（未安装 / 未做） | — |
| 真实 CDN、10 Mbps 冷启动 | — | NOT_RUN | — |
| 触屏真机 | — | NOT_RUN | — |
| 手柄 | 未实现 | NOT_RUN | — |
| 真人试玩 | — | NOT_RUN（需用户组织） | — |

## 通过（有测量证据）

| 项 | 证据 |
|---|---|
| 首关真实可玩：驾驶、建造、绞盘、结算、星级、重试（0.1–0.3 ms） | `playmode-16.xml`、`evidence/web_smoke/2026-12-19_l01/` |
| 两条结构不同的解法均 3 星：direct_pull 任务计时 19.5 s、anchor_pulley 21.3 s；直线硬拉 60 s 不通关（反例） | `L01_ReferenceSolutions_CompleteTheRescue`、`L01_LazyPullFromSpawn_DoesNotComplete` |
| 浏览器按 HUD 提示操作：21.6 s、3 星；重试后无拉力（钢缆保留且松弛 / 断开且有提示） | 冒烟第 14、9、13 项 |
| Web 构建 10.7 MB / 5 文件，加载到可玩 0.41 s（localhost），56–67 fps，0 WebGL 错误 | `build_web_20261219-005651.json`、`docs/PERFORMANCE_REPORT.md` |
| 资产索引与授权记录（19 Prefab + 14 PNG，全部项目自有或随 Unity 许可） | `ASSET_MANIFEST.json`、`docs/ASSET_LICENSES.md` |
| 工程里的模型就是收到的 V0.1 套件，没有降级（T01） | `evidence/T01/model_comparison.json`（19 / 19）、EditMode `ImportedPrefabs_MatchSourceTriangleCounts` |
| 当前画面与操作有实录（T01） | `evidence/T01/recording.json`、静帧 00–10 |
| 路面不再逐帧翻转（D-RENDER-1） | `evidence/T01/flicker/`（修复前后对比）；`Rendering_RoadDoesNotChangeWhenTheCameraMovesByAFractionOfAPixel` |

## Defects

分级口径（T01 确定，见 `CURRENT_STATE_AUDIT.md` §4）：P0 阻断；P1 必须在括号里的阶段门之前处理；P2 发布候选（G6）之前；P3 打磨或待试玩定夺。**P0：无。**

| ID | 级别 | Reproduce | State / fix commit |
|---|---|---|---|
| D-RENDER-1 | （已修） | 路面逐帧闪烁：素材路面板的顶面与地形路基面同在 y = 0，两层面共面争夺深度；镜头一动整条路就在深色沥青和地形灰之间翻转。用户在 G0 验收试玩时发现 | **Fixed**（2026-12-19，提交见 `TASK_LOG.md`）：显示用的地形网格在路面板下压低，碰撞网格不变；回归 `Rendering_TerrainSeenUnderTheRoadTilesSitsBelowTheirTopFace`、`Rendering_RoadDoesNotChangeWhenTheCameraMovesByAFractionOfAPixel`；`evidence/T01/flicker/` |
| D-TEST-1 | P1（G1） | 工程模式的真实鼠标布线（悬停、预览、点击、右键旋转、撤销、预算拒绝）在浏览器里没有任何测试或录屏证据；冒烟和录屏都按 F8 / F9 | Open（2026-12-19 审计发现）；T04 |
| D-CAM-1 | （已修，待画面复核） | 绞盘时树冠挡住卡车（截图 `05_winching.png`）；开局不易看到被困车 | **Fixed（Editor）**（2026-12-26，T02）：树冠触发体 + 镜头射线 → 挡住的树不画，0.4 s 后恢复；`Camera_HidesATreeThatStandsBetweenItAndTheTruck`（125 棵松树）。"开局不易看到被困车"这一半没有改（关卡 / 引导问题）。画面观感在 T05 的录屏上核对 |
| D-SHADOW-1 | P1（G2） | Editor 或 Web：卡车、立杆都没有投射阴影，阴影 pass 却在跑 | Open；`Rendering_PoleCastsAShadowOnTheRoad`（Ignore）；T06 |
| D-BAL-1 | （已修） | 直拉时按住 E 到结算：车入区后被拖行约 4 m 撞上卡车车尾，2 星 | **Fixed**（2026-12-26，T03）：车四轮入区后绞盘停止收绳；按住 E 与松开 E 都是 3 星、0 次碰撞；`L01_ReelReleasedAtTheZoneEarnsThreeStars`；浏览器复核在 T05 |
| D-PHYS-1 | （已修） | 钢缆卡住时按住 E：张力到 12 kN 后卷筒仍以 0.3 m/s 收绳 | **Fixed**（2026-12-26，T03）：到额定拉力且绳路不再变短时卷筒停转（2.29 m → 0.01 m）；卡住 0.35 s 警告、4 s 松开钢缆；`Winch_StallsAtTheRatedPullInsteadOfEatingRope`；浏览器复核在 T05 |
| D-PHYS-2 | （已修） | 重试 / 传送后的第一步，防倾杆用的是传送前的车轮接地点：车横放在半空时被转出 10.5 rad/s，自己翻回轮子朝上（T02 的翻车测试发现） | **Fixed**（2026-12-26，T02）：传送后的第一步防倾杆不工作、行程钳制 0–1；回归 `Vehicle_TeleportDoesNotKickTheBody`（10.54 → 0.00 rad/s，红 `evidence/tests/red_teleport_kick_no_fix.xml`） |
| D-HUD-1 | P2 | 907×510 下左上提示字小；"Winch" 标签与卡车重叠（截图 `08_gameplay_907x510.png`） | Open；T07 |
| D-AUTO-1 | P2 | 页面地址加 `?autotest=1`：每秒打印遥测，F8 / F9 一键布线通关；自测开关随发布构建编译 | Open（2026-12-19 审计发现）；T17 / T21 |
| D-BAL-2 | （已修） | anchor_pulley 从出生点连不上（41 m > 40 m），重试后钢缆被断开需重连 | **Fixed**（2026-12-26，T03）：绳长 42 m，重试后两条解法的钢缆都保留；`Mission_RetryKeepsTheRigWithoutPulling` |
| D-RESET-1 | （已修） | 重试后不按键：钢缆绷到 12 kN，3 s 内车 13.96 m、卡车 19.79 m | **Fixed**（`ffcef990f7a241f404855e6f1d1c297d772ec5d4`）：`CableLink.Reslack`；回归 `Mission_RetryKeepsTheRigWithoutPulling` |
| D-HUD-2 | （已修） | 看张力条 / 损伤条：任何数值下都是满的 | **Fixed**（`ffcef990f7a241f404855e6f1d1c297d772ec5d4`）：`GameUI.BarFill`；回归 `Hud_BarsShowTheirValues` |
| D-HUD-3 | （已修） | 车入区后按住 E：提示叫玩家"改变拉力方向" | **Fixed**（`ffcef990f7a241f404855e6f1d1c297d772ec5d4`） |

## Asset/license and tool blockers

- 资产：全部为 V0.1 套件程序化生成或 Unity 自带；TextMeshPro 字体 OFL 1.1。**名称商标（USPTO / WIPO）未查**，须人工完成后再做任何公开提交。
- 付费生成服务（Meshy 按 Coding Plan 计费；Tripo 账号未授权）未使用，等待用户授权。
- V0.2 及以后的美术尚未生产（Blender 已安装，T01 只用它给录屏编码）。`游戏规划/RescueWorks_Stage_Packs_All/` 是用户提供的分阶段任务包：S0 已解压到工程外的隔离目录（没有新模型，旧素材包与交接包相同，未导入）；S1–S7 的包（新 GLB / 图标 / 序列帧 / WAV）**未解包、未校验、未进工程**。
- 推送：`main` 已 PASS（公开仓库 https://github.com/Rapen-Z/rescue-works）。构建 ZIP 和录屏 MP4 只在本地：要给外部审查者下载，需要作为 Release 附件发布（等用户确认）。
- 平台规则复核（2026-12-19）：硬性数值未变；ByteBrew 分析服务按总指令**没有接入**，要接需用户同意；名称商标仍未查。

## Uncommitted changes / unsaved artifacts

- T01 的文件已全部提交到 `work/t01-audit`（以 `git status` 为准）。工程目录之外：备份 ZIP（见 `BASELINE.md` §2）；录屏 MP4 与原始帧（位置见 `evidence/T01/recording.json`）；`.tools_dl/`（安装包与缓存，被忽略，不入库）。

## NEXT_ACTION

**没有下一步执行：S0 已完成，停在 G0，等用户继续验收。** 用户试玩报告的路面闪烁（D-RENDER-1）已修复，当前构建是 `release/RescueWorks_web_0.1.0_2026-12-19.zip`。送审材料清单在 `CURRENT_STATE_AUDIT.md` §12。验收通过后：打开阶段包 S1，从 T02 开始；T02 / T04 开工时先补 D-TEST-1（给 `tools/web_smoke.py` 加真实鼠标事件的布线流程）。`work/t01-audit` 在验收结论出来之前不合并到 `main`。
