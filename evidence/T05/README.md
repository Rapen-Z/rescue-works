# evidence/T05 — 首关闭环与 Web 构建（S1）

分支 `work/s1-core-physics`。T02、T03、T04 的物理和器材改动在这里打成真实的 Web 构建，在浏览器里用真实的键鼠事件复核，并录屏。Editor 侧的测试和实测数字在 `../T02/`、`../T03/`、`../T04/` 的 README 里。

**G1：用户 2027-01-01 确认通过**（"可以吧"），附一条反馈："最后那个方法把车拉上来后开过去锚点，这个不符合物理。如果没法修改那就这样继续下一步"。反馈已处理，见下一节；**当前交付是 2027-01-01 的构建**。2026-12-26 的构建（用户验收的那一个）的记录留在本文后半部分。全部浏览器证据都是开发方自检（headless Chrome），不是用户试玩的记录。

## 2027-01-01：G1 反馈的处理与当前构建

### 反馈说的是什么，查出来是什么

用户说的是参考解法"锚点 + 滑轮"：车拉上来以后从锚点上开过去 / 滑过去。查明：**摆下的锚点和滑轮对车辆根本不是实体**——工具预制体一个碰撞体都没有（P0 的导入设置 `NoCollider`），图层碰撞矩阵全是 1 也没用。参考解法甚至依赖这一点：锚点就下在被困车被拖上来的车道正中 (−1.2, 0, 0)，车最后正好停在自己的滑轮顶上。

### 改了四处（每一处都有先红后绿的回归测试）

| # | 改动 | 为什么 | 证据 |
|---|---|---|---|
| 1 | **器材实心**（D-033，缺陷 D-PHYS-3）：放置时给锚点加底板盒（套件建议的 0.52×0.22×0.52）和到吊环眼的立柱盒（0.40×0.81），给滑轮加滑轮盒（0.37×0.72×0.38）；预览虚影不加；清掉器材碰撞体立即消失 | 用户反馈。只加底板盒不够：卡车车底离地 0.77 m，会从 0.22 m 高的底板上开过去 | `Gear_IsSolidToVehicles_AndTheReferencePulleyStandsClearOfTheTowedCar`：**修复前**卡车以 10.06 m/s 从锚点上碾过、驶出 25.16 m（`../tests/red_gear_not_solid.xml`）；**修复后**卡车车头最多挤进立柱 0.04 m 就停住（最快 3.47 m/s，up = 1.000），被绞盘以 12.0 kN 拉拽的被困车保险杠停在立柱前，4 s 后过载断开。EditMode `ToolBoxes_MatchTheKitAndTheModels` 把盒的尺寸钉在 `kit_physics.json` 和模型包围盒上 |
| 2 | **参考解法的锚点移到安全区另一侧的路肩上 (−4.0, 0, 0)，钢缆 42 → 46 m**（D-034）；第 4 条提示改为"在安全区外侧、让开车的路线的地方下锚" | 器材实心之后，原位置就在车道正中（车头会停在 x −3.8）。新位置车头离锚点底板 4.5 m；绳路从停车点算 42.0 m、从出生点算 43.6 m | `L01_DirectVersusPulley_ComparedOnTheSameCar`（都 3 星：直拉 22.8 s、改向 22.7 s，峰值 9.2 / 9.7 kN）；`Mission_RetryKeepsTheRigWithoutPulling` |
| 3 | **被困车四轮进安全区后拉起驻车制动**（D-035，缺陷 D-BAL-3）：每个轮 220 N·m 制动扭矩，走 `WheelCollider.brakeTorque`；车滑行 0.33 m 停住并保持 | 把锚点挪开车道之后量出来的：绞盘到位停转时车以 1.48 m/s 走着，之后自由滑行 **6.4 m**（减速度约 0.1 m/s²——空挡的车在平路上确实如此），而安全区只有 7.4 m 长，车会从另一头滑出去；旧解法能过只是因为车压在自己的滑轮上被钢缆拉住了。轨迹见下表 | 同一测试第三段：入区时 1.483 m/s，0.5 s 后 0.02 m/s，停在 x 2.67，22.3 s 结算 3 星 |
| 4 | **重试后车轮落定**（D-036，缺陷 D-RESET-2）：传送时如果车轮本来在转，前 0.12 s 用 6000 N·m 制动并暂时去掉轮胎抓地力 | 重录时发现：卡车把被困车撞下台地 → 任务失败 → 按 R，车回到出生点却以约 0.5 m/s 自己往前走，6.6 s 后**再次**掉下台地。`WheelCollider` 的转速写不进去，`SetPose` 只清了车体速度；车轮在碎石坡上还有约 260 rpm，放回地面后路面把转动变成了车体的前进 | `Mission_AfterAFallAndRetryTheCarStaysOnItsBench`：**修复前**重置后一步车轮 200 rpm、车 0.12 m/s，7 s 内走出 14.3 m 并再次掉下（`../tests/red_reset_car_rolls_off.xml`）；**修复后**车轮 0 rpm、水平速度 0.000，7 s 内离开出生点最多 0.03 m |

