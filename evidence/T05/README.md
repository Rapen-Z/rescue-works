# evidence/T05 — 首关闭环与 Web 构建（S1）

分支 `work/s1-core-physics`。T02、T03、T04 的物理和器材改动在这里打成真实的 Web 构建，在浏览器里用真实的键鼠事件复核，并录屏。**全部是开发方自检：G1 还没有验收，用户还没有试玩这个构建。** Editor 侧的测试和实测数字在 `../T02/`、`../T03/`、`../T04/` 的 README 里。

## 交付物

| 项 | 位置与数字 |
|---|---|
| Web 构建 | `release/RescueWorks_web_0.1.0_2026-12-26.zip`，SHA-256 `6a0cdd6335bbe9ecee6fbb219ec02b0eddd97430f1414723ccb7d3f4e16a0f62`；10,719,758 B（10.7 MB），5 个文件（`index.html` + `Build/` 里的 loader.js、framework.js.br、wasm.br、data.br）。源码 = T04 的提交 `e900c06dd03fc3bf89b8798fa05acee1028b6aa8`；构建之后 `Assets/` 没有任何改动（T05 只改工具、证据和文档）。ZIP 不入库，只入库 `.sha256`。解压版 `release/web/` 与 ZIP 逐文件 SHA-256 相同（2026-12-31 核对） |
| 构建报告 | `../logs/build_web_20261226-211430.json`：Unity 6000.3.30f1，IL2CPP / Brotli / WASM2023，55.8 s，0 错误 0 警告 |
| 浏览器冒烟（52 项） | `../web_smoke/2026-12-31_s1/`：`summary.json`（每项的实测值）、`console.jsonl`（450 条控制台记录）、33 张 JPEG 截图（1920×1080） |
| 真实的失败与重试（24 项） | `../web_smoke/2026-12-31_l01_failures/`：`summary.json`、`console.jsonl`、3 张截图 |
| 录屏 | `recording.json`（摘要与分析）、`recording_stills/`（16 张静帧）。MP4 在工程目录之外：`~/Downloads/zcode数据/RescueWorks_recordings/2026-12-26_s1_take1/l01_gameplay_2026-12-26.mp4`，SHA-256 `7945cc4b3b81a7139125d3c67c92287f6436795b01d71fd0272f232d1cfc5d7d`，45,333,818 B（45.3 MB），1280×720，30 fps，123.87 s |
| 本地服务器的请求日志 | `../logs/web_requests_2026-12-26_s1.jsonl`（83 条：三轮冒烟和录屏）、`../logs/web_requests_2026-12-31_s1.jsonl`（31 条：失败与重试、冒烟） |
| 验收表 | `acceptance_S1.csv`（阶段包 `qa/acceptance.csv` 的 14 项，逐项填了证据和实测） |

环境：headless Chrome 158（ANGLE Metal，Apple M6），macOS，页面由 `tools/serve_web.py` 在 `127.0.0.1:8765` 上提供（带 Brotli 的 `Content-Encoding`），**本机 localhost，不是真实网络**。

## 怎么跑的

```sh
tools/unity_headless.sh build-web -executeMethod RescueWorks.Editor.BuildCommands.BuildWebRelease
python3 -I tools/serve_web.py release/web --port 8765 --log evidence/logs/web_requests_<日期>.jsonl &
python3 -I tools/web_smoke.py "http://127.0.0.1:8765/?autotest=1" --out evidence/web_smoke/<日期>_s1                  # 52 项，约 6 分钟
python3 -I tools/web_smoke.py "http://127.0.0.1:8765/?autotest=1" --scenario failures --out evidence/web_smoke/<日期>_l01_failures   # 失败与重试 10 次，约 4 分钟
python3 -I tools/web_record.py "http://127.0.0.1:8765/?autotest=1&telemetry=0.25" --out <take_dir>                                # 录屏（原始帧在工程外）
/Applications/Blender.app/Contents/MacOS/Blender -b --python tools/encode_recording.py -- <take_dir> <out.mp4> --fps 30
python3 -I tools/recording_summary.py <take_dir> <out.mp4> --out evidence/T05/recording.json --stills evidence/T05/recording_stills --build release/RescueWorks_web_0.1.0_2026-12-26.zip --build-sha256 6a0cdd6335bbe9ecee6fbb219ec02b0eddd97430f1414723ccb7d3f4e16a0f62
```

