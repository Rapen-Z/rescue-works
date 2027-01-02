# 测试计划 — Rescue Works（P0 / V0.1）

原则：结论区分 **通过 / 失败 / 未测**；自动化优先（可重复、可归档）；手感、画面、多解法等主观项人工验证并如实记录。

最新一轮（2027-01-01，最终构建 `evidence/logs/build_web_20270101-210623.json`，T06）：**EditMode 23/23、PlayMode 48/48（不再有 Ignore）、浏览器冒烟 52/52、失败与重试 24/24**。上一轮（同日，G1 反馈的构建）是 EditMode 21/21、PlayMode 37 通过 + 1 Ignore、冒烟 52/52、失败与重试 24/24。被取代的中间结果在 `evidence/tests/iterations/` 与 `evidence/web_smoke/iterations/`，结论只引用下面列出的文件。S1（T02–T04）新增的测试和实测数字见 `evidence/T02/`、`evidence/T03/`、`evidence/T04/` 的 README，G1 反馈（2027-01-01）新增的见 `evidence/T05/README.md` 开头一节，T06 新增的见 `evidence/T06/README.md`；下面 §1.1、§1.2 的第一张表是 P0 基线（2026-12-19）的测试和当时的值，S1 改变了行为的行和新增的测试列在表后。

## 1. 自动化测试矩阵

### 1.1 Unity EditMode（23 项，全部通过）

运行：
```sh
tools/unity_headless.sh tests-editmode --no-quit -runTests -testPlatform EditMode \
  -testFilter "RescueWorks.Tests" -testResults "$PWD/evidence/tests/editmode.xml"
```
最新结果：`evidence/tests/editmode-23.xml`（2027-01-01，23/23）。

| 测试 | 验证内容 |
|---|---|
| `AssetManifest_IsWrittenAndCountsMatch` | ASSET_MANIFEST.json 与磁盘上的资产一一对应 |
| `ImportedPrefabs_MatchSourceTriangleCounts` | 导入不丢面（对照 GLB 源面数） |
| `CarPrefab_HasFourWheelsAndTwoHooks` / `TruckPrefab_KeepsFunctionalNodesAtModelledPositions` | 功能节点（车轮/绞盘/拖钩）在建模位置 |
| `VehiclePrefabs_StandOnTheGroundPlane` | 车辆落地高度正确 |
| `KitLibrary_ContainsEveryStandaloneAsset` | 资产库引用齐全 |
| `Level_L01_DataIsValid` / `Level_L01_DragPathIsClimbable` | 关卡数据完整；救援拖拽路径坡度可爬 |
| `Project_GameLayersExist` | Ground/Vehicle/Tool/Prop 图层存在 |
| `RoadTilesTowHooksAndTheToolPrefabs_HaveNoSolidColliders_VehiclesAndObstaclesDo`（原名 `ToolsAndSurfaceProps_…`） | 碰撞体归属正确：路面板、拖钩、工具预制体没有碰撞体，车辆和障碍物有。工具的实心盒是放置时加的（D-033），预制体本身仍然没有 |
| `Render_AllRendererDataAssetsKeepShadowsOffVariants` | 每个 RendererData 保留阴影关闭变体（WebGL 空场景缺陷的防线） |
| `Render_WebTemplateFillsThePageAndHasNoFullscreenButton` | 模板 canvas 100%、无全屏按钮、无 alert、Brotli、无 splash |

S1 新增的 10 项（2026-12-26）：

| 测试 | 验证内容 |
|---|---|
| `Controls_EveryDrivingAndWinchActionHasAKeyAndAnOnScreenButton` | 每个常用动作都有键盘键和屏幕按钮（`ControlMap` 一张表） |
| `Controls_NoKeyDoesTwoJobsAndTheBrowsersOwnKeysAreLeftAlone` | 没有一把键干两件事；Tab、Enter、Backspace、F1–F15 不占用 |
| `Controls_TheKeyLabelsMatchTheHud` | HUD 上显示的键名与表一致 |
| `Controls_TheToolKeysFollowTheToolbar` | 工具键跟着工具栏（T04 之后是 1–5） |
| `Footprints_SideBySideIsFine_TouchingIsNot` | 两块坡道板并排可以，贴边算重叠 |
| `Footprints_AreComparedAlongTheirOwnAxes_NotByBoundingBoxes` | 板的占地按各自朝向比较，不按包围盒 |
| `RampBox_StandsOnItsPoint_TurnedAndWithAir` | 放置检查用的盒子立在地面点上、随朝向转、带 2.5 cm 余量，净空查到 2.4 m |
| `RampPrefab_IsASolidPart` | 套件的坡道板预制体有凸包碰撞体，尺寸 1.5 × 0.65 × 2.7 m |