没有驻车制动时被困车入区后的轨迹（Editor 测试，锚点当时放在 −5.2 做测量；入区时刻 = 0）：

| 时刻 | 车中心 x | 车速 | 在区内 | 绞盘 |
|---|---|---|---|---|
| 0 | 3.00 | 1.48 | 是 | Retracting（到位，下一步停转） |
| +0.5 s | 2.42 | 1.14 | 是 | Attached |
| +2.0 s | 0.90 | 0.90 | 是 | Attached |
| +4.0 s | −0.65 | 0.66 | 是 | Attached |
| +6.0 s | −1.79 | 0.49 | 是 | Attached |
| +7.0 s | −2.24 | 0.42 | **否**（前轮出区） | Retracting（又拉） |
| +9.5 s | −2.95 | 0.28 | 否 | Retracting |
| +10.0 s | −3.10（抵住锚点底板） | 0 | 否 | Retracting |
| +11.5 s | −3.09 | 0 | 否 | Overload |
| +15.0 s | −3.11 | 0 | 否 | Detached（过载断开）；任务到 60 s 仍在进行 |

### 交付物（当前）

| 项 | 位置与数字 |
|---|---|
| Web 构建 | `release/RescueWorks_web_0.1.0_20270101.zip`，SHA-256 `c84e979518e1843c411a44d3a8a9c87d45f3ea8c28935d0ccaa9ba39202647ce`；ZIP 10,631,859 B，解压后 10,716,958 B（10.7 MB），5 个文件（`index.html` + `Build/` 里的 loader.js、framework.js.br、wasm.br、data.br）。解压版 `release/web/` 与 ZIP 逐文件 SHA-256 相同（2027-01-01 核对）。ZIP 不入库，只入库 `.sha256` |
| 构建报告 | `../logs/build_web_20270101-112639.json`：Unity 6000.3.30f1，IL2CPP / Brotli / WASM2023，53.7 s，0 错误；报告计的 3 条警告都是 Unity 自带 TextMeshPro 的 IL2CPP 提示（"Method was given its own cpp file"），项目代码 0 条 |
| Unity 测试 | `../tests/editmode-21.xml`：EditMode **21/21**；`../tests/playmode-20.xml`：PlayMode **38 项 = 37 通过 + 1 忽略**（`Rendering_PoleCastsAShadowOnTheRoad`，D-SHADOW-1）。都在最终源码上跑 |
| 浏览器冒烟（52 项） | `../web_smoke/2027-01-01_g1/`：`summary.json`（每项的实测值）、`console.jsonl`（430 条）、33 张 JPEG 截图（1920×1080）。**52/52** |
| 真实的失败与重试（24 项） | `../web_smoke/2027-01-01_l01_failures/`：`summary.json`、`console.jsonl`、3 张截图。**24/24** |
| 录屏 | `recording.json`（摘要与分析）、`recording_stills/`（16 张静帧）。MP4 在工程目录之外：`~/Downloads/zcode数据/RescueWorks_recordings/2027-01-01_g1_take2/l01_gameplay_2027-01-01.mp4`，SHA-256 `3d11c22421d2b27bccf276053ba7ab5c35217b52e24a08c11f404da3092fa3dd`，44,316,972 B（44.3 MB），1280×720，30 fps，120.97 s |
| 本地服务器的请求日志 | `../logs/web_requests_2027-01-01_g1.jsonl`（42 条；服务器当天一直开着，含被取代的几轮） |
| 验收表 | `acceptance_S1.csv`（阶段包 `qa/acceptance.csv` 的 14 项，逐项填了证据和实测；已指向当前文件） |

