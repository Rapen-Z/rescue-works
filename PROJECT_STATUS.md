# PROJECT_STATUS — Rescue Works

- Updated UTC: 2026-12-19 04:10 UTC（本机 2026-12-18 20:10 PST）
- Engine / version / platform: Unity 6000.3.30f1 LTS（arm64 macOS）/ URP 17.3.0 / 目标平台 WebGL（IL2CPP、Brotli）；产品版本 0.1.0
- Stable branch / SHA: `main` / 根提交，标签 `t00-baseline`（完整 SHA 见任务回报与后续状态提交）
- Working branch / SHA: `main` / HEAD（尚无 `work/…` 分支；T01 起在新分支上做）
- Remote push: IN_PROGRESS（用户已决定建公开仓库；结果见后续状态提交）
- Current stage / task / subtask: S0 / **T00 保护现有工程与基线** / 本地部分完成，正在建公开仓库并推送
- Task status: **PASS（本地）**——备份位置、分支、完整 SHA、推送结果均已确定；推送 NOT_RUN
- Current playable entry / build SHA-256 / source commit: `release/RescueWorks_web_0.1.0_2026-12-18.zip`（`index.html` 在根目录；解压版 `release/web/`）/ `b625270c49b4989e416e8de3d8c008189bcdb449bddebb9672c4cf8abe2ecb8c` / `标签 `t00-baseline``
- Last verified playable version: 上述构建，2026-12-18 19:51 本地冒烟 19/19（Chrome 158，Apple M6，localhost）

## 现状一句话

首关 L01「Cliff Edge Rescue」在浏览器里完整可玩：驾驶、建造模式（钢缆 / 锚点 / 滑轮 / 删除）、绞盘（12 kN 额定、过载警示）、安全区结算、星级、重试；两条结构不同的解法均为 3 星（PlayMode）。**尚未通过任何阶段门**（G0 = T01 待做）。

## Task board

| ID | Status | Evidence / commit | Remaining |
|---|---|---|---|
| T00 | IN_PROGRESS（本地部分 PASS，推送进行中） | `BASELINE.md`、`TASK_LOG.md`、`evidence/T00/`；标签 `t00-baseline` | 仓库地址与推送结果 |
| T01 | NOT_STARTED | — | 建立功能 / 缺陷清单（`CURRENT_STATE_AUDIT.md`）；T02–T05 的已有实现逐项核对后可跳过实现 |
| T02 | NOT_STARTED | P0 已有：`VehiclePhysics`、`ChaseCamera`、`Vehicle_*` 测试；镜头被树冠遮挡（D-CAM-1） | 验收 + 手感 |
| T03 | NOT_STARTED | P0 已有：`CableLink` / `WinchSystem` / `BuildSystem`；D-PHYS-1（到额定不堵转） | 验收 + 绞盘物理打磨 |
| T04 | NOT_STARTED | P0 已有：滑轮改向、`Pulley_RedirectsThePull`；两种方案对照 | 验收；其余工程组件（木板 / 钢板 / 防滑垫等）未实现 |
| T05 | NOT_STARTED | P0 已有：首关、Web ZIP / 哈希、19 项冒烟 | 验收；录屏未做 |
| T06–T23 | NOT_STARTED | — | 等 T01 之后的任务卡 |

## Latest tested results（最终构建，2026-12-18）

| Test | Environment / command | PASS / FAIL / NOT_RUN | Evidence |
|---|---|---|---|
| Unity EditMode（12 项） | `tools/unity_headless.sh tests-editmode --no-quit -runTests -testPlatform EditMode -testFilter "RescueWorks.Tests" -testResults …` | PASS 12/12 | `evidence/tests/editmode-12.xml` |
| Unity PlayMode（18 项） | `tools/unity_headless.sh tests-playmode --no-quit -runTests -testPlatform PlayMode -testFilter "RescueWorks.Tests" -testResults …` | PASS 17，1 Ignored（D-SHADOW-1） | `evidence/tests/playmode-15.xml` |
| 回归测试"红"状态 | 关闭 D-RESET-1 修复后运行 `Mission_RetryKeepsTheRigWithoutPulling` | FAIL（符合预期：张力 12,000 N，车 13.96 m） | `evidence/tests/red_retry_no_fix.xml` |
| 浏览器冒烟（19 项） | `python3 -I tools/web_smoke.py "http://127.0.0.1:8765/?autotest=1" --out …`（headless Chrome 158） | PASS 19/19 | `evidence/web_smoke/2026-12-18_l01/summary.json` + 12 张截图 |
| Web 构建 | `tools/unity_headless.sh build-web -executeMethod RescueWorks.Editor.BuildCommands.BuildWebRelease` | PASS（10,705,120 B / 5 文件） | `evidence/logs/build_web_20261218-194957.json` |
| 4 GB Chromebook 实机 | — | NOT_RUN（无设备） | — |
| Edge / Safari / Firefox | — | NOT_RUN（未安装 / 未做） | — |
| 真实 CDN、10 Mbps 冷启动 | — | NOT_RUN | — |
| 触屏真机 | — | NOT_RUN | — |
| 真人试玩 | — | NOT_RUN（需用户组织） | — |