G1 反馈新增的 1 项（2027-01-01）：

| 测试 | 验证内容 |
|---|---|
| `ToolBoxes_MatchTheKitAndTheModels` | 放置时给器材加的实心盒与套件 `kit_physics.json` 的建议一致（锚点底板 0.52×0.22×0.52、滑轮 0.37×0.72×0.38）；立柱盒站在底板上、到吊环眼、不超过模型高度、不宽于模型；坡道板不另加盒 |

T06 新增的 2 项（2027-01-01）：

| 测试 | 验证内容 |
|---|---|
| `S2ModelsAndIcons_AreImportedAndIndexed` | 阶段包 S2 的 6 个 GLB 和 5 个新图标进了工程：清单里有来源包和 SHA-256，预制体存在，重型 6×6 有六个轮节点、装载机有 boom / bucket 节点和随节点的碰撞体 |
| `Render_PlayerBuildsKeepTheLinearFogVariants` | Graphics Settings 的雾变体裁剪是"手动、只留线性"（D-RENDER-2：进包的场景没有雾，运行时才打开，"自动"裁剪会把线性雾变体裁掉）。只读，不改动设置；构建脚本每次构建前强制写入 |

### 1.2 Unity PlayMode（48 项，全部通过）

```sh
tools/unity_headless.sh tests-playmode --no-quit -runTests -testPlatform PlayMode \
  -testFilter "RescueWorks.Tests" -testResults "$PWD/evidence/tests/playmode.xml"
```
最新结果：`evidence/tests/playmode-22.xml`（2027-01-01，48/48）。机制：真实关卡 + `Physics.Simulate(0.02)` 确定性推进；`Vehicle_Realtime_*` 与 `Game_BootsInRealtimeAndRunsStable` 用真实玩家循环复核。同一解法的任务计时在多次运行间有 0.4 s 左右的波动（如 anchor_pulley 20.9–21.3 s；原因未查，推测与开机后真实帧里的初始微动有关）。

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
| `L01_ReferenceSolutions_CompleteTheRescue` | P0 基线：direct_pull 19.5 s、anchor_pulley 21.3 s。**S1 之后 23.8 s / 26.4 s**（入区保持 1.2 → 2 s、松绳卷速 2.0 → 1.5 m/s）；**2027-01-01 起 21.8 s / 21.7 s**（车入区即驻车制动，不再向前滑），均 3 星 |
| `L01_ReelReleasedAtTheZoneEarnsThreeStars` | P0 基线：入区即松开 E 3 星、车损 2.3%；**按住 E 到结束 2 星、车损 8.4%**（车入区后被收绳拖到卡车车尾）。**S1（T03）之后两种操作都是 3 星、0 次碰撞**（D-BAL-1 已修） |
| `L01_LazyPullFromSpawn_DoesNotComplete` | （S1 起改名为 `L01_LazyPullFromSpawn_JamsAtTheRailAndTheWinchLetsGo`，见下）直线硬拉 60 s 未通关 |
| `Mission_FailsWhenTheCarFallsAndResetsInstantly` | 失败判定 + 重置 0.1 ms 回初始位姿 |
| `Mission_RescueCountsOnlyInsideTheSafeZone` | 四轮入区并驻停才结算（S1 起保持时间 2 s、静止阈值 0.35 m/s） |
| `Mission_RetryKeepsTheRigWithoutPulling` | P0 基线：direct_pull 的钢缆保留且松弛；anchor_pulley 的钢缆因 41 m > 40 m 被断开。**S1（T03）之后绳长 42 m，2027-01-01 起 46 m（锚点移远，D-034），两条解法的钢缆都保留**：松弛 0.60 m、峰值张力 0 N、车 1–3 s 位移 0.001 m、重试 0.08–0.10 ms |
| `Game_BootsInRealtimeAndRunsStable` | 真实循环 3 s 无 NaN、无坠落、gameplayStart 恰 1 次；加载 76 ms |
| `Hud_BarsShowTheirValues` | 张力条宽度 = 张力/额定（7.0 kN / 12 kN → 0.580），损伤条宽度 = 损伤比例（0.558 → 0.558；0.023 → 0.023）；静止时三条均为 0 |
| `Rendering_ShadowKeywordsFollowTheRealShadowCasters` | 渲染一帧后主光阴影关键字跟随真实光源开/关；附加光阴影关键字保持关闭 |
| `Rendering_PoleCastsAShadowOnTheRoad` | **通过（2027-01-01 起取消 Ignore，D-SHADOW-1 结案）**：灰色接收面上立杆的影子把亮度从 0.632 压到 0.498（暗 21%）。此前的"Ignore"是测试误判——取屏幕坐标时相机的渲染目标已被清空，按 Game 视图像素取点、却在另一尺寸的渲染目标上读像素 |
| `Rendering_TerrainSeenUnderTheRoadTilesSitsBelowTheirTopFace` | 路面板下方的可见地形低于板面（中间 0.040 m、板边 0.013 m；要求 ≥ 0.025 m / 0.008 m），碰撞面保持真实高度（D-RENDER-1） |
| `Rendering_RoadDoesNotChangeWhenTheCameraMovesByAFractionOfAPixel` | 镜头只移动 0.2–0.4 mm 后，变化超过 14/255 的像素占 0.04%（上限 0.1%）；修复前是 8.60% |