被取代的几轮留在工程目录之外，没有入库：`RescueWorks_recordings/superseded_2027-01-01/`（加上第 4 处修复之前的冒烟 52/52、失败 24/24 和一版录屏——那一版录屏里车在重试后又掉了下去，正是 D-RESET-2 的发现过程）、`RescueWorks_recordings/failure_trial_2027-01-01/`（旧转向方式的失败场景 22/24、新转向方式的 3 次试跑）。

### 怎么跑的

```sh
tools/unity_headless.sh build-web -executeMethod RescueWorks.Editor.BuildCommands.BuildWebRelease
python3 -I tools/serve_web.py release/web --port 8765 --log evidence/logs/web_requests_<日期>.jsonl &
python3 -I tools/web_smoke.py "http://127.0.0.1:8765/?autotest=1" --out evidence/web_smoke/<日期>_g1                   # 52 项，约 6 分钟
python3 -I tools/web_smoke.py "http://127.0.0.1:8765/?autotest=1" --scenario failures --out evidence/web_smoke/<日期>_l01_failures   # 失败与重试 10 次，约 3 分钟
python3 -I tools/web_record.py "http://127.0.0.1:8765/?autotest=1&telemetry=0.25" --out <take_dir>
/Applications/Blender.app/Contents/MacOS/Blender -b --python tools/encode_recording.py -- <take_dir> <out.mp4> --fps 30
python3 -I tools/recording_summary.py <take_dir> <out.mp4> --out evidence/T05/recording.json --stills evidence/T05/recording_stills --build release/RescueWorks_web_0.1.0_20270101.zip --build-sha256 c84e979518e1843c411a44d3a8a9c87d45f3ea8c28935d0ccaa9ba39202647ce
```

环境：headless Chrome 158（ANGLE Metal，Apple M6），macOS，页面由 `tools/serve_web.py` 在 `127.0.0.1:8765` 上提供（带 Brotli 的 `Content-Encoding`），**本机 localhost，不是真实网络**。端口 8766 被本机别的进程占用，不用它。

### 结果（2027-01-01 构建）

**加载、传输、帧率（本机 localhost）**

| 项 | 实测 |
|---|---|
| 导航 → 可玩（`gameplayStart`） | 冒烟 361 ms（load 事件 69 ms，Unity 就绪 440 ms）；失败场景 335 ms；录屏 342 ms |
| 传输 | 4 个请求，10,713,231 B（10.7 MB），解压后 35,870,848 B（35.9 MB）；最大的一个是 wasm（5.8 MB） |
| 帧率（游戏自己报的，遥测每行） | 救援 53–67 |
| 帧率（页面 requestAnimationFrame，各 3 s） | 907×510：59.7 fps（最差帧间隔 21 ms）；1920×510：59.9 fps（20 ms） |
| 控制台 | 430 条记录；WebGL 错误 0（另有 6 条是 Unity 建立上下文时探测格式的 `getInternalformatParameter`，空工程里也有）；异常 / console.error 等严重消息 0；启动无报错横幅 |

**浏览器冒烟 52 项，全部通过**

| 段落（项号） | 实测 |
|---|---|
| 加载与驾驶（1–4） | 遥测每秒一行、`state=Running`；W：11.05 m（W 按住 2.5 s；位移取自按下之前的一行遥测到松开后 1.2 s 的那一行），最高 22.3 km/h；S：6.14 m（S 按住 2 s）；R：回到出生点，离出生点 0.00 m，重试 0.60 ms |
| 工程模式、真实鼠标布线（5–14） | B 开 / 关；游戏报出 13 个可点目标在屏幕上的位置；鼠标点绞盘、点拖钩 → `line=on winch=Attached`；**在安全区外侧的路肩上放锚点**（`spot:anchor` = 486,480）；车下放锚点被拒；第三个锚点被拒；滑轮挂到锚点上；钢缆走绞盘 → 滑轮 → 拖钩；撤销；删除工具点掉锚点 |
| 坡道板、真实鼠标（15–24） | 平路上预览有效 → 点击放下；车下、陡坡上、第一块板上预览都是拒绝，点击后板数不变；右键转 15°；第二块板并排放下；第三块被拒；撤销、删除工具点掉 |
| 两条解法各救援 3 次（26–44） | 见下表，每次 3 星 |
| 连续 10 次 R 重试（45） | resets 7 → 17，每次都回到 `Running`，最慢 0.50 ms，漏 0 次 |
| 过载保护（46–47） | 鼠标从出生点连一条直线钢缆，按住 E：张力到额定拉力后倒计时（遥测 34 s 起报过载），按 E 后 30.8 s 绞盘松开钢缆；峰值 12.0 kN，断开 1 次 |
| 视口与控制台（48–52） | 907×510、1920×510 铺满；无报错横幅；0 WebGL 错误；0 严重消息 |

