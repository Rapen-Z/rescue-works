# evidence/T02 — 驾驶、输入配置与镜头（S1）

分支 `work/s1-core-physics`，在 T03 之后执行（D-022）。本目录的测试都是 Editor 里的 PhysX 仿真：驾驶测试跑在一块平地测试场（300 m × 300 m 的路面盒子，坡道测试另加一块 15° 的坡），翻车、镜头和帧率测试跑在真实的 L01 关卡里。浏览器里的手感、触屏按钮和录屏在 T05 的 Web 构建上复核，证据在 `../T05/`。

## 改了什么

| 行为 | 之前 | 现在 |
|---|---|---|
| 15° 坡上起步 | 2.9 t 的车配 3000 N·m，15° 坡上前进、倒车都起不了步 | 驱动扭矩曲线：静止时 1.8 倍，到 2.5 m/s 回落到 1 倍；倒车扭矩 0.85 倍（原 0.7）。可起步坡度前进 39%、倒车 33%（tan 15° = 27%） |
| 传送之后的一步（重试、回到出生点） | 防倾杆用的是传送**之前**那一帧的车轮接地点。车被横放在半空时，第一步就被转出 **10.5 rad/s**，在空中自己翻回轮子朝上 | 传送后的第一步防倾杆不工作，行程钳制在 0–1。同一场景 **0.00 rad/s**。翻车测试先撞上了它，登记为 D-PHYS-2，本任务修复 |
| 翻车 | 没有判定，没有提示 | 车身上轴偏离 78° 以上持续 2 s 判为翻车，提示"按 R 或重试按钮"；重试回出生点、四轮着地（0.04 ms）；翻车不算任务失败 |
| 输入配置 | 按键散落在 `InputRouter`、`GameUI` 和各处判断里；Tab 也切换工程模式（浏览器里 Tab 移动页面焦点） | 一张表 `ControlMap`（见下）；Tab、Enter、Backspace、F1–F15 不占用；失焦和暂停时释放全部按住的键和屏幕按钮；油门 5/s、转向 3.2/s（回正 6.5/s）按每秒计，与帧率无关 |
| 镜头 | 平滑系数 0.22 / 0.14 两处写死（随帧率变化）；绞盘时树冠挡住卡车（D-CAM-1） | 平滑时间 0.18 s（设计种子值）；树冠上有一个只给镜头用的触发体，镜头到卡车的射线碰到它时这棵树不画，镜头移开后 0.4 s 再画回来 |
| 每帧物理步数 | 不限 | 每帧最多 4 个物理步（`Time.maximumDeltaTime` 0.08 s，T03 提交） |
| 遥测（自测用） | — | `[AutoTest]` 行加 `yaw=`、`winch=`、`stall=`、`spool=`、`cutouts=`、`hidden=`；工程模式下另有一行 `pick`，给出各可点目标在画面上的像素位置（给 T04 / T05 的真实鼠标布线用） |

## 输入配置（`ControlMap`）

| 动作 | 键盘 | 屏幕按钮（触屏） |
|---|---|---|
| 前进 / 倒车 | W / S，↑ / ↓ | FWD / REV |
| 左转 / 右转 | A / D，← / → | LEFT / RIGHT |
| 制动 | Space | BRAKE |
| 绞盘收 / 放 | E / Q | WINCH IN / PAY OUT |
| 工程模式开关 | B | BUILD / DRIVE |
| 重试 | R | 重试按钮 |
| 撤销 | Z，Ctrl/Cmd + Y | UNDO |
| 退一步 / 暂停 | Esc / P | 点钢缆上较早的一点 / 暂停按钮 |
| 选工具（按工具栏顺序） | 1–4（主键盘和小键盘） | 1 LINE / 2 ANCHOR / 3 PULLEY / 4 REMOVE |

一张表同时管按键、屏幕按钮、HUD 上的键名和工具键的数量；EditMode 4 项测试盯住它：每个常用动作都有键和屏幕按钮、没有一把键干两件事、浏览器的键不被占用、工具键跟着工具栏、HUD 上的键名和表一致。