S1 新增 / 改写的 PlayMode 测试（2026-12-26；实测数字见各任务的 README）：

| 测试 | 任务 | 验证内容 |
|---|---|---|
| `Vehicle_HoldsOnASlopeAndStartsOnIt` | T02 | 15° 坡上停车 5 s 滑动 0.001 m；坡上前进、倒车都能起步 |
| `Vehicle_StartsBrakesAndReversesOnTheFlat` | T02 | 平地满油门 2 s 5.54 m、最高 54 km/h、19.4 km/h 刹停 1.10 m、倒车 2 s 4.86 m |
| `Vehicle_SharpTurnsStayOnTheirWheels` | T02 | 慢车满舵半径 5.5 m；11 m/s 入弯满舵不翻 |
| `Vehicle_DrivesTheSameAt60And144And165FramesPerSecond` | T02 | 同一段驾驶在三种帧率下速度差 ≤ 0.4 m/s、航向 ≤ 2.2°、位置 ≤ 0.7 m |
| `Vehicle_Realtime_At60And144And165FramesPerSecond` | T02 | 真实播放循环 60 / 144 / 165 fps，4 s 走 19.0 m |
| `Vehicle_TeleportDoesNotKickTheBody` | T02 | 传送后横放在半空 0.5 s：角速度 0.00 rad/s（修复前 10.54，D-PHYS-2） |
| `Truck_RolloverIsDetectedAndRetryPutsItBackOnTheRoad` | T02 | 横放 2 s 判翻车并提示；重试回出生点四轮着地，再能开走 |
| `Camera_HidesATreeThatStandsBetweenItAndTheTruck` | T02 | 镜头被树冠挡住时这棵树不画，移开后 0.7 s 内恢复（D-CAM-1） |
| `Winch_StallsAtTheRatedPullInsteadOfEatingRope` | T03 | 到额定拉力后卷筒停转：8 s 只再收 0.010 m（修复前 2.29 m，D-PHYS-1） |
| `Winch_OverloadWarnsBeforeTheCutOut_AndLettingGoInTimeKeepsTheLine` | T03 | 堵转 0.35 s 警告，4 s 松开钢缆；警告期间松开 E 钢缆保留 |
| `Winch_SlackLinePullsNothingUntilTaut` | T03 | 松索静置不受力；卡车开走后车走过的路 = 被收短的绳（3%） |
| `Winch_TwentyConnectDisconnectResetCyclesLeaveNothingBehind` | T03 | 20 轮布线 → 牵引 → 四种方式收场，每轮后没有残留的钢缆、渲染器、刚体、关节 |
| `Winch_FocusLossAndPauseReleaseHeldInputs` | T03 | 失焦 / 暂停时释放按住的键和屏幕按钮，恢复后不自行收绳 |
| `L01_LazyPullFromSpawn_JamsAtTheRailAndTheWinchLetsGo` | T03 | 出生点直拉：25.5 s 起堵转在额定拉力，25.8 s 警告，30.2 s 松开钢缆（2027-01-01 起判定"卡住"时忽略 0.05 s 以内的张力毛刺，与绞盘自己的堵转计时一致） |
| `Ramp_PreviewAndClickAgree_AndIllegalSpotsAreRefused` | T04 | 坡道板：8 个屏幕点位预览与点击一致；车下、陡坡、另一块板上、没有板了都被拒绝 |
| `Ramp_IsSolidForWheelsAndRope_AndNothingIsLeftAfterUndoRemoveAndClear` | T04 | 钢缆从板上绕过（3.00 → 3.33 → 3.00 m）；两块板卡车升高 0.36 m；撤销 / 删除 / 清空后无残留 |
| `L01_DirectVersusPulley_ComparedOnTheSameCar` | T04 | 直拉 vs 改向：卡车离缺口 3.8 对 14.3 m，钢缆 1 段对 2 段（折转 100.2°），拉卡车方向相差 102.6°，22.8 s 对 22.7 s（2027-01-01 锚点移到路肩之后的数字；此前 3.7 对 14.0 m、90.6°、93°） |

