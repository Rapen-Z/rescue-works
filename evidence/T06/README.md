# evidence/T06 — 美术基准与首关实机画面（S2）

分支 `work/s2-vertical-slice`。任务卡：保留用户喜欢的当前画面作为候选基准，精修主车、被困车、山路、悬崖、道具、光照、材质与阴影；先完成一关真实实机画面，再为 3 车 6 工具做必需模型。验收 5 条在 `acceptance_T06.csv`（T06-01…T06-05）。

**一句话结论**：首关在浏览器里的画面改了三处并且都有同镜头的前后对照——Web 质量档打开软阴影和 4×MSAA，原来一直没生效的雾开始生效，HUD 不再借用别的图标；阶段包 S2 的 6 个 GLB 进了工程（带来源、哈希、面数报告），其中重型 6×6（六个独立车轮）和轮式装载机（臂、斗是真实铰链）作为支援车辆停在首关出生点后方的路肩停车区。玩家开的卡车和被困车**没有换**（任务卡：不替换更好的现有模型）。全部浏览器证据是开发方自检（headless Chrome），**用户还没有看过这版画面**。

四次构建（都在 `evidence/logs/`）：A `build_web_20270101-151904.json`（"前"：T06 开始时的画面设置——硬阴影、无抗锯齿、无雾——加上取镜头用的自检代码，不含后来的任何修复；10,729,215 B）、B `…-203603.json`（中间，文件与 C 相同）、C `…-204659.json`（软阴影 + MSAA + 新资产，无雾，10,886,822 B）、**D `…-210623.json`（最终 = C + 雾变体，11,439,013 B）**。

## 1. 同镜头前后对照（T06-01）

镜头表在 `ArtShots.cs`：7 个固定镜头，Editor 测试 `ArtShotsTests`（`-rwArtShots <目录>`）和浏览器的 `?autotest=1&artshots=1` 走同一张表，所以 Editor 图和浏览器图出自同一个机位。

| 镜头 | 看什么 |
|---|---|
| `01_spawn_follow` | 开局的追车镜头（卡车） |
| `02_site_orbit` | 全场：出生点、护栏缺口、崖边被困车、安全区 |
| `03_truck_close` | 卡车近景（主车造型、材质） |
| `04_road_shadow` | 卡车在路面上的投影 |
| `05_car_cliff` | 崖边的被困车 |
| `06_ramp_debris` | 碎石坡与护栏缺口（拖车路线） |
| `07_lineup` | 停车区：卡车、重型 6×6、装载机一字排开（T06 新增，只有"后"） |

文件：`art/before/`（Editor 按 Web 质量档 `editor/mobile/` 和 PC 档 `editor/pc/` 各 6 张；浏览器构建 A `web/` 6 张 + `summary.json`）；`art/after/`（Editor 各 7 张；**浏览器最终构建 D** `web/` 7 张 + `summary.json`，另两轮 `web_rerun1_summary.json`、`web_rerun2_summary.json`）。都是 1920×1080 JPEG（质量 92）。

"前 → 后"变了什么：

1. **Web 质量档（`Mobile_RPAsset`，浏览器唯一使用的档）打开软阴影和 4×MSAA**（D-040）。之前是硬边阴影、没有抗锯齿。渲染比例 0.8、1024 阴影图、1 级联、50 m 没动；**主光和环境光没动**——Editor"前""后"两张图上路面、草地取样点的数值相同（04 镜头路面中段 (44.31, 49.06, 49.82) 对 (44.47, 49.17, 49.84)，下方草地 (138.52, 163.95, 115.99) 对 (138.52, 163.96, 115.99)）。
2. **雾开始生效**（D-044，见 §3）：远景从"清楚但更暗"变成有空气透视。这是浏览器里最大的前后差别，**请验收时专门看一眼**（04、02、07 镜头的上部）；不喜欢的话把 `ProjectSetup.KeepLinearFogVariants()` 里的调用去掉、Graphics Settings 的雾裁剪改回"自动"就是原来的样子。
3. 07 镜头里多了两台支援车辆（§4）。

**Editor 图能不能代表浏览器**（`tools/art_shots_compare.py`，结果在 `art/editor_vs_web/`）。"亮度差 > 8/255 的像素占比"：