六次救援（每行是一次完整的"布线 → 按住 E → 结算 → R"）。和 12-26 构建相比，收绳从 23.9 / 26.6 s 缩到 21.9 / 21.8 s，车移动从 20.2 / 21.8 m 缩到 17.9 / 17.8 m：车入区即驻车制动（第 3 处改动），不再向前多滑那一段，2 s 的静止保持也从入区那一刻算起。

| 解法 | 操作 | 收绳时长 | 结算 | 峰值张力（遥测 / 结算） | 车移动 | 帧率 | 之后 R 重试 |
|---|---|---|---|---|---|---|---|
| 直拉 | 按住 E 到底 | 21.9 s | Won t=76.1s stars=3 tools=0 peakTension=8.0kN | 7.4 / 8.0 kN | 17.9 m | 53–67 | 钢缆保留、0 件器材，张力 0.0 kN，重试 0.5 ms |
| 锚点 + 滑轮 | 按住 E 到底 | 21.8 s | Won t=25.2s stars=3 tools=2 peakTension=8.7kN | 7.9 / 8.7 kN | 17.8 m | 56–63 | 钢缆保留、2 件器材，张力 0.0 kN，重试 0.4 ms |
| 直拉 | 按住 E 到底 | 21.9 s | Won t=25.1s stars=3 tools=0 peakTension=8.0kN | 7.4 / 8.0 kN | 17.9 m | 53–63 | 钢缆保留、0 件器材，张力 0.0 kN，重试 0.5 ms |
| 锚点 + 滑轮 | 按住 E 到底 | 21.8 s | Won t=24.8s stars=3 tools=2 peakTension=8.7kN | 7.5 / 8.7 kN | 17.8 m | 56–67 | 钢缆保留、2 件器材，张力 0.0 kN，重试 0.4 ms |
| 直拉 | 到位后松开 E（19.7 s 松键，约 2 s 后结算） | 21.9 s | Won t=25.0s stars=3 tools=0 peakTension=8.0kN | 7.3 / 8.0 kN | 17.9 m | 53–63 | 钢缆保留、0 件器材，张力 0.0 kN，重试 0.2 ms |
| 锚点 + 滑轮 | 到位后松开 E（19.7 s 松键，约 2 s 后结算） | 21.8 s | Won t=24.9s stars=3 tools=2 peakTension=8.7kN | 8.0 / 8.7 kN | 17.8 m | 56–63 | 钢缆保留、2 件器材，张力 0.0 kN，重试 0.3 ms |

**真实的任务失败与重试 10 次（24 项全部通过）**

场景 `--scenario failures`：从出生点出发，沿路左侧上行到 (−2.5, −6)，限速 16 km/h；刹到 9 km/h 以下后向右转，**按朝向保持**（目标 90° = +X，`turn_to_heading`），转过护栏缺口、对准坡道正中；从坡道顶起不刹不转向直冲 35° 的碎石坡道，撞上被困车，把它撞下台地，卡车自己也跟着冲出台地边缘。任务在任一车体低于失败线（y < −18 m）时失败：车先到线是 `TargetFell`，卡车先到线是 `TruckFell`。

- 10 个循环**全部一次成功**（共 10 次驾驶，0 次重开）：`TargetFell` 8 次（车 y 在 −18.16 到 −18.23 m 之间，卡车当时在 −15.4 到 −17.6 m，也在下坠），`TruckFell` 2 次（卡车 y −18.26 / −18.12 m）。每次 12.7–14.2 s。
- 每次 R 之后：`state=Running`，卡车离出生点 ≤ 0.03 m，被困车离出生点 ≤ 0.02 m，重试最慢 0.3 ms。**重试之后车不再自己走掉**（第 4 处改动；在旧路线上这一点从未被检验，因为每个循环都在 7 s 内又按了一次 R）。
- 截图：`F01_failure_panel.jpg`（MISSION FAILED，The stranded car went over the edge，RETRY [R]）、`F01_after_retry.jpg`、`F10_failure_panel.jpg`。