G1 反馈新增的 PlayMode 测试（2027-01-01）：

| 测试 | 验证内容 |
|---|---|
| `Gear_IsSolidToVehicles_AndTheReferencePulleyStandsClearOfTheTowedCar` | 三段：① 卡车油门到底撞 5 m 前的锚点 + 滑轮——车头最多挤进立柱 0.04 m 停住、up ≥ 1.000、锚点不动、清掉后碰撞体数回基线；② 被绞盘以 12.0 kN 拉拽的车保险杠停在车道里的锚点前，4 s 后过载断开，任务仍进行；③ 参考解法（锚点在路肩 −4.0）：车入区时 1.483 m/s，0.5 s 后 0.02 m/s，停在 x 2.67，车头离锚点底板 4.56 m，22.3 s 3 星 |
| `Mission_AfterAFallAndRetryTheCarStaysOnItsBench` | 车滚下碎石坡（掉线时车轮约 260 rpm）→ 任务失败 → 重试：一步后车轮 0 rpm、水平速度 0.000，7 s 内离开出生点最多 0.03 m，任务进行中 |

T06 新增 / 改写的 PlayMode 测试（2027-01-01；实测数字在 `evidence/T06/measurements_playmode-t06.txt`）：

| 测试 | 验证内容 |
|---|---|
| `Rendering_TheTruckCastsAShadowOnTheRoad_AtTheWebAndThePCQuality` | 04 镜头机位、Web 质量档和 PC 档各一遍：卡车旁路面上 20 个取样点与"关掉太阳阴影"时逐一比较，最暗的一点至少暗 15%、至少 4 个点暗 10% 以上（实测 0.2251 → 0.1706，13 个点；PC 档 0.2241 → 0.1627，14 个点） |
| `Level_UnloadingTakesTheSunWithIt` | 卸载关卡后场景里没有太阳灯（修复前红：`red_sun_leak.xml`——太阳灯是独立场景对象，不随关卡销毁） |
| `HeavyTruck_StandsOnSixWheelsAtTheModelsAxles` | 六个独立车轮节点在模型的轮轴上（x ±1.12，z 2.3 / −0.9 / −2.1 m，r 0.59），轮心离地 0.59 m；车身网格 2.25 × 2.10 × 6.88 m（离地 0.72–2.82 m）；静止时三轴载荷 0.44 / 0.31 / 0.25 |
| `HeavyTruck_CollisionFollowsTheModel` | 三只车身碰撞盒（合计 2.30 × 2.08 × 6.90 m）与车身网格的六个面都对得上（余量 2 cm），不比车身更宽 / 更高 / 更长 |
| `HeavyTruck_DrivesOnAllSixWheels_AndSteersWithTheFrontPair` | 全油门 4 s 到 7.01 m/s，六个轮都在地上、都有驱动力，平均转速 ≥ 车速对应值的 40%；前轮 22.7° 时车向右转 49.5°；满刹 2.5 s 后 < 0.3 m/s |
| `Loader_BoomLifts_BucketCurls_AndBothHoldTheirAngle` | 臂升到 45° 上限刀刃抬高 ≥ 1.8 m 并向后收回；无指令保持角度（±0.01 m）；翻斗到 45° / −40° 上限；臂下限 −18° 时铲斗碰撞体不低于地面 |
| `Loader_BucketPushesACrate_AndItsColliderTravelsWithTheArm` | 铲斗推着 60 kg 的箱子走 ≥ 0.5 m；臂升起后铲斗碰撞体中心升高 ≥ 1.5 m |
| `Level_ParkedMachinesStandInTheLayBy_ClearOfRoadAndProps` | 两台支援车辆停在 L01 的路肩停车区：不可驾驶、驻车制动；2 s 横向位移 < 3 cm、全部车轮着地、车身范围内没有道具 / 地形、离路缘 0.6 m 以上、停车区里没有树 |
| `ArtShots_EveryPoseShowsItsSubject_AndTheSetIsWrittenWhenAsked` | 7 个固定镜头每个都能看到自己的主体、不被地形或道具挡住；`-rwArtShots <目录>` 时按 Web 质量档和 PC 档各写一套 1920×1080 JPEG |
| `Ui_ToolButtonsAndCountersShowTheirOwnIcons` | 滑轮 / 斜坡按钮和计数器显示自己的图标，REMOVE 没有图标（T06-05） |

T06 的"红"证据：`evidence/tests/red_sun_leak.xml`（太阳灯挂到关卡根节点之前：卸载后仍剩一盏）、`red_fog_variants.xml`（雾裁剪改手动之前：Expected 2, But was 0）。