| 镜头 | 前（构建 A，两边都无雾） | 构建 C（无雾） | **构建 D（最终）** | 构建 D 的整图平均差（8 位单位） |
|---|---:|---:|---:|---:|
| 01 出生追车 | 15.3% | 14.8% | **6.5%** | 3.2 |
| 02 全场 | 16.6% | 15.0% | **0.8%** | 1.1 |
| 03 卡车近景 | 23.8% | 23.0% | **7.8%** | 3.9 |
| 04 路面阴影 | 32.9% | 32.0% | **3.5%** | 1.9 |
| 05 崖边被困车 | 1.4% | 1.2% | **1.2%** | 1.0 |
| 06 碎石坡 | 1.0% | 0.3% | **0.3%** | 0.7 |
| 07 停车区 | （无） | 1.9% | **1.8%** | 1.3 |

- 前 / 构建 C 的大差别全在画面上部的远景（崖壁）：浏览器没有雾。04 镜头第 0–120 行，构建 D：0.0% 的像素超差；其中第 20–110 行的均值 Editor (131.9, 125.3, 119.4) 对浏览器 (131.7, 124.9, 118.9)。
- 构建 D 剩下的差别只在卡车、箱子、护栏、停车区车辆的**轮廓边缘**（`art/editor_vs_web/build_d_mobile_04_diff_x8.jpg`、`…_03_diff_x8.jpg` 是放大 8 倍的差异图：只有描边）。表面内部的像素一致（路面 (66,67,66) 对 (66,66,66)、草地 (143,167,119) 对 (143,167,119)）。描边差 1 个像素的原因**没有查实**，推测是浏览器以 0.8 的渲染比例上采样到 1920×1080，而 Editor 测试直接渲染到 1920×1080 的纹理。
- 结论：近景和中景可以拿 Editor 图当浏览器的替身；远景在构建 D 之前不能。

## 2. D-SHADOW-1 结案：阴影一直在渲染，错在测试

P0 记下的"实时投射阴影不可见"是误判：测试取屏幕坐标时相机的渲染目标已被清空，`WorldToScreenPoint` 按 Game 视图像素（批处理下 640×480）作答，却被拿去在 1280×720 的目标上读像素，从来没有读到阴影所在的位置。修正后（`evidence/T06/measurements_playmode-t06.txt`，最终一轮 PlayMode（`playmode-22.xml`）的原样输出）：

| 测量 | 有阴影 | 无阴影 | 暗 |
|---|---:|---:|---:|
| 灰色接收面上立杆的影子（`Rendering_PoleCastsAShadowOnTheRoad`，取消 Ignore） | 0.498 | 0.632 | 21% |
| 游戏自己的路面上卡车的影子，Web 质量档（Mobile） | 0.1706 | 0.2251 | 24% |
| 同上，PC 档 | 0.1627 | 0.2241 | 27% |

新测试 `Rendering_TheTruckCastsAShadowOnTheRoad_AtTheWebAndThePCQuality`：04 镜头机位，20 个取样点与各自"关掉阴影"时的值比较，最暗的一点至少暗 15%、至少 4 个点暗 10% 以上（实测 13 / 14 个点）；同一次运行里先后的数字相同。

查这个问题时顺带找到一个真缺陷（D-038）：太阳灯是独立的场景对象，卸载关卡时不销毁，每加载一关多一盏没有阴影的平行光。现在挂在关卡根节点下，回归 `Level_UnloadingTakesTheSunWithIt`（修复前红：`evidence/tests/red_sun_leak.xml`）。

## 3. D-RENDER-2：浏览器里从来没有雾（已修）

- 关卡代码每次都打开线性雾（55–260 m，颜色 (0.72, 0.79, 0.86)，`LevelBuilder.ApplyEnvironment`），Editor 里一直有。
- 做 §1 的对照时发现浏览器远景与 Editor 不同：04 镜头第 20–110 行，浏览器 (121.4, 106.2, 90.4)（构建 C，`art/editor_vs_web/build_c_web_04_road_shadow.jpg`）。在 Editor 里把雾关掉再渲染同一镜头：(120.8, 105.9, 90.2)——**浏览器 = 没有雾**；开着雾是 (131.5, 124.4, 118.8)（`fog_probe_editor.txt`）。
- 原因：进包的唯一场景里没有雾（雾是运行时才打开的），Unity 构建时默认按"自动"裁剪雾的着色器变体，把线性雾的变体裁掉了。修复：Graphics Settings 的雾变体裁剪改为"手动、只留线性"（`unity/RescueWorks/ProjectSettings/GraphicsSettings.asset`：`m_FogStripping: 2`、`m_FogKeepLinear: 1`、Exp / Exp2 为 0），构建脚本每次构建前强制写入（`ProjectSetup.KeepLinearFogVariants`，构建报告的 `settings` 里有记录），EditMode `Render_PlayerBuildsKeepTheLinearFogVariants` 守着（旧设置下红：`evidence/tests/red_fog_variants.xml`，Expected 2, But was 0）。
- 修复后（构建 D）：浏览器同一区域 (131.7, 124.9, 118.9)，与 Editor 一致；7 个镜头的像素差见表 §1。
- 代价：数据文件 5,013,084 → 5,565,275 B（+552 KB），wasm、loader、framework 的哈希不变。总输出 10,886,822 → 11,439,013 B。