## 先红后绿

`../tests/red_teleport_kick_no_fix.xml`：把防倾杆的修复拿掉，运行新增的回归测试和翻车测试（2026-12-26）。

| 测试 | 修复前 | 修复后 |
|---|---|---|
| `Vehicle_TeleportDoesNotKickTheBody` | FAIL：横放在半空（3 m 高，四轮都不接地）第一步后角速度 **10.54 rad/s** | PASS：**0.00 rad/s**，朝向不变（up = −0.174，放上时也是 −0.174） |
| `Truck_RolloverIsDetectedAndRetryPutsItBackOnTheRoad` | FAIL：被弹回轮子朝上（up = 0.43），没有翻车 | PASS |

坡起没有单独保留"红"的 XML：第一轮坡道测试在未加扭矩曲线的代码上没有通过（当时测试里上坡位移的符号也写反了），那一轮的运行结果被后续运行覆盖。

## 修复后的测试

`../tests/playmode-18.xml`：PlayMode 33 项，32 通过 + 1 忽略（`Rendering_PoleCastsAShadowOnTheRoad`，D-SHADOW-1）。`../tests/editmode-19.xml`：EditMode 16 项，16 通过。命令：

```
tools/unity_headless.sh tests-playmode --no-quit -runTests -testPlatform PlayMode -testFilter "RescueWorks.Tests" -testResults evidence/tests/playmode-18.xml
tools/unity_headless.sh tests-editmode --no-quit -runTests -testPlatform EditMode -testResults evidence/tests/editmode-19.xml
```

| 测试 | 实测 |
|---|---|
| `Vehicle_HoldsOnASlopeAndStartsOnIt`（15° 坡） | 停 5 s 滑动 **0.001 m**（四轮 7.0 / 7.0 / 4.1 / 4.1 kN）；倒车上坡 4 s 走 4.10 m、升高 1.06 m；坡上停车后松开全部操纵 3 s 溜车 0.001 m；前进上坡 4 s 走 5.84 m、升高 1.47 m |
| `Vehicle_StartsBrakesAndReversesOnTheFlat` | 满油门 2 s 走 5.54 m（4.88 m/s），10 m 用 2.80 s，最高 15.05 m/s（54 km/h）；19.4 km/h 刹停 1.10 m（0.44 s）；停稳后 2 s 蠕动 0.018 m；倒车 2 s 走 4.86 m |
| `Vehicle_SharpTurnsStayOnTheirWheels` | 慢车满舵：转 278°，弧长 26.79 m，半径 **5.5 m**（舵角 28.2°），车身始终水平（up ≥ 1.000）；以 11.1 m/s 入弯满舵满油 2.5 s 转 149°，最高 11.42 m/s，最低 up = 1.000（没有翻）；之后刹停 |
| `Vehicle_DrivesTheSameAt60And144And165FramesPerSecond` | 游戏自己的输入斜坡按 60 / 144 / 165 Hz 跑同一段 10 s 的驾驶（油门、转向正弦、刹车、倒车），物理都是 50 Hz：144 Hz 对 60 Hz 速度最多差 0.398 m/s、航向 2.17°、位置 0.682 m；165 Hz 对 60 Hz 0.336 m/s、1.66°、0.506 m |
| `Vehicle_Realtime_At60And144And165FramesPerSecond` | 真实播放循环（不是手动步进）：实测 60.0 / 144.0 / 165.0 fps（最差帧 17 / 7 / 6 ms），4 s 走 19.01 / 18.93 / 18.84 m，最高 8.88 / 8.84 / 8.81 m/s |
| `Truck_RolloverIsDetectedAndRetryPutsItBackOnTheRoad`（L01） | 卡车横放在路面上（up = 0.00）：1 s 时还不算翻车；2.5 s 判为翻车，提示"Truck overturned – press R or the retry button"，任务仍在进行；重试 0.04 ms，回到出生点 (0.90, 0.00, −16.00)、四轮着地；再满油门 2 s 开走 |
| `Vehicle_TeleportDoesNotKickTheBody` | 见上表 |
| `Camera_HidesATreeThatStandsBetweenItAndTheTruck`（L01，D-CAM-1） | 125 棵松树带遮挡触发体；镜头站到树冠后面看卡车：1 棵在视线里，这棵树的所有渲染器不画；镜头移到路面一侧：没有遮挡物，树先保持不画，0.7 s 后重新画出来 |
| `Controls_*`（EditMode 4 项） | 见"输入配置" |