G1 反馈的"红"证据：`evidence/tests/red_gear_not_solid.xml`（器材实心之前：卡车碾过锚点，驶出 25.16 m，最快 10.06 m/s）、`evidence/tests/red_reset_car_rolls_off.xml`（车轮落定之前：重试后 7 s 内车走出 14.3 m 并再次掉下）。

S1 的"红"证据：`red_winch_no_fix.xml`（绞盘修复前：吞绳 2.292 m、按住 E 2 星、滑轮组重试断缆）、`red_teleport_kick_no_fix.xml`（防倾杆修复前：10.54 rad/s、翻车测试被弹回）。

回归测试的"红"证据（测试确实能抓到缺陷）：`evidence/tests/red_retry_no_fix.xml` 是在**关闭重试修复**的情况下运行 `Mission_RetryKeepsTheRigWithoutPulling` 的结果——松弛量 −0.11 m、张力 12,000 N、3 s 内车位移 13.957 m、卡车 19.794 m，断言失败。同一目录下的 `red_road_flicker_no_fix.xml` 是**修复路面闪烁（D-RENDER-1）之前**运行两个新回归测试的结果：路面板下方的可见地形比板面低 0.000 m；镜头只移动 0.4 mm 就有 8.60% 的像素变化（修复后 0.04%）。

### 1.3 浏览器冒烟测试（52 项 + 失败与重试 24 项，全部通过）

```sh
python3 -I tools/serve_web.py release/web --port 8765 --log evidence/logs/web_requests_<日期>.jsonl &
python3 -I tools/web_smoke.py "http://127.0.0.1:8765/?autotest=1" --out evidence/web_smoke/<日期>_s1                        # 52 项，约 6 分钟
python3 -I tools/web_smoke.py "http://127.0.0.1:8765/?autotest=1" --scenario failures --out evidence/web_smoke/<日期>_l01_failures  # 失败与重试 10 次，约 4 分钟
```
机制：独立临时 profile 的 headless Chrome（DevTools 管道），真实 `Input.dispatchKeyEvent` 按键和 `Input.dispatchMouseEvent` 鼠标事件（移动、点击、右键）；URL 带 `?autotest=1`（自检遥测 + F8/F9 脚本化解法）。流程：驾驶 / 倒车 / 重试 → 工程模式：鼠标布线（绞盘 → 拖钩、锚点、被拒的锚点、滑轮、走滑轮的钢缆、撤销、删除）→ 鼠标放坡道板（预览、点击、三种被拒、右键转向、第二块、第三块被拒、撤销、删除）→ 两条解法各 3 次（按住 E 到底 2 次、到位后松开 E 1 次），每次之后 R 重试 → 连续 10 次重试 → 出生点直拉的过载保护 → 907×510 与 1920×510 → 帧率与传输。`failures` 场景按遥测闭环驾驶（URL 自动加 `&telemetry=0.25`）：从出生点开下碎石坡道冲崖，任务失败后 R，共 10 个循环。输出：`summary.json`（每项的实测值）、`console.jsonl`、`chrome_stderr.log`（不入库）、JPEG 截图。任何一项失败退出码非 0。

最新结果：`evidence/web_smoke/2027-01-01_t06/summary.json`（52/52）和 `evidence/web_smoke/2027-01-01_t06_failures/summary.json`（24/24），都在 2027-01-01 的最终构建上（六次救援 21.8–22.0 s、3 星；失败与重试 TargetFell 7、TruckFell 3，10 次全部一次成功）。同日的 `2027-01-01_g1/`、`2027-01-01_l01_failures/` 是 G1 反馈构建的（保留作对照）。数字的含义和截图在 `evidence/T05/README.md`、`evidence/T06/README.md`。