路线为什么改（D-037）：原路线对着坡道顶上的一个点 (8, 1.2) 转，车开上坡道时车头偏向 +Z 20–25°，下坡 13 m 里向 +Z 漂 4–5 m。2027-01-01 的第一轮 17 次驾驶里 8 次搁在坡道 +Z 边上或冲过台地后头朝上坡停在碎石坡上，第 7 个循环 4 次都没能下去（22/24）。改成按朝向保持后沿坡道正中下去，10 次全部一次成功。两种失败都是真实的坠落，判定规则没变。

**录屏（2027-01-01，120.97 s）**

`web_record.py` 用 DevTools 的 `Page.startScreencast` 逐帧抓取（7,143 帧，120.95 s，平均 59.0 fps），Blender 重采样到 30 fps 编成 H.264（3,629 帧）。按键是真实的键盘事件；布线和放板是真实的鼠标事件；失败是真实物理造成的（D-030）。

| 时间 | 内容 |
|---|---|
| 0.0 s | 冷启动：导航 |
| 0.3 s | 可玩（`gameplayStart` 342 ms） |
| 2.8–18.5 s | 驾驶：前进、刹车、倒车、左转 / 右转、倒车转向 |
| 18.5–36.7 s | 失败：从出生点开到护栏缺口、直冲碎石坡道、撞上被困车；`[Game] mission Lost t=15.1s fail=TargetFell`（车 y = −18.1，卡车 y = −16.8 也在下坠），结果面板 MISSION FAILED |
| 36.7 s | 重试（R）：两车回到出生点，任务 `Running`，之后车停在原地不动 |
| 39.8–55.2 s | 工程模式：鼠标点绞盘、点拖钩（钢缆连上）；坡道板预览、点击放下、车下预览被拒、撤销 |
| 56.5–81.4 s | 解法 1（直拉）：按住 E 到底 → Won，3 星 → 结果面板 → 重试 |
| 88.5–113.4 s | 解法 2（锚点 + 滑轮，锚点在路肩上）：按住 E 到底 → Won，3 星 → 结果面板 → 重试 |
| 120.5 s | 结束 |

摘要里的分析（`recording.json` → `analysis`）：路上驾驶 15.65 s、62 行遥测，车高 −0.01…0.01 m（没有陷地或悬空），没有超出车速的位移跳变，最高 22.8 km/h，53–67 fps，遥测间隔 0.238–0.279 s（没有停顿），镜头遮挡触发最多 2 棵树；两次救援峰值张力 8.0 kN，没有过载、没有堵转。11 项检查全部为真（`missionWasLostByAFall`、`bothRescuesWon`、`mouseRiggedTheLine`、`mouseLaidARamp` 等）。

静帧（`recording_stills/`）：

| 文件 | 录屏时刻 | 取自 |
|---|---|---|
| `00_start.jpg` | 1.77 s | loaded: the level is playable |
| `01_driving_forward.jpg` | 4.57 s | driving: forward (W) |
| `02_driving_steer.jpg` | 10.78 s | driving: steer left (W + A), then right (W + D) |
| `03_failure_down_the_ramp.jpg` | 32.93 s | failure: down the debris ramp, into the stranded car |
| `04_failure_lost.jpg` | 34.89 s | failure: the truck is off the road (y=-16.77) |
| `05_after_retry.jpg` | 38.29 s | retry after the failure (R) |
| `06_build_mode_line_by_mouse.jpg` | 44.41 s | mouse: click the car's tow hook - line connected |
| `07_ramp_preview.jpg` | 48.54 s | ramp tool (5): the preview follows the mouse |
| `08_ramp_laid.jpg` | 50.16 s | mouse: click - the ramp is laid |
| `09_solution1_rigged.jpg` | 57.59 s | rig solution 1: direct pull (self-test key F8) |
| `10_winching.jpg` | 66.97 s | winch in (hold E to the end) |
| `11_result_solution1.jpg` | 82.44 s | result panel |
| `12_solution2_rigged.jpg` | 89.62 s | rig solution 2: anchor and pulley (self-test key F9) |
| `13_winching_pulley.jpg` | 97.61 s | winch in (hold E to the end)；画面里锚点和滑轮站在安全区外侧的路肩上，钢缆沿路从卡车尾部绕到滑轮、再下到被困车的拖钩 |
| `14_result_solution2.jpg` | 114.4 s | result panel（Time 0:27、Tools used 2、Peak tension 8.7 kN、Line 21.5 m / drum 24.3 m used——绳长 46 m） |
| `15_after_retry_kept_rig.jpg` | 118.5 s | retry (R) |