端口 8766 被本机别的进程占用，不用它。自测模式（`?autotest=1`）只提供遥测和 F8 / F9 两个脚本化布线；驾驶、鼠标布线、放板、绞盘、重试、失败都是普通的输入事件和物理结果（D-AUTO-1：自测开关随构建编译，T17 / T21 处理）。

## 结果

### 加载、传输、帧率（本机 localhost）

| 项 | 实测 |
|---|---|
| 导航 → 可玩（`gameplayStart`） | 431 ms（load 事件 97 ms，Unity 就绪 517 ms）。这个构建上四轮冒烟：345 / 360 / 384 / 431 ms |
| 传输 | 4 个请求，10,716,031 B（10.7 MB），解压后 35,867,873 B（35.9 MB）；最大的一个是 wasm（5.8 MB） |
| 帧率（游戏自己报的，遥测每行） | 驾驶 56-63，救援 56–67 |
| 帧率（页面 requestAnimationFrame，各 3 s） | 907×510：59.9 fps（最差帧间隔 19 ms）；1920×510：59.6 fps（20 ms） |
| 控制台 | 450 条记录；WebGL 错误 0（另有 6 条是 Unity 建立上下文时探测格式的 `getInternalformatParameter`，空工程里也有）；异常 / console.error 等严重消息 0；启动无报错横幅 |
| 画布 | 907×510 和 1920×510 下 canvas 的 CSS 尺寸与渲染尺寸都等于视口 |

### 浏览器冒烟 52 项（2026-12-31 用最终版工具跑，全部通过）

同一构建上 2026-12-26 还跑过三轮：第一轮里"到位后松开 E"的两项名不副实（见下文"复核证据时改正的三处"），改正判定后的两轮都是 52/52。三轮的输出都留在工程目录之外。

| 段落（项号） | 实测 |
|---|---|
| 加载与驾驶（1–4） | 遥测每秒一行、`state=Running`；W：10.80 m（W 按住 2.5 s；位移取自按下之前的一行遥测到松开后 1.2 s 的那一行），最高 22.3 km/h；S：5.90 m（S 按住 2 s，同样的取法）；R：回到出生点，离出生点 0.00 m，重试 0.40 ms |
| 工程模式、真实鼠标布线（5–14） | B 开 / 关；游戏报出 13 个可点目标在屏幕上的位置；鼠标点绞盘、点拖钩 → `line=on winch=Attached`；放锚点；车下放锚点被拒；第三个锚点被拒；滑轮挂到锚点上；钢缆走绞盘 → 滑轮 → 拖钩；撤销；删除工具点掉锚点 |
| 坡道板、真实鼠标（15–24） | 平路上预览有效（`ghost=1`）→ 点击放下（`ramps=1`）；车下、陡坡上、第一块板上预览都是拒绝（`ghost=2`），点击后板数不变；右键转 15°（`rampYaw=15.0`）；第二块板并排放下；第三块被拒（车上只有两块）；撤销、删除工具点掉 |
| 两条解法各救援 3 次（26–44） | 见下表，每次 3 星 |
| 连续 10 次 R 重试（45） | resets 7 → 17，每次都回到 `Running`，最慢 1.00 ms，漏 0 次 |
| 过载保护（46–47） | 鼠标从出生点连一条直线钢缆，按住 E：堵转标志从 t=15 s 起时有时无（车在碎石坡上刮着走），t=34 s 起过载倒计时，按 E 后 30.9 s 绞盘松开钢缆；峰值 12.0 kN，断开 1 次。截图 `10_overload_warning.jpg`（张力计旁 `OVERLOAD n.n s` 倒计时）、`11_after_the_cutout.jpg` |
| 视口与控制台（48–52） | 907×510、1920×510 铺满；无报错横幅；0 WebGL 错误；0 严重消息 |

六次救援（每行是一次完整的"布线 → 按住 E → 结算 → R"）：