## 4. 新资产与两台新机器（T06-02、T06-03）

### 4.1 资产

- 阶段包 S2 的 6 个 GLB（`unity/RescueWorks/Assets/RescueWorks/Art/Models/`）：`rw_heavy_recovery_6x6`、`rw_wheel_loader_01`、`rw_bridge_deck`、`rw_support_stand`、`rw_machinery_crate`、`rw_mud_patch`；5 个新的 UI 图标（`icon_build`、`icon_pulley`、`icon_sound`、`icon_tension`、`icon_touch`）。包里另有 14 个与 V0.1 同名的 UI PNG，哈希与工程里已有的完全一致，没有重复复制。
- 每个文件的 SHA-256 在 `s2_art_hashes.json` 和 `ASSET_MANIFEST.json`（25 项，新增 `sourcePack`、`sha256`）；6 个 GLB 与包内清单的哈希一致，`tools/validate_glb.py` 独立解析核对了三角面、包围盒、节点位置与父子关系（`glb_validation_s2.json`）。
- 来源与许可见 `docs/ASSET_LICENSES.md` §1（包内 `source/make_art.py` 程序化生成，包声明无外部模型或采样；工程没有使用包里的 Logo 文件）。
- 面数 / 材质 / 碰撞体：`poly_material_report.md`（由 `tools/art_report.py` 生成）。S2 共 **17,364** 三角面：6×6 7,892 面 / 41 网格 / 11 材质，装载机 6,288 / 32 / 10，桥面板 2,052，机件箱 432，支撑架 376，泥地贴片 324。连同 V0.1 的 19 个模型共 25 个模型 81,328 面（V0.1：63,964）。
- 坐标与尺度：米、Y 上、+Z 车头、轮轴沿局部 X。导入沿用 V0.1 的做法（glTF 的 X 镜像、绕序反转、按名称共享材质），所以文件里叫 FL 的轮子落在 Unity 的 +X 侧——和 V0.1 的卡车一样，车型左右对称，没有可见影响。
- 碰撞体与质量是本项目自定的（`Art/Source/s2_physics.json`，导入器合并 V0.1 的 `kit_physics.json`）；装载机的臂、斗各有一个随节点走的碰撞体（清单里记为 `BoxCollider@boom`、`BoxCollider@bucket`）。

### 4.2 重型 6×6（`Tuning.HeavyTruck()`：6,500 kg，六个独立车轮）

最终一轮的实测（`measurements_playmode-t06.txt`，`[S2] heavy …`）：

- 车身网格 2.25 × 2.10 × 6.88 m（宽 × 高 × 长，离地 0.72–2.82 m）；三只碰撞盒 2.30 × 2.08 × 6.90 m，包住车身且不超出；加六个车轮共 9 个碰撞体。
- 六个车轮节点在模型的轮轴上：x ±1.12，z 2.3 / −0.9 / −2.1 m，半径 0.59，轮心离地 0.59。静止时每个轮承受 前 / 中 / 后 11.5 / 8.2 / 6.6 kN，三轴合计 0.44 / 0.31 / 0.25；弹簧力合计 52,586 N，是车重 63,765 N 的 82%（`WheelHit.force` 在 V0.1 卡车上同样是约 81%，是 Unity 的读法，不是车轻了）。
- 全油门 4 s：7.01 m/s（上一轮运行 7.07；这些数字每轮略有不同）；六个轮都在地上、都有驱动力；50 步平均转速 82 / 64 / 91 / 95 / 129 / 133 rpm（按车速算应为 113 rpm）。
- 油门 0.6、满舵 1.5 s：前轮转 22.7°（中、后轮 0°），车头向右转了 49.5°；满刹 2.5 s 后车速 < 0.3 m/s（断言上限）。