## 通过（有测量证据）

| 项 | 证据 |
|---|---|
| 首关真实可玩：驾驶、建造、绞盘、结算、星级、重试（0.1–0.3 ms） | `playmode-15.xml`、`evidence/web_smoke/2026-12-18_l01/` |
| 两条结构不同的解法均 3 星：direct_pull 任务计时 19.5 s、anchor_pulley 21.3 s；直线硬拉 60 s 不通关（反例） | `L01_ReferenceSolutions_CompleteTheRescue`、`L01_LazyPullFromSpawn_DoesNotComplete` |
| 浏览器按 HUD 提示操作：21.9 s、3 星；重试后无拉力（钢缆保留且松弛 / 断开且有提示） | 冒烟第 14、9、13 项 |
| Web 构建 10.7 MB / 5 文件，加载到可玩 0.44 s（localhost），56–63 fps，0 WebGL 错误 | `build_web_20261218-194957.json`、`docs/PERFORMANCE_REPORT.md` |
| 资产索引与授权记录（19 Prefab + 14 PNG，全部项目自有或随 Unity 许可） | `ASSET_MANIFEST.json`、`docs/ASSET_LICENSES.md` |

## Defects

| ID | P0/P1/P2/P3 | Reproduce | State / fix commit |
|---|---|---|---|
| D-RESET-1 | P1 | 重试后不按键：钢缆绷到 12 kN，3 s 内车 13.96 m、卡车 19.79 m | **Fixed**（`标签 `t00-baseline``）：`CableLink.Reslack`；回归 `Mission_RetryKeepsTheRigWithoutPulling` |
| D-HUD-2 | P1 | 看张力条 / 损伤条：任何数值下都是满的 | **Fixed**（`标签 `t00-baseline``）：`GameUI.BarFill`；回归 `Hud_BarsShowTheirValues` |
| D-HUD-3 | P3 | 车入区后按住 E：提示叫玩家"改变拉力方向" | **Fixed**（`标签 `t00-baseline``） |
| D-SHADOW-1 | P2 | Editor 或 Web：卡车、立杆都没有投射阴影，阴影 pass 却在跑 | **Open**；`Rendering_PoleCastsAShadowOnTheRoad`（Ignore） |
| D-BAL-1 | P2 | 直拉时按住 E 到结算：车入区后被拖行约 4 m 撞上卡车车尾，2 星（车损 8%、卡车 4%） | Open；`L01_ReelReleasedAtTheZoneEarnsThreeStars`；候选：入区后卷筒限速 |
| D-PHYS-1 | P2 | 钢缆卡住时按住 E：张力到 12 kN 后卷筒仍以 0.3 m/s 收绳（吃绳） | Open；候选：带滞回的堵转 |
| D-BAL-2 | P3 | anchor_pulley 从出生点连不上（41 m > 40 m），重试后钢缆被断开需重连 | Open；绳长 42 m 或接受现状，待试玩 |
| D-CAM-1 | P2 | 绞盘时树冠挡住卡车（截图 `05_winching.png`）；开局不易看到被困车 | Open |
| D-HUD-1 | P3 | 907×510 下左上提示字小；"Winch" 标签与卡车重叠 | Open |

## Asset/license and tool blockers

- 资产：全部为 V0.1 套件程序化生成或 Unity 自带；TextMeshPro 字体 OFL 1.1。**名称商标（USPTO / WIPO）未查**，须人工完成后再做任何公开提交。
- 付费生成服务（Meshy 按 Coding Plan 计费；Tripo 账号未授权）未使用，等待用户授权。
- V0.2 及以后的美术尚未生产（Blender 已安装）；`游戏规划/RescueWorks_Stage_Packs_All/` 里有用户提供的 27 个新 GLB / 11 个图标 / 4 组序列帧 / 8 段 WAV，**未解压、未校验、未进工程**。
- 推送：用户已决定公开仓库；GitHub CLI 2.108.0 装在 `~/.local/bin/gh`，账号已登录；结果见后续状态提交。

## Uncommitted changes / unsaved artifacts

- 状态提交之后工作树干净（以 `git status` 为准）。工程目录之外：备份 ZIP（见 `BASELINE.md` §2）；`.tools_dl/`（1.5 GB 安装包与缓存，被忽略，不入库）。

## NEXT_ACTION

等待用户：(1) 指定要推送的私有 GitHub 仓库并授权（提供仓库地址与访问方式；本机没有 `gh`），或确认继续只用本地提交；(2) 发送下一张任务卡 `游戏规划/RescueWorks_Continuation_Plan/tasks/T01_*.md`。
T01 的第一步：在新分支 `work/t01-audit` 上，按 T01 卡逐项核对当前工程（启动、驾驶、工程模式、钢索、物理、任务、美术、Web 构建、输入、存档），产出 `CURRENT_STATE_AUDIT.md`；证据放 `evidence/T01/`。