### 验收条目（当前构建）

| 条目 | 结果 | 证据 |
|---|---|---|
| T05-01 两条实质不同解法各成功至少 3 次，失败及重试至少 10 次 | **PASS** | 上两节：解法 1 三次 3 星、解法 2 三次 3 星；真实的任务失败 10 次 + 重试 10 次；另有救援后重试 6 次、连续重试 10 次 |
| T05-02 结果判定不依赖假动画 | **PASS** | 结算与失败都由物理状态决定：四轮接地在安全区内、车身立正、车速 < 0.35 m/s 持续 2 s 才成功（`Mission_RescueCountsOnlyInsideTheSafeZone`）；车体 y < −18 m 才失败（`Mission_FailsWhenTheCarFallsAndResetsInstantly`，浏览器里 10 次 + 录屏 1 次）。入区后绞盘停转、驻车制动拉起也是由"四轮在区内"这个状态触发。浏览器遥测里按住 E 到底与到位后松开 E 结果相同 |
| T05-03 实际 HTTP 浏览器运行，操作、加载、控制台、帧率有记录 | **PASS**（仅本机 Chrome / localhost） | `../web_smoke/2027-01-01_g1/`、`../logs/web_requests_2027-01-01_g1.jsonl`、`recording.json`；未测项见文末 |

14 项完整填写在 `acceptance_S1.csv`（含 T02、T03、T04 的 11 项）。**G1 由用户于 2027-01-01 确认**；上面四处改动是在确认之后做的，用户还没有试玩 2027-01-01 的构建。

### 观察到但没有改的（仍然成立）

- **路肩开不下去**：卡车从路面边缘驶下路肩会托底，把车开下崖唯一的路是碎石坡道。符合这一关的设计，但玩家想"开下去看看"只能走坡道。
- **出生点直拉能把车拖过整个碎石坡**（T03 已记）：护栏缺口的引导作用比设计弱。关卡设计问题，留给关卡任务。
- **HUD 的三处小毛病**（`PROJECT_STATUS.md` 的缺陷表 D-HUD-4…6）：锚点上挂着滑轮时两个名称标签画在同一位置（`07_winch_released2.jpg`、`13_winching_pulley.jpg` 里 "Anchor 1 / Pulley 1" 叠在一起）；行驶模式下仍画着连接点名称；任务失败、世界冻结后速度表还显示坠落瞬间的那一下（`04_failure_lost.jpg` 里是 55 km/h）。
- **坡道板**：一块板比卡车轮距窄（T04 已记）；触屏上没有办法转板。

### 未测

- 4 GB Chromebook 实机、Edge / Safari / Firefox、触屏真机、真实 CDN 或限速网络下的加载：没有设备和环境。
- 小尺寸下的 HUD 可读性（D-HUD-1）。
- 真人试玩的手感（扭矩曲线、绞盘起拉的冲击、镜头、入区时的驻车制动）：要等用户试玩 2027-01-01 的构建。
- 音频：游戏没有音频（P2 计划）。

## 2026-12-26 构建（G1 送审与验收的那一个）

`release/RescueWorks_web_0.1.0_2026-12-26.zip`，SHA-256 `6a0cdd6335bbe9ecee6fbb219ec02b0eddd97430f1414723ccb7d3f4e16a0f62`，10,719,758 B，源码 `e900c06dd03fc3bf89b8798fa05acee1028b6aa8`；构建报告 `../logs/build_web_20261226-211430.json`（55.8 s，0 错误 0 警告）。它和当前构建的差别就是上面四处改动（外加取点名 `spot:gap` → `spot:anchor`）。它的证据原样保留：