| 解法 | 操作 | 收绳时长 | 结算 | 峰值张力（遥测 / 结算） | 车移动 | 帧率 | 之后 R 重试 |
|---|---|---|---|---|---|---|---|
| 直拉 | 按住 E 到底 | 23.9 s | Won t=77.8s stars=3 tools=0 peakTension=8.0kN | 7.4 / 8.0 kN | 20.2 m | 59–63 | 钢缆保留、0 件器材，张力 0.0 kN，重试 0.6 ms |
| 锚点 + 滑轮 | 按住 E 到底 | 26.6 s | Won t=29.1s stars=3 tools=2 peakTension=11.6kN | 7.8 / 11.6 kN | 21.8 m | 56–63 | 钢缆保留、2 件器材，张力 0.0 kN，重试 0.4 ms |
| 直拉 | 按住 E 到底 | 23.9 s | Won t=27.2s stars=3 tools=0 peakTension=8.0kN | 7.4 / 8.0 kN | 20.2 m | 56–67 | 钢缆保留、0 件器材，张力 0.0 kN，重试 0.4 ms |
| 锚点 + 滑轮 | 按住 E 到底 | 26.6 s | Won t=29.7s stars=3 tools=2 peakTension=11.5kN | 7.8 / 11.5 kN | 21.8 m | 56–63 | 钢缆保留、2 件器材，张力 0.0 kN，重试 0.3 ms |
| 直拉 | 到位后松开 E（19.6 s 松键，4.3 s 后结算） | 23.9 s | Won t=27.2s stars=3 tools=0 peakTension=8.0kN | 7.5 / 8.0 kN | 20.2 m | 56–63 | 钢缆保留、0 件器材，张力 0.0 kN，重试 0.4 ms |
| 锚点 + 滑轮 | 到位后松开 E（19.6 s 松键，7.0 s 后结算） | 26.6 s | Won t=29.6s stars=3 tools=2 peakTension=11.5kN | 8.0 / 11.5 kN | 21.8 m | 56–63 | 钢缆保留、2 件器材，张力 0.0 kN，重试 0.4 ms |

"到位"用的是游戏自己的信号：按住 E 期间遥测里的绞盘状态回到 `Attached`（T03 之后四轮入区绞盘自己停转）。车的中心进安全区更早，那时松手车尾还在区外，不会结算。

### 真实的任务失败与重试 10 次（2026-12-31，24 项全部通过）

场景 `--scenario failures`：从出生点出发，沿路左侧上行、对准护栏缺口（z −4…4）正中穿过、上碎石坡道；从坡道顶开始不刹不转向，以约 45 km/h 冲下 35° 的坡道，经过被困车一侧，冲下平台边缘。任务在车体低于失败线（y < −18 m）时失败。

- 10 个循环全部由坠落导致任务失败：8 次 `TruckFell`（卡车坠崖，卡车 y 在 −18.29 到 −18.12 m 之间），2 次 `TargetFell`（卡车在下坡路上撞到被困车、把车撞下平台，车 y 在 −18.13 到 −18.12 m 之间；卡车随后也在下坠）。
- 每次 R 之后：`state=Running`，卡车离出生点 ≤ 0.05 m，被困车离出生点 ≤ 0.08 m，重试最慢 0.40 ms。
- 自动漫驾一共开了 14 次：4 次没有冲下去（第 4 个循环、第 6 个循环、第 9 个循环、第 10 个循环），停在坡道侧边或平台另一侧（速度 0），R 之后重开。这是驾驱路线的稳定性问题，不是游戏的；成功的那次每次 10.6–14.1 s。
- 截图：`F01_failure_panel.jpg`（MISSION FAILED，The stranded car went over the edge，RETRY [R]）、`F01_after_retry.jpg`、`F10_failure_panel.jpg`。

这条路线是试出来的，记录在 `lose_the_mission` 的说明里：全油门进缺口 3/3 过，但 45 km/h 落到平台上再满舵会翻车（1/3）；限速 20 km/h 进缺口反而有 3/8 撞在缺口上沿的护栏头上；在坡道上点刹车会让车打转（一次转到 180°）。试跑的输出在工程目录之外（`RescueWorks_recordings/failure_trial/`）。

### 录屏（2026-12-26，123.87 s）

`web_record.py` 用 DevTools 的 `Page.startScreencast` 逐帧抓取（7,321 帧，123.85 s，平均 59.1 fps），Blender 重采样到 30 fps 编成 H.264。按键是真实的键盘事件；布线和放板是真实的鼠标事件；失败是真实物理造成的（D-030）。