| 检查（项号） | 最新实测 |
|---|---|
| 加载与遥测（1） | gameplayStart 361 ms（同一天冒烟 361、失败场景 335、录屏 342 ms） |
| 驾驶（2–4） | W：11.05 m，最高 22.3 km/h；S：6.14 m；R：卡车回出生点 0.00 m，重试 0.60 ms |
| 真实鼠标布线（5–14） | 绞盘 → 拖钩连上钢缆；锚点在路肩上放下（`spot:anchor`）；车下被拒；第三个被拒；滑轮挂上；钢缆走滑轮；撤销；删除工具 |
| 坡道板（15–24） | 预览有效 → 点击放下；车下 / 陡坡 / 第一块板上被拒（预览与点击一致）；右键转 15°；第二块放下；第三块被拒；撤销；删除工具 |
| 解法 1 / 2，按住 E 到底（26–37） | 各 2 次：收绳 21.9 s / 21.8 s，**Won，3 星**；结算峰值张力 8.0 / 8.7 kN；之后 R：钢缆保留、器材保留、张力 0 |
| 解法 1 / 2，到位后松开 E（38–43） | 各 1 次：19.7 s 松键，约 2 s 后结算，**3 星**；重试同上 |
| 每条解法 3 次（44） | 3 / 3 |
| 连续 10 次重试（45） | resets 7 → 17，最慢 0.50 ms，漏 0 次 |
| 过载保护（46–47） | 鼠标从出生点连直线钢缆，按住 E：34 s 起过载倒计时，按 E 后 30.8 s 绞盘松开钢缆，峰值 12.0 kN |
| 视口（48–49） | 907×510、1920×510 下画布铺满 |
| 控制台（50–52） | 0 WebGL 错误、0 严重消息、无报错横幅 |
| 帧率与传输 | 驾驶 56–59，救援 53–67；rAF 59.7 / 59.9 fps（两种尺寸，最差帧间隔 21 / 20 ms）；4 请求 / 10,713,231 B（≤ 50 MB 硬指标） |
| 失败与重试（另一场景，24 项） | 10 个循环都由坠落导致任务失败（TargetFell 8、TruckFell 2），全部一次成功（共 10 次驾驶）；10 次 R 后两辆车回到出生点、停住、任务进行中，最慢 0.3 ms。路线：按朝向保持的右转对准坡道正中、直冲下去撞上被困车（D-037）；旧转向方式的第一轮是 22/24（17 次驾驶里 8 次搁住） |

"红"证据：2026-12-12 构建的旧遥测（`evidence/web_smoke/2026-12-12_l01/console.jsonl`）按同一判据回放（`retry_defect_replay.json`）——重试后第一条遥测张力 12.0 kN，1.3 s 时车已离开起点 5.75 m，判据不通过。另一类教训（2026-12-26）：第一轮 52 项"全部通过"，但"到位后松开 E"的两遍其实一次也没有松键——松键判定还要求张力 > 0.2 kN，而到位那一刻张力是 0。读 `summary.json` 里的实测值（`releasedAfterS` 是空的）才发现。**只数通过项不够，要读实测值**；判定改正后（没松键就判失败）整轮重跑（`DECISIONS.md` D-029）。

### 1.4 自动化没有覆盖、靠截图复核发现的问题（记录方法局限）

2026-12-18 的三处缺陷都不是测试先发现的：重试拖车（读遥测发现）、HUD 进度条恒满与提示文案错误（逐张看截图发现）。前两者事后都有回归测试；**画面/排版类问题仍只有人工看图**，P1 起每次构建后必须过一遍 12 张截图并记录。2026-12-19 的路面逐帧闪烁（D-RENDER-1）同样是用户试玩发现的：单张截图看不出翻转。现在每次录屏后用 `tools/frame_flicker.py` 比较相邻帧（结果在 `evidence/T01/flicker/`），作为固定检查。

S1（2026-12-26 / 12-31）逐张看截图记下的、自动化没有断言的画面问题：锚点挂着滑轮时两个名称标签叠在一起；行驶模式下仍画着连接点名称；任务失败后速度表还显示最后的车速（`PROJECT_STATUS.md` 缺陷表 D-HUD-4…6）。坡道板的预览和放下后的样子只在录屏静帧里看过（`evidence/T05/recording_stills/07_ramp_preview.jpg`、`08_ramp_laid.jpg`），没有自动检查。

## 2. 人工验证清单（P0 已做 / 未做）

| 项 | 状态 | 说明 |
|---|---|---|
| 键鼠手感（驾驶/建造/绞盘） | 自动化已做；**手感未测** | 冒烟用真实键鼠事件走完全部流程（`evidence/web_smoke/2026-12-31_s1/`）；手感本身要靠人试玩，用户的试玩在 G1 |
| 两条解法的真实可玩性 | 已做 | 浏览器里每条 3 次、都是 3 星（共 6 次）；真实失败与重试 10 次 |
| 文本在 907×510 可读 | 部分通过 | 截图可读，但左上提示字号偏小（已列入打磨清单） |
| 触屏 | **未测** | 触屏按钮已实现（`GameUI.BuildTouchControls`），无真机验证；移动端未宣称支持。坡道板只能用鼠标右键转，触屏上没有对应操作 |
| Safari / Firefox / Edge | **未测** | 仅 Chrome 158 验证 |
| 4 GB Chromebook | **未测** | 无设备（CrazyGames T7） |
| 音频 | **未实现** | 场景中只有 AudioListener，无声源；P2 计划 |
| 设置（音量/灵敏度/静音） | **未实现** | P2 计划 |

## 3. 缺陷登记