## 留下的日志

- `reference_solutions_2026-12-26.txt`：两条参考解法逐 0.5 s 的轨迹（最后一次全量运行的输出）。直拉 23.8 s / 3 星，滑轮组 26.4 s / 3 星，与 T03 相同——驾驶和输入的改动没有影响参考解法。
- `tension/winch_tension_…_Winch_SlackLinePullsNothingUntilTaut.csv`：松索静置与卡车开走拖车的逐帧张力（0.02 s 一行）。拉直瞬间的峰值 12.0 kN。

## 驱动手感的变化（请在 G1 试玩确认）

加了扭矩曲线之后卡车在低速更有劲。同一辆车在平地满油门：2 s 内 **4.13 m → 5.54 m**（4.06 → 4.88 m/s），倒车 2 s **2.9 m → 4.86 m**，真实播放循环 4 s **16.0 m → 19.0 m**；最高速不变（54 km/h），19.4 km/h 刹停 1.10 m。曲线的第一版衰减得慢（到 4 m/s 才回到 1 倍：2 s 6.21 m、5.39 m/s），为了不把平地手感改得太多，收窄成"0.8 m/s 以上开始回落、2.5 m/s 回到 1 倍"。

## 观察到但没有改的

- **横放后从 20 cm 高落下会自己翻回来**：把卡车横着放得比平衡点多 10°、离地 20 cm 松手，它砸在车侧上弹一下，摇回四轮着地（up 0.93）。车身高 1.83 m、重心 1.05 m 高、侧面只有 1.02 m 宽的碰撞体，落下去有回弹时确实会翻回来；测试因此改成"贴着路面放上"。真车横放不会这样，但在游戏里只会出现在极端情况，没有改。
- **横放时车轮会插进路面**：车轮是射线车轮，没有碰撞体。车横放后是车身侧面着地，靠下那一侧的车轮（半径 0.45 m）视觉上会没入路面约 0.28 m。只在翻车状态出现，没有改；**未在画面上核对**（Editor 无渲染）。
- **松索被拉直时的冲击变大了一点**：卡车开走拉直 3.6 m 松索时，车的瞬时窜动从 3.28 m/s 升到 3.49 m/s（峰值张力仍是 12 kN）。原因是卡车提速更快、拉直瞬间的车速更高。这是 T03 里记过的"起拉瞬间冲击"，没有在这里改；测试的容差相应改成相对值（走过的路 = 被收短的绳，3%；窜动上限 4.5 m/s）。
- **急转测试第一版的失败**：`Mathf.DeltaAngle(起点, 终点)` 在转过头一圈半后回绕成 −42°，测试本身写错了，已改成逐步累加；半径也改用弧长算（之前用的是起终点直线距离）。

## 未测

- 浏览器（T05，2026-12-26 构建）：W 前进、S 倒车、R 回出生点在冒烟里通过；录屏里有 15.6 s 连续驾驶（前进、刹车、倒车、左右转向、倒车转向），逐 0.25 s 遥测：车高 −0.01…0.01 m、没有超出车速的跳变、最高 23.8 km/h、53–67 fps；驾驶途中镜头遮挡触发过（遥测 `hidden` 最多 2）。**手感本身要靠人试玩，未测**；树冠隐藏 / 恢复的观感没有专门的静帧，**未由人眼评估**。
- 触屏按钮：没有触屏设备，未测。
- 4 GB Chromebook 实机、非 Chrome 浏览器：没有设备，未测。