| 时间 | 内容 |
|---|---|
| 0.0 s | 冷启动：导航 |
| 0.27 s | 可玩（`gameplayStart` 340 ms） |
| 2.8–18.5 s | 驾驶：前进、刹车、倒车、左转 / 右转、倒车转向 |
| 18.5–29.9 s | 失败：从出生点开到护栏缺口、下碎石坡道、冲下平台边缘；`[Game] mission Lost t=11.4s fail=TruckFell`（卡车 y = −18.24），结果面板 MISSION FAILED |
| 32.9 s | 重试（R）：卡车回到出生点 (0.9, 0, −16)，任务 `Running` |
| 36–51 s | 工程模式：鼠标点绞盘、点拖钩（钢缆连上）；坡道板预览、点击放下、车下预览被拒、撤销 |
| 52.6–83.1 s | 解法 1（直拉）：按住 E 到底 → Won，3 星 → 结果面板 → 重试 |
| 86.7–119.8 s | 解法 2（锚点 + 滑轮）：按住 E 到底 → Won，3 星 → 结果面板 → 重试 |
| 123.4 s | 结束 |

摘要里的分析（`recording.json` → `analysis`）：路上驾驶 15.62 s、62 行遥测，车高 -0.01…0.01 m（没有陷地或悬空），没有超出车速的位移跳变，最高 23.8 km/h，53–67 fps，遥测间隔 0.239–0.274 s（没有停顿），镜头遮挡触发最多 2 棵树；两次救援峰值张力 8.6 kN，没有过载。11 项检查全部为真。

静帧（`recording_stills/`）：

| 文件 | 录屏时刻 | 取自 |
|---|---|---|
| `00_start.jpg` | 1.77 s | loaded: the level is playable |
| `01_driving_forward.jpg` | 4.57 s | driving: forward (W) |
| `02_driving_steer.jpg` | 10.78 s | driving: steer left (W + A), then right (W + D) |
| `03_failure_down_the_ramp.jpg` | 26.74 s | failure: down the debris ramp, past the stranded car |
| `04_failure_lost.jpg` | 31.13 s | failure: the truck is off the road (y=-17.26, Running) |
| `05_after_retry.jpg` | 34.53 s | retry after the failure (R) |
| `06_build_mode_line_by_mouse.jpg` | 40.54 s | mouse: click the car's tow hook - line connected |
| `07_ramp_preview.jpg` | 44.66 s | ramp tool (5): the preview follows the mouse |
| `08_ramp_laid.jpg` | 46.28 s | mouse: click - the ramp is laid |
| `09_solution1_rigged.jpg` | 53.7 s | rig solution 1: direct pull (self-test key F8) |
| `10_winching.jpg` | 63.09 s | winch in (hold E to the end) |
| `11_result_solution1.jpg` | 80.57 s | result panel |
| `12_solution2_rigged.jpg` | 87.76 s | rig solution 2: anchor and pulley (self-test key F9) |
| `13_winching_pulley.jpg` | 95.74 s | winch in (hold E to the end) |
| `14_result_solution2.jpg` | 117.3 s | result panel |
| `15_after_retry_kept_rig.jpg` | 121.4 s | retry (R) |

录屏工具里的失败路线还是早先的那一版（那一次成功了，1/3 的翻车风险见上）；更稳的路线在 `web_smoke.py` 的 `failures` 场景里，下次录屏时并过去。

## 验收条目

| 条目 | 结果 | 证据 |
|---|---|---|
| T05-01 两条实质不同解法各成功至少 3 次，失败及重试至少 10 次 | **PASS** | 上两节：解法 1 三次 3 星、解法 2 三次 3 星；真实的任务失败 10 次 + 重试 10 次；另有救援后重试 6 次、连续重试 10 次 |
| T05-02 结果判定不依赖假动画 | **PASS** | 结算与失败都由物理状态决定：四轮接地在安全区内、车身立正、车速 < 0.35 m/s 持续 2 s 才成功（`Mission_RescueCountsOnlyInsideTheSafeZone`）；车体 y < −18 m 才失败（`Mission_FailsWhenTheCarFallsAndResetsInstantly`，浏览器里 10 次 + 录屏 1 次）。浏览器遥测里按住 E 到底与到位后松开 E 结果相同；结算面板出现时世界冻结，遥测 `state=Won` |
| T05-03 实际 HTTP 浏览器运行，操作、加载、控制台、帧率有记录 | **PASS**（仅本机 Chrome / localhost） | `../web_smoke/2026-12-31_s1/`、`../logs/web_requests_*.jsonl`、`recording.json`；未测项见文末 |

14 项完整填写在 `acceptance_S1.csv`（含 T02、T03、T04 的 11 项）。

## 复核证据时改正的三处（都在测试工具里，不在游戏里）