| 项 | 位置与结果 |
|---|---|
| 冒烟 52 项 | `../web_smoke/2026-12-31_s1/`（52/52，33 张截图，`console.jsonl` 450 条）；同一构建 2026-12-26 另有三轮（判定改正前的两轮作废），都在 52/52 |
| 失败与重试 24 项 | `../web_smoke/2026-12-31_l01_failures/`（24/24）：旧转向方式，TruckFell 8 次、TargetFell 2 次，自动驾驱共 14 次、4 次没冲下去 |
| 录屏 123.87 s | MP4 在工程目录之外：`~/Downloads/zcode数据/RescueWorks_recordings/2026-12-26_s1_take1/l01_gameplay_2026-12-26.mp4`，SHA-256 `7945cc4b3b81a7139125d3c67c92287f6436795b01d71fd0272f232d1cfc5d7d`，45,333,818 B；`recording_stills/` 里的同名静帧已被 2027-01-01 的静帧取代 |
| Unity 测试 | `../tests/editmode-20.xml`（20/20）、`../tests/playmode-19.xml`（36 项 = 35 通过 + 1 忽略） |
| 请求日志 | `../logs/web_requests_2026-12-26_s1.jsonl`（83 条）、`…2026-12-31_s1.jsonl`（31 条） |

六个数字（同一构建、2026-12-31 的冒烟）：导航到可玩 431 ms（四轮 345–431 ms）；六次救援收绳 23.9 s（直拉）/ 26.6 s（锚点 + 滑轮），车移动 20.2 / 21.8 m，都是 3 星；过载保护按 E 后 30.9 s 断开；录屏 123.87 s 里失败 1 次（`TruckFell`）、成功 2 次。

复核这个构建的证据时改正的三处（都在测试工具里，不在游戏里；D-029）：

1. **冒烟里"到位后松开 E"的两遍其实一次也没有松键**：松键条件还要求张力 > 0.2 kN，而到位那一刻张力已经回到 0.0 kN。改正：按游戏的到位信号判定，并且标成"松开"的一遍如果没有松键就判失败。改正后整轮重跑。
2. **录屏摘要的星级读错了字段**：读的是结算前一帧的遥测（0），不是游戏结算行里的 3。摘要和静帧重新生成，MP4 没有变。
3. **驾驶检查的文案与测量窗口不符**："2.5 s 内走了 X m"的位移其实取自更宽的时间窗。文案改准，数字没有变。

## G1 送审材料（已用过；留作记录）

| 项 | 值 |
|---|---|
| 仓库 URL | https://github.com/Rapen-Z/rescue-works （公开） |
| 分支 | `work/s1-core-physics` |
| 完整 commit SHA | 见 `PROJECT_STATUS.md`（T05 的提交与其后记录推送结果的提交；2027-01-01 另有 G1 反馈的提交） |
| 上次已验收 SHA | G0 验收的是 `work/t01-audit` 上 2026-12-19 的构建；S1 从该分支的 `5ed26ea4a20e17901085b6625429b3be49bfb86a` 开出 |
| 任务 / 验收门 | T02、T03、T04、T05 / G1 |
| Web 试玩地址或构建文件 | 没有公开地址（未部署）。构建：`release/RescueWorks_web_0.1.0_20270101.zip`，SHA-256 `c84e979518e1843c411a44d3a8a9c87d45f3ea8c28935d0ccaa9ba39202647ce`；解压后 `python3 -I tools/serve_web.py <目录> --port 8765`，打开 `http://127.0.0.1:8765/` |
| 录屏、截图、性能和测试报告 | 本目录（`recording.json`、`recording_stills/`、`acceptance_S1.csv`）；`../web_smoke/2027-01-01_g1/`（33 张截图）、`../web_smoke/2027-01-01_l01_failures/`；`../tests/playmode-20.xml`、`editmode-21.xml`；`../T02/`、`../T03/`、`../T04/`；`docs/TEST_PLAN.md`、`docs/PERFORMANCE_REPORT.md`。MP4 和被取代的冒烟输出只在本地，要给外部审查者下载需要作为 Release 附件发布（等用户确认） |
| 已知未完成项 | 上面"观察到但没有改的"和"未测"；`PROJECT_STATUS.md` 的缺陷表（P1：D-SHADOW-1 阴影；P2：D-HUD-1、D-AUTO-1、D-HUD-4）；没有合并到 `main` |