### 4.3 轮式装载机（`Tuning.Loader()`：4,800 kg，`LoaderArm`）

- 四个 0.62 m 车轮（x ±1.02，z 1.20 / −1.30）；臂绕节点局部 X 转动（I/K 升降、J/L 翻斗，只在玩家驾驶的是装载机时读键）。静止时刀刃在 (0, 0.91, 3.47)。
- 臂升到 45° 上限：刀刃 (0, 3.11, 2.93)——抬高 2.20 m、向后收回 0.54 m；松开按键 1 s 刀刃高度不变（断言 ±0.01 m）。
- 臂在 45° 时翻斗卷到 45° 上限：刀刃相对斗轴抬高 ≥ 0.5 m（断言；按几何为 0.56 m）；翻到 −40° 卸料位后刀刃 (0, 2.33, 3.05)。
- 臂降到 −18° 下限：刀刃离地 0.01 m，铲斗碰撞体最低点 0.00 m——刚好贴地，再低机器会把自己顶起来。
- 铲斗推着 60 kg 的箱子：箱子走了 0.89 m（z 4.30 → 5.00）；臂升起后铲斗碰撞体中心从 1.23 m 升到 3.27 m（+2.04 m）。

### 4.4 停车区

两台机器停在 L01 出生点后方的路肩停车区（关卡数据 `parked`：6×6 在 (−5.4, 0.05, −25.5)、装载机在 (−5.4, 0.05, −34.5)，朝向与卡车相同；`keepOut` 把这片里的树清掉）。`Level_ParkedMachinesStandInTheLayBy_ClearOfRoadAndProps`：两台车不可驾驶、驻车制动，装载机的臂不随帧循环步进；推进 2 s 横向位移 0（出生时抬高 0.05 m，落地即停），全部车轮着地，车身范围内没有道具或地形，右侧离路缘（x = −3.05）0.6 m 以上，停车区里没有树。T06 里玩家不驾驶它们；哪一关用哪台车由 T08 决定。

## 5. 结果（最终构建 D）

| 项 | 结果 | 证据 |
|---|---|---|
| 构建 | Succeeded，0 错误 0 警告，28.8 s；输出 11,439,013 B / 5 个文件（loader 27,222、framework 68,874、wasm 5,772,715、data 5,565,275、index.html 4,927） | `evidence/logs/build_web_20270101-210623.json` |
| ZIP | `release/RescueWorks_web_0.1.0_20270101_t06.zip`，11,356,331 B，SHA-256 `0cd2c56db5216d93ff0fab20c7e0dd1da6f2d878541beca6bbe77d9b5c7d5f30`；解压后与 `release/web/` 逐文件哈希相同 | 同名 `.sha256` |
| Unity EditMode | **23/23**（T06 新增 2 项） | `evidence/tests/editmode-23.xml` |
| Unity PlayMode | **48/48**（T06 新增 10 项；`Rendering_PoleCastsAShadowOnTheRoad` 取消 Ignore；不再有 Ignored） | `evidence/tests/playmode-22.xml`、`measurements_playmode-t06.txt` |
| 浏览器冒烟（52 项） | **52/52**：六次救援 21.8–22.0 s、3 星、峰值 7.4–8.5 kN、fps 53–67；连续 10 次重试最慢 0.8 ms；过载保护 31.0 s 断开；驾驶 56 fps，907×510 59.7 fps（最差 21 ms）、1920×510 59.7 fps（最差 20 ms）；传输 11,435,286 B / 4 个请求（解压后 36,955,606 B）；gameplayStart 353 ms；WebGL 错误 0、严重消息 0 | `evidence/web_smoke/2027-01-01_t06/`（33 张截图） |
| 真实的失败与重试（24 项） | **24/24**：TargetFell 7、TruckFell 3，10 次驾驶全部一次冲下，每次 R 后两辆车回到出生点，最慢 0.6 ms | `evidence/web_smoke/2027-01-01_t06_failures/` |
| 同镜头帧时（1920×1080） | 前（构建 A）2 个 rAF 样本 59.7 fps / 最差 21 ms；**最终构建 3 轮 6 个样本 59.7–59.9 fps / 最差 20–22 ms**。游戏侧遥测 fps：前 53–71（66 个样本），最终构建 43–67（234 个样本，低值是单个样本）。限制：rAF 被 60 Hz 上限截断，本机看不出上限以下的余量；低端设备未测 | `art/before/web/summary.json`、`art/after/web/summary.json`、`web_rerun1_summary.json`、`web_rerun2_summary.json` |
| 验收 5 条 | T06-01…05 全部 PASS（T06-01 的画面变化、T06-02 的手感等用户验收） | `acceptance_T06.csv` |