| ID | 严重度 | 描述 | 状态 |
|---|---|---|---|
| D-SHADOW-1 | 中（视觉） | ~~实时投射阴影不可见~~：2027-01-01 查明是测试读错了像素（取屏幕坐标时相机的渲染目标已被清空，按 Game 视图像素取点、在另一尺寸的渲染目标上读像素），阴影一直在渲染 | **已关闭（2027-01-01，T06，D-039）**：灰色面上杆影暗 21%，游戏路面上卡车影子暗 24%（Web 档）/ 27%（PC 档）；`Rendering_PoleCastsAShadowOnTheRoad` 取消 Ignore，新增两个质量档的卡车阴影测试 |
| D-RENDER-2 | 中（画面） | 浏览器构建里没有雾（关卡在运行时打开线性雾，进包的场景里没有雾，构建按"自动"裁剪掉了线性雾变体）；浏览器远景 = Editor 关掉雾的样子 | **已修复（2027-01-01，T06，D-044）**：雾裁剪改为手动、只留线性，构建脚本每次构建前写入；EditMode `Render_PlayerBuildsKeepTheLinearFogVariants`（红 → 绿）。修复后浏览器远景与 Editor 一致（`evidence/T06/art/editor_vs_web/`）；数据文件 +552 KB。画面变化待用户验收 |
| D-RESET-1 | 高（玩法） | 重试后钢缆保持上一局收短的长度并绷到 12 kN 额定拉力，无人操作就把复位的车和卡车拖走（浏览器：1.3 s 内车离开起点 5.75 m；Editor：3 s 内车 13.96 m、卡车 19.79 m）。2026-12-12 的冒烟"重试通过"只看了 `state=Running`，没看张力，所以漏过 | **已修复（2026-12-18）**：`CableLink.Reslack` 重放绳；放不下时断开并在 HUD 提示。回归：PlayMode + 冒烟两次"重试后无拉力" |
| D-HUD-2 | 中（HUD） | 张力条与两条损伤条始终画满：无贴图的 `Image` 忽略 `fillAmount`。只有数字和颜色是对的，此前所有截图复核都没发现 | **已修复（2026-12-18）**：按值缩放矩形；`Hud_BarsShowTheirValues` |
| D-HUD-3 | 低（HUD） | 车入区后仍按住 E 时，提示先命中"过载——改变拉力方向"或"收松绳"，而不是"松开 E 让它停稳"；重试断缆提示文字深色压深色底 | **已修复（2026-12-18）**：入区提示优先；提示改米白粗体 |
| D-RENDER-1 | 高（画面） | 路面逐帧闪烁：素材路面板的顶面与地形路基面同在 y = 0，两层面共面争夺深度，镜头每帧的微小移动就让整片路面在深色沥青与地形灰色之间翻转。用户在 G0 验收试玩时发现；冒烟和截图都没抓到，因为截图是单帧 | **已修复（2026-12-19）**：只把显示用的地形网格在路面板下压低（`TerrainBuilder.ShelfDip`），碰撞网格不变，模型不动。回归：PlayMode 两项（先红后绿）+ 录屏逐帧对比（镜头静止时逐帧平均差异 1.33 → 0.05） |
| D-BAL-1 | 低（平衡） | 按住 E 不松：直拉时车入区后仍以松绳速度被拖行约 4 m，在钢缆收尽处撞上卡车车尾 → 丢第 3 星 | **已修复（2026-12-26，T03）**：车四轮入区后绞盘停止收绳、保持绳长；按住 E 与松开 E 都是 3 星、0 次碰撞（`L01_ReelReleasedAtTheZoneEarnsThreeStars`，先红后绿；浏览器 6 次救援都是 3 星） |
| D-PHYS-1 | 低（物理） | 绞盘到额定拉力后仍以 0.3 m/s 收绳（"吃绳"），而不是堵转 | **已修复（2026-12-26，T03）**：绳在额定拉力上且绳路不再变短时卷筒停转（8 s 只再收 0.010 m）；卡住 0.35 s 报过载、4 s 松开钢缆，倒计时内松手钢缆保留（`Winch_StallsAtTheRatedPullInsteadOfEatingRope`、`Winch_OverloadWarns…`；浏览器：按 E 后 30.9 s 断开） |
| D-BAL-2 | 低（关卡） | anchor_pulley 从出生点需要 41 m 绳 > 40 m，重试后钢缆被断开需重连 | **已修复（2026-12-26，T03）**：绳长 42 m；两条解法重试后钢缆都保留（`Mission_RetryKeepsTheRigWithoutPulling`；浏览器每次重试后张力 0） |
| D-HUD-1 | 低 | 左上提示文字在 907×510 偏小；"Winch" 标签与卡车重叠 | 打磨清单（P1） |
| D-CAM-1 | 低 | 树冠可遮挡追车相机（绞盘截图中挡住卡车前半）；初始视角下被困车不易发现 | **已修复（2026-12-26，T02）**：树冠上的镜头专用触发体，挡住时这棵树不画、0.4 s 后恢复（`Camera_HidesATreeThatStandsBetweenItAndTheTruck`；录屏遥测里驾驶时最多隐藏 2 棵）。"开局不易看到被困车"这一半没有改；观感待 G1 试玩 |
| D-PHYS-2 | 中（物理） | 传送（重试 / 回出生点）后的第一步，防倾杆用的是传送前的车轮接地点：车横放在半空时被转出 10.5 rad/s，在空中自己翻回轮子朝上 | **已修复（2026-12-26，T02）**：传送后的第一步防倾杆不工作、行程钳制 0–1；`Vehicle_TeleportDoesNotKickTheBody`（先红后绿，`red_teleport_kick_no_fix.xml`） |
| D-TEST-1 | 高（测试） | 工程模式的真实鼠标布线（悬停、预览、点击、右键、撤销、预算拒绝）在浏览器里没有任何测试或录屏证据；冒烟和录屏都按 F8 / F9 | **已关闭（2026-12-26，T05）**：冒烟第 7–24 项用真实鼠标事件布线、放板、撤销、删除；录屏里也有鼠标布线和放板 |
| D-HUD-4 | 低（HUD） | 锚点上挂着滑轮时，两个名称标签画在同一位置（"Anchor 1 / Pulley 2" 叠在一起） | 打磨清单（P2）；`evidence/web_smoke/2026-12-31_s1/10_overload_warning.jpg` |
| D-HUD-5 | 低（HUD） | 行驶模式下仍画着连接点名称（Winch / Front tow hook / Rear tow hook） | 打磨清单（P3）；同上 |
| D-HUD-6 | 低（HUD） | 任务失败、世界冻结后，右下角的速度表仍显示坠落瞬间的车速 | 打磨清单（P3）；`evidence/web_smoke/2026-12-31_l01_failures/F01_failure_panel.jpg` |
| D-AUTO-1 | 低（发布） | `?autotest=1` 自测模式（遥测、F8 / F9 一键布线）随发布构建编译 | 未决；T17 / T21 |
| D-PHYS-3 | 高（物理） | 摆下的锚点 / 滑轮对车辆不是实体：卡车以 10 m/s 从锚点上碾过；参考解法里被拖上来的车停在自己的滑轮顶上。用户在 G1 验收时指出 | **已修复（2027-01-01，T05 G1 反馈，D-033）**：放置时加实心盒；参考解法的锚点移到路肩 (−4.0, 0, 0)，绳长 46 m（D-034）。回归 `Gear_IsSolidToVehicles_AndTheReferencePulleyStandsClearOfTheTowedCar`（红 25.16 m → 绿 0.04 m）、EditMode `ToolBoxes_MatchTheKitAndTheModels` |
| D-BAL-3 | 中（玩法） | 被困车四轮入区、绞盘停转后自由滑行 6.4 m，从安全区另一头滑出去，任务完不成（此前被"车压在滑轮上"掩盖，挪开锚点后暴露） | **已修复（2027-01-01，D-035）**：入区即驻车制动（220 N·m/轮），滑行 0.33 m 停住；HUD 提示同步。手感待试玩 |
| D-RESET-2 | 高（玩法） | 车被撞下台地、失败、重试后：车回到出生点却以约 0.5 m/s 自己走、6.6 s 后再次掉下（重录时发现）。传送清不掉车轮转速，路面把转动变成车的前进 | **已修复（2027-01-01，D-036）**：传送时车轮在转才落定 0.12 s（制动 + 暂去抓地）。回归 `Mission_AfterAFallAndRetryTheCarStaysOnItsBench`（红 14.3 m → 绿 0.03 m）。此前的测试没抓到：失败场景每次都在 7 s 内又按了 R，Editor 的坠落重置测试只看 1 s、允许 0.5 m |

## 4. 后续阶段测试计划（纲要）

- **P1**：真机触屏（iPhone/Android 浏览器）、Edge/Safari、外部试用者首次操作观察（总指令 §6）、手感迭代（扭矩曲线、绞盘起拉冲击的重测）、每次构建后的截图复核；每次构建后重跑两个冒烟场景（52 项 + 失败与重试）。
- **P2**：存档/读档回归、长时间会话内存曲线、更多关卡的数据校验自动化（每关 JSON 必须有两条已验证解法才合入）。
- **P3**：4 GB Chromebook 实机、10 Mbps 网络剖面、P50/P95 帧时间、CrazyGames 官方 Preview 工具。
- **P4**：提交材料核对（封面三尺寸、预览视频双机位）、SDK 事件冒烟。