1. **冒烟里"到位后松开 E"的两遍其实一次也没有松键。** 读 `summary.json` 时发现 `releasedAfterS` 是空的：松键条件还要求张力 > 0.2 kN，而到位那一刻张力已经回到 0.0 kN（前一行 `Retracting` 2.1 kN）。这两遍实际是"按住到底"，检查名称与事实不符。改正：按游戏的到位信号判定，并且标成"松开"的一遍如果没有松键就判失败（D-029）。改正后整轮重跑；作废的两轮输出留在工程目录之外。
2. **录屏摘要的星级读错了字段**：读的是结算前一帧的遥测（0），不是游戏结算行里的 3。摘要和静帧已重新生成，MP4 没有变。
3. **驾驶检查的文案与测量窗口不符**："2.5 s 内走了 X m"的位移其实取自更宽的时间窗（按 W 之前的一行到松开 1.2 s 之后的一行）。文案改准，数字没有变。

## 观察到但没有改的

- **路肩开不下去**：卡车从路面边缘驶下路肩会托底，把车开下崖唯一的路是碎石坡道。符合这一关的设计（直拉方案要求卡车留在路上），但玩家想"开下去看看"只能走坡道。
- **出生点直拉能把车拖过整个碎石坡**（T03 已记）：车被斜着拖过约 25 m 才卡在路肩下，护栏缺口的引导作用比设计弱。关卡设计问题，留给关卡任务。
- **自动驾驱把车撞下平台**：失败场景 14 次驾驶里有 2 次是卡车撞到被困车、把车撞了下去（`TargetFell`）。两种失败都是真实的物理结果，检查对两种都判通过。
- **HUD 的三处小毛病**（记进了 `PROJECT_STATUS.md` 的缺陷表 D-HUD-4…6）：锚点上挂着滑轮时两个名称标签画在同一位置（`10_overload_warning.jpg` 里 "Anchor 1 / Pulley 2" 叠在一起）；行驶模式下仍画着连接点名称（Winch / Front tow hook / Rear tow hook）；任务失败、世界冻结后，右下角的速度表还显示坠落瞬间的那一下（`F01_failure_panel.jpg` 里是 53 km/h）。
- **坡道板**：一块板比卡车轮距窄（T04 已记）；触屏上没有办法转板。

## 未测

- 4 GB Chromebook 实机、Edge / Safari / Firefox、触屏真机、真实 CDN 或限速网络下的加载：没有设备和环境。
- 小尺寸下的 HUD 可读性（D-HUD-1：907×510 的截图在，但没有按平台标准逐项核对）。
- 真人试玩的手感（扭矩曲线、绞盘起拉的冲击、镜头）：要等用户。
- 音频：游戏没有音频（P2 计划）。

## G1 送审材料（填进阶段包的验收指令）

| 项 | 值 |
|---|---|
| 仓库 URL | https://github.com/Rapen-Z/rescue-works （公开） |
| 分支 | `work/s1-core-physics` |
| 完整 commit SHA | 见 `PROJECT_STATUS.md`（T05 的提交与其后记录推送结果的提交） |
| 上次已验收 SHA | G0 验收的是 `work/t01-audit` 上 2026-12-19 的构建；S1 从该分支的 `5ed26ea4a20e17901085b6625429b3be49bfb86a` 开出 |
| 任务 / 验收门 | T02、T03、T04、T05 / G1 |
| Web 试玩地址或构建文件 | 没有公开地址（未部署）。构建：`release/RescueWorks_web_0.1.0_2026-12-26.zip`，SHA-256 `6a0cdd6335bbe9ecee6fbb219ec02b0eddd97430f1414723ccb7d3f4e16a0f62`；解压后 `python3 -I tools/serve_web.py <目录> --port 8765`，打开 `http://127.0.0.1:8765/` |
| 录屏、截图、性能和测试报告 | 本目录（`recording.json`、`recording_stills/`、`acceptance_S1.csv`）；`../web_smoke/2026-12-31_s1/`（33 张截图）、`../web_smoke/2026-12-31_l01_failures/`；`../tests/playmode-19.xml`、`editmode-20.xml`；`../T02/`、`../T03/`、`../T04/`；`docs/TEST_PLAN.md`、`docs/PERFORMANCE_REPORT.md`。MP4 和被取代的冒烟输出只在本地，要给外部审查者下载需要作为 Release 附件发布（等用户确认） |
| 已知未完成项 | 上面"观察到但没有改的"和"未测"；`PROJECT_STATUS.md` 的缺陷表（P1：D-SHADOW-1 阴影；P2：D-HUD-1、D-AUTO-1、D-HUD-4）；没有合并到 `main` |