## 6. HUD 图标（T06-05）

滑轮按钮与计数器改用 `icon_pulley`（此前借用绞盘图标），斜坡改用 `icon_build`（楔形，此前借用锚点图标），"REMOVE"按钮只留文字（套件里没有表示移除的图标，此前借用重试箭头）。回归 `Ui_ToolButtonsAndCountersShowTheirOwnIcons`；浏览器截图 `evidence/web_smoke/2027-01-01_t06/02_driving_forward.jpg`、`03c_mouse_anchor_planted.jpg`。面板与按钮底板是套件的九宫格贴图，页面模板是工程自写的（没有 Unity 标志或占位文字）。**没有做的**：专门的"移除"图标（美术包里没有）；HUD 布局与新手提示属于 T07。

## 7. 缺陷与限制

| ID | 状态 | 内容 |
|---|---|---|
| D-SHADOW-1 | **关闭**（2027-01-01，D-039） | 阴影一直在渲染，是测试读错了像素；数字见 §2 |
| D-RENDER-2 | **已修**（2027-01-01，D-044） | 浏览器构建里没有雾；见 §3。画面变化待用户验收 |
| D-038 | **已修** | 太阳灯不随关卡卸载（§2） |
| D-S2-1 | 记录，未修 | 6×6 全油门时各轴的平均转速不同（最终一轮：前 64–82、中 91–95、后 129–133 rpm，车速对应 113 rpm；上一轮：前 76–83、中 111–112、后 116–128）。`WheelCollider` 在驱动下的固有现象，V0.1 卡车上也有（瞬时值 103/66/105/105 → 55/79/92/62）。画面不受影响：车轮的视觉转动按车速画。测试断言的是"每个轮的平均转速 ≥ 车速对应值的 40%"，没有断言各轴相等 |
| — | 记录 | Editor 图与浏览器图在物体轮廓上差约 1 个像素（§1），原因没有查实 |

## 8. 未测

- 用户试玩、人眼对画面的评价（远景有雾之后的样子、软阴影的样子）。
- 低端设备（4 GB Chromebook 等）、真实 CDN 下的加载、非 Chrome 浏览器、触屏真机、手柄。
- 重型 6×6 和装载机的驾驶手感（只有数值测试）；装载机在真实关卡里作业（推、铲、举）的玩法——T06 只验证了机构能动作。
- 两个新质量设置（软阴影、4×MSAA）在低端 GPU 上的代价：rAF 被 60 Hz 上限截断，本机看不出余量。

## 9. 怎么跑的

```sh
# Editor 的 7 个镜头（Web 质量档 + PC 档）
tools/unity_headless.sh art-after --no-quit -runTests -testPlatform PlayMode \
  -testFilter "RescueWorks.Tests.ArtShotsTests" -rwArtShots "$PWD/evidence/T06/art/after/editor" -testResults /tmp/art.xml
# 浏览器的 7 个镜头 + 帧时（先起服务器：python3 -I tools/serve_web.py release/web --port 8765）
python3 -I tools/web_art_shots.py "http://127.0.0.1:8765/index.html?autotest=1&artshots=1&telemetry=0.5&shotdwell=6" \
  --out evidence/T06/art/after/web --width 1920 --height 1080 --dwell 6 --build release/web
# Editor ↔ 浏览器对照
/Applications/Blender.app/Contents/MacOS/Blender -b --python tools/art_shots_compare.py -- \
  evidence/T06/art/after/editor/mobile evidence/T06/art/after/web evidence/T06/art/editor_vs_web/build_d_mobile.json
# 资产
python3 -I tools/validate_glb.py <S2 包目录> --json evidence/T06/glb_validation_s2.json --compare
python3 -I tools/art_report.py unity/RescueWorks evidence/T06/poly_material_report.json evidence/T06/poly_material_report.md
```
