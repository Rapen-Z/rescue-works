# TASK_LOG — Rescue Works

一行一个最小可交付子项。状态只用 PASS / FAIL / BLOCKED / IN_PROGRESS / NOT_RUN，并且只写实际做过的（命令与证据在对应文件里）。2026-12-18 之前的条目是按续开发手册补记的，当时还没有任务卡。

| 日期 | 任务 | 子项 / 做了什么 | 状态 | 证据 / 提交 |
|---|---|---|---|---|
| 2026-12-05 | （手册前）P0 | 交接包阅读与工具链审计：Unity CLI 1.3.0、Unity Personal 许可激活、Unity 6000.3.30f1 + WebGL 模块安装、Blender 5.2.5 LTS 安装 | PASS | `evidence/logs/unity_installer_verify_2026-12-05.log`、`DECISIONS.md` D-001 |
| 2026-12-05 | （手册前）P0 | V0.1 美术套件独立校验（19 GLB + 14 UI PNG 的哈希、面数、节点） | PASS | `evidence/logs/artkit_hashes.json`、`glb_validation.json`、`ui_png_validation.json` |
| 2026-12-05 | （手册前）P0 | 市场 / 竞品 / CrazyGames 与 Steam 规则研究（官方页面原始引用） | PASS | `docs/MARKET_RESEARCH.md`、`COMPETITOR_ANALYSIS.md`、`CRAZYGAMES_REQUIREMENTS.md`、`docs/research/` |
| 2026-12-11 | （手册前）P0 | Unity 工程（URP 17.3.0）、资产导入、EditMode / PlayMode 测试、首个 Web 构建 | PASS | `evidence/tests/vehicle-1.xml`（`iterations/`）、`evidence/logs/build_web_20261211-*.json` |
| 2026-12-12 | （手册前）P0 | 修复 URP 17.3 WebGL 空场景缺陷（`ShadowOffVariants`）；自定义页面模板；本地 Brotli 服务；浏览器冒烟 16 项通过 | PASS | `DECISIONS.md` D-003–D-006、`evidence/web_smoke/2026-12-12_l01/` |
| 2026-12-12 | （手册前）P0 | 阴影缺陷排查（13 项实验）→ 记为未决缺陷 D-SHADOW-1 | FAIL（缺陷未决，已登记） | `evidence/web_probe/`、`evidence/screenshots/editor_shadow_exp_*.png`、`docs/TEST_PLAN.md` |
| 2026-12-12 | （手册前）P0 | 设计 / 物理 / 关卡 / 技术 / 测试 / 性能 / 美术 / 授权 / Steam / 留存文档 | PASS | `docs/` |
| 2026-12-18 | （手册前）P0 | 修复 D-RESET-1：重试后钢缆绷紧拖走两车。`CableLink.Reslack` + HUD 提示；回归测试先在关闭修复时跑红 | PASS | `evidence/tests/red_retry_no_fix.xml`、`playmode-15.xml`、`DECISIONS.md` D-013 |
| 2026-12-18 | （手册前）P0 | 修复 D-HUD-2（张力条 / 损伤条恒满）与 D-HUD-3（入区后的提示、断缆提示配色） | PASS | `Hud_BarsShowTheirValues`（`playmode-15.xml`）、`evidence/web_smoke/2026-12-18_l01/07b_after_retry_solution2.png` |
| 2026-12-18 | （手册前）P0 | 最终构建 + 全量复测：EditMode 12/12、PlayMode 17 通过 + 1 Ignore、浏览器冒烟 19/19 | PASS（Ignore 的 1 项 = D-SHADOW-1） | `editmode-12.xml`、`playmode-15.xml`、`evidence/web_smoke/2026-12-18_l01/summary.json`、`build_web_20261218-194957.json` |
| 2026-12-18 | T00 | 读取续开发手册（`游戏规划/`，2026-12-15）并对齐：构建改为 ZIP + SHA-256 单独交付，不再入库 | PASS | `DECISIONS.md` D-016 |
| 2026-12-18 | T00 | 本地备份：完整工作树打包到工程目录之外，记录 SHA-256 | PASS | `RescueWorks_backups/RescueWorks_worktree_before-git_2026-12-18.zip`、`BASELINE.md` §2 |
| 2026-12-18 | T00 | 构建打包与哈希 | PASS | `release/RescueWorks_web_0.1.0_2026-12-18.zip`（SHA-256 `b625270c…ecb8c`） |
| 2026-12-18 | T00 | 工程盘点：引擎、包与锁文件、源码 / 资产 / 文档 / 证据数量、`.meta` 完整性 | PASS | `evidence/T00/inventory.json`、`BASELINE.md` §4 |
| 2026-12-18 | T00 | 密钥 / 令牌 / 个人信息 / 许可 / 大文件检查 | PASS（35 个证据文件含本机主目录路径，公开前已替换为 `~`） | `BASELINE.md` §5、`evidence/T00/publication_scrub.json` |
| 2026-12-18 | T00 | Git 基线：`git init`（`main`）、暂存 1,152 个文件（53.5 MB，无缓存 / 构建产物）、根提交打标签 `t00-baseline`；提交身份改为 GitHub noreply 邮箱 | PASS | 提交 SHA 见任务回报与 `RescueWorks_backups/T00_baseline_shas.txt` |
| 2026-12-18 | T00 | 公开前处理：文本证据里的主目录路径替换为 `~`（35 个文件 63 处）；历史重建为单个根提交；提交身份改为 GitHub noreply 邮箱 | PASS | `evidence/T00/publication_scrub.json`、`commit.json` |
| 2026-12-18 | T00 | 建公开仓库并推送：`Rapen-Z/rescue-works`，`main` + 标签 `t00-baseline`，远端 SHA 与本地核对一致 | PASS | https://github.com/Rapen-Z/rescue-works ，基线 `ffcef990f7a241f404855e6f1d1c297d772ec5d4` |
| 2026-12-18 | T00 | 状态文件记录远端、推送结果与基线 SHA | PASS | 提交见 `git log main`（在基线之后） |
| 2026-12-18 | T01 | 读取阶段包 S0（START_HERE、T01 卡、`qa/acceptance.csv`、`design/`、`art/`）；确认包内旧素材包与交接包是同一个文件（SHA-256 相同），按包内要求不导入、不覆盖 | PASS | 解压位置在工程目录之外（隔离目录）；`CURRENT_STATE_AUDIT.md` §10 |
| 2026-12-18 | T01 | 录制当前画面与操作：新增 `tools/web_record.py`（Chrome 逐帧抓取）与 `tools/encode_recording.py`（Blender 编码）；72.8 s，两次救援均 3 星 | PASS | `evidence/T01/recording.json`、`recording_stills/`（11 张）；MP4 在工程目录之外，SHA-256 `c4e53807…2618` |
| 2026-12-18 | T01 | 模型对比：新增 `tools/kit_vs_project.py`；19 个 GLB / 63,964 面 / 14 张 UI 图与收到的套件逐字节一致，没有降级 | PASS | `evidence/T01/model_comparison.json` |
| 2026-12-18 | T01 | 用同一构建重新运行浏览器冒烟 | PASS 19/19 | `evidence/T01/web_smoke/summary.json`、`console.jsonl` |
| 2026-12-19 | T01 | 竞品与平台规则复核（实际读取 5 款浏览器竞品页面、卡车标签页、11 个官方页面）；硬性数值未变，补记 5 条规定；Mechacraft.io、Ridgebound、Steam 参照作未复核 | PASS（有未复核项，已列明） | `evidence/T01/competitor_recheck_2026-12-19.json`、`docs/CRAZYGAMES_REQUIREMENTS.md` §11、`docs/COMPETITOR_ANALYSIS.md` §5 |
| 2026-12-19 | T01 | 现状审计：49 项功能对照（代码位置 → 证据 → 缺口 → 任务 ID）、缺陷表（未决 8 个：P0 0、P1 3、P2 4、P3 1）、未测项、可跳过的后续任务、G0 送审材料 | PASS | `CURRENT_STATE_AUDIT.md` |
| 2026-12-19 | T01 | 填写阶段包验收表 5 项 | PASS（开发方自检；G0 待用户独立验收） | `evidence/T01/acceptance_S0.csv` |
| 2026-12-19 | T01 | 提交并推送分支 `work/t01-audit`（两个提交：工具与证据 `14025bc`，审计与状态 `436460f`）；远端 SHA 与本地核对一致 | PASS | `436460f7dacdbbe1b5f90a3fbaa9f0e07d7eecf1`；其后只有记录推送结果的提交 |
| 2026-12-19 | T01（G0 反馈） | 用户试玩 2026-12-18 构建后报告"路面渲染一直在闪"。用已有录屏逐帧量化复现：镜头静止时路面区域逐帧差异 4.4–11.7（其余画面 0.0）；全场冻结时 0.00。根因：素材路面板的顶面与地形路基面同在 y = 0，两层面共面 | PASS（定位） | `evidence/T01/flicker/README.md`、`static/`、`static_after/`、`result_panel_frozen/`；新增 `tools/frame_flicker.py` |
| 2026-12-19 | T01（G0 反馈） | 两个回归测试先在未修复的代码上跑红（板下间隙 0.000 m；镜头微移 0.4 mm 后 8.60% 像素变化），修复后转绿（0.040 m / 0.013 m；0.04%）。修复：显示用的地形网格在路面板下压低，碰撞网格不变 | PASS | `evidence/tests/red_road_flicker_no_fix.xml`、`playmode-16.xml`；`DECISIONS.md` D-019 |
| 2026-12-19 | T01（G0 反馈） | 重新构建、全量回归、浏览器冒烟、重新录屏、闪烁指标复测（1.33 → 0.05） | PASS：EditMode 12/12；PlayMode 19 通过 + 1 Ignored；冒烟 19/19 | `editmode-13.xml`、`playmode-16.xml`、`evidence/web_smoke/2026-12-19_l01/`、`evidence/logs/build_web_20261219-005651.json`、`evidence/T01/recording.json` |
| 2026-12-27 | T01（G0 反馈） | 提交并推送路面闪烁的修复（修复、构建、测试和文档在 2026-12-19 完成，提交在 2026-12-27）：新构建 ZIP 与哈希、文档同步到新构建 | PASS | `release/RescueWorks_web_0.1.0_2026-12-19.zip`（SHA-256 `021a0692…a594`）；推送结果见 `PROJECT_STATUS.md` |
| 2026-12-27 | G0 | 用户确认 S0 通过（"可以"），附条件：物理层面的问题稍微调整后继续下一阶段。合并到 `main` 仍等用户授权；S1 在新分支 `work/s1-core-physics` 上做 | PASS（用户确认） | 用户消息 2026-12-27；`PROJECT_STATUS.md` |
| 2026-12-26 | T03 | 回归测试先在未修改的代码上跑红：到额定拉力后又被收走 2.292 m（D-PHYS-1）、按住 E 到结算 2 星（D-BAL-1）、滑轮组重试后钢缆被断开（D-BAL-2）；松索不牵引的测试通过，留作回归 | PASS（红，符合预期） | `evidence/tests/red_winch_no_fix.xml` |
| 2026-12-26 | T03 | 绞盘：绳在额定拉力上且绳路不再变短时卷筒停转；卡住 0.35 s 报过载、持续 4 s 松开钢缆，倒计时内松开 E 则保留；车四轮入安全区后不再收绳；绳长 42 m；失焦 / 暂停释放全部输入；`WinchState` 状态机；设计种子值映射（每帧最多 4 个物理步、松绳卷速 1.5 m/s、入区保持 2 s、静止阈值 0.35 m/s） | PASS | `evidence/T03/README.md`、`evidence/tests/playmode-17.xml` |
| 2026-12-26 | T03 | 20 轮布线 → 牵引 → 清空 / 重试保留 / 删除 / 过载保护，每轮后无残留的钢缆、渲染器、刚体、关节；张力日志（每 0.1 s）；出生点直拉的过载时序 | PASS（PlayMode 25 项：24 通过 + 1 忽略 D-SHADOW-1） | `evidence/T03/tension/`、`evidence/T03/reference_solutions_2026-12-26.txt` |
| 2026-12-26 / 12-31 | T03（浏览器，随 T05） | 过载保护、入区停拉、重试保留钢缆在 Web 构建上复核：按住 E 到底与到位后松开 E 都是 3 星（各 3 次）；6 次救援后重试，钢缆保留、张力 0；出生点直拉在按 E 后 30.9 s 过载断开，HUD 有倒计时 | PASS | `evidence/web_smoke/2026-12-31_s1/summary.json`（第 26–47 项）、`evidence/T03/README.md` |
| 2026-12-26 | T02 | 驾驶：15° 坡道停车 / 坡起（加驱动扭矩曲线）、平地起步 / 刹车 / 倒车实测、慢车与高速急转不翻、60 / 144 / 165 Hz 一致性（输入斜坡 + 真实播放循环）；翻车判定与提示、重试回出生点；传送后防倾杆不再用旧接触（D-PHYS-2，先红后绿 10.54 → 0.00 rad/s） | PASS（PlayMode 33 项：32 通过 + 1 忽略 D-SHADOW-1） | `evidence/T02/README.md`、`evidence/tests/playmode-18.xml`、`evidence/tests/red_teleport_kick_no_fix.xml` |
| 2026-12-26 | T02 | 输入配置 `ControlMap`（一张表管按键、屏幕按钮、HUD 键名；去掉 Tab、不占浏览器按键；失焦 / 暂停释放输入）；镜头平滑 0.18 s；树冠遮挡时隐藏（D-CAM-1，Editor）；遥测加朝向、绞盘状态、遮挡数和工程模式的可点目标坐标 | PASS（EditMode 16/16，其中 `Controls_*` 4 项；`Camera_HidesATreeThatStandsBetweenItAndTheTruck`） | `evidence/tests/editmode-19.xml`、`evidence/T02/README.md` |
| 2026-12-26 / 12-31 | T02（浏览器，随 T05） | 驾驶在 Web 构建上：W / S / R 的冒烟检查；录屏里 15.6 s 连续驾驶的遥测（车高 ±0.01 m、无超出车速的跳变、53–67 fps）。手感要靠人试玩、触屏没有设备：如实记为未测 | PASS（自动检查部分）；手感、触屏 NOT_RUN | `evidence/web_smoke/2026-12-31_s1/summary.json`（第 2–4 项）、`evidence/T05/recording.json`、`evidence/T02/README.md` |
| 2026-12-26 | T04 | 坡道板成为可摆放的工程组件：工具键 5、预览（Valid / Invalid）、合法性（预算 2、坡度 ≤ 10°、净空 2.4 m、不与另一块板重叠）、右键转 15°、撤销 / 删除工具 / 清空器材后无残留；预览与点击同一个判断，8 个屏幕点位逐一核对；钢缆从板上绕过；两块板并排卡车开上去升高 0.36 m | PASS（PlayMode `BuildTests` 3 项） | `evidence/T04/README.md`、`evidence/tests/playmode-19.xml` |
| 2026-12-26 | T04 | 直拉 vs 改向在同一辆车上对照：卡车出发位置离缺口 3.7 m 对 14.0 m；钢缆 1 段对 2 段（滑轮处折转 90.6°）；拉卡车的方向相差 93°（横着朝路外 vs 沿路）；两种都 3 星 | PASS（T04-01） | `evidence/T04/direct_vs_pulley.json` |
| 2026-12-26 | T04 | Editor 侧：板占地按自身朝向比较（不按包围盒）、净空盒、坡道板预制体的凸包碰撞体与尺寸；工具键 5 | PASS（EditMode 20/20，其中 `ConstructionTests` 4 项） | `evidence/tests/editmode-20.xml` |
| 2026-12-26 / 12-31 | T04（浏览器，随 T05） | 真实鼠标放板、右键转 15°、三种被拒情形（预览与点击一致）、第三块被拒、撤销与删除工具；录屏里有预览与放下的画面（D-TEST-1 关闭） | PASS | `evidence/web_smoke/2026-12-31_s1/summary.json`（第 7–24 项）、`evidence/T05/recording_stills/07_ramp_preview.jpg`、`08_ramp_laid.jpg` |
| 2026-12-26 | T05 | Web 构建：`release/RescueWorks_web_0.1.0_2026-12-26.zip`（SHA-256 `6a0cdd63…0f62`，5 个文件 10,719,758 B；构建 55.8 s，0 错误 0 警告；源码 `e900c06`，构建之后 `Assets/` 没有改动） | PASS | `evidence/logs/build_web_20261226-211430.json`、`release/RescueWorks_web_0.1.0_2026-12-26.zip.sha256` |
| 2026-12-26 / 12-31 | T05 | 浏览器冒烟从 19 项扩到 52 项：真实鼠标布线与放板；两条解法各 3 次救援（按住 E 到底 2 次、到位后松开 1 次），每次之后重试；连续 10 次重试；过载保护；907×510 与 1920×510；加载、传输、帧率、控制台 | PASS 52/52（2026-12-26 三轮、2026-12-31 用最终版工具再一轮，全部通过） | `evidence/web_smoke/2026-12-31_s1/`（`summary.json`、33 张截图） |
| 2026-12-31 | T05 | 真实的任务失败与重试 10 次（新场景 `--scenario failures`）：自动驾驱从出生点开下碎石坡道、冲下平台边缘，10 次都由坠落导致任务失败（`TruckFell` 8 次、`TargetFell` 2 次），每次按 R 后两辆车回到出生点、任务恢复进行 | PASS 24/24（驾驱共 14 次，其中 4 次没冲下去，重置后再开） | `evidence/web_smoke/2026-12-31_l01_failures/` |
| 2026-12-26 | T05 | 录屏 123.9 s（1280×720，30 fps）：冷启动、驾驶、真实失败（`TruckFell`）与重试、鼠标布线、坡道板预览与放置、两次 3 星救援与结算面板 | PASS（摘要里 11 项分析检查全部为真） | `evidence/T05/recording.json`、`recording_stills/`（16 张）；MP4 在工程目录之外 |
| 2026-12-26 | T05 | 复核证据文件时改正测试工具自己的三处错误：冒烟里"到位后松开 E"的两遍其实没有松键（判定改按游戏的到位信号，没松键就判失败，D-029）；录屏摘要的星级读错了字段；驾驶检查的文案与测量窗口不符。改正后整轮重跑 | PASS（改正后重跑） | `DECISIONS.md` D-029、`evidence/T05/README.md` |
| 2026-12-31 | T05 | 填写阶段包验收表 14 项（T02-01 … T05-03） | PASS（开发方自检；G1 等用户独立验收） | `evidence/T05/acceptance_S1.csv` |
| 2026-12-31 | T05 | 提交并推送分支 `work/s1-core-physics`（T03 `2cd2fc1`、T02 `5c3c9fd`、T04 `e900c06`、T05 `b268afa9`）；远端 SHA 与本地核对一致 | PASS | `b268afa9d18d1b71ac41f2f0124e42b27f3169cc`；其后只有记录推送结果的提交 |
| 2027-01-01 | G1 | 用户确认 S1 通过（"可以吧"），附反馈：参考解法里车拉上来后从锚点上开过去，不符合物理；能改就改，然后继续下一阶段。合并到 `main` 仍等用户授权 | PASS（用户确认） | 用户消息 2027-01-01；`PROJECT_STATUS.md` |
| 2027-01-01 | T05（G1 反馈） | 查明：摆下的锚点 / 滑轮没有碰撞体（工具预制体沿用 P0 的 `NoCollider` 导入设置），车辆直接穿过；参考解法的锚点还下在被拖车的车道正中。回归测试先在未修改的代码上跑红：卡车以 10.06 m/s 碾过锚点、驶出 25.16 m | PASS（红，符合预期） | `evidence/tests/red_gear_not_solid.xml`、`DECISIONS.md` D-033 |
| 2027-01-01 | T05（G1 反馈） | 器材实心：放置时给锚点加底板盒 + 到吊环眼的立柱盒、给滑轮加滑轮盒，预览不加，清掉即消失；参考解法的锚点移到安全区外侧的路肩 (−4.0, 0, 0)，绳长 42 → 46 m，第 4 条提示和冒烟取点名同步。修复后卡车车头最多挤进立柱 0.04 m 就停住（车身立正），被 12.0 kN 拉拽的车保险杠停在立柱前、4 s 后过载断开；两条解法仍 3 星（直拉 22.8 s，改向 22.7 s；滑轮处折转 100.2°，两个方案拉车的方向相差 102.6°） | PASS | `Gear_IsSolidToVehicles_AndTheReferencePulleyStandsClearOfTheTowedCar`、`ToolBoxes_MatchTheKitAndTheModels`（`editmode-21.xml`、`playmode-20.xml`）；D-033、D-034 |
| 2027-01-01 | T05（G1 反馈） | 处理反馈时顺带发现并修掉两个缺陷：① 车入区、绞盘停转后自由滑行 6.4 m，从安全区另一头滑出去（旧解法能过只是因为车压在自己的滑轮上被钢缆拉住）→ 四轮入区即驻车制动（220 N·m/轮），滑行 0.33 m 停住；② 重试后车轮保留约 260 rpm 转速，车以 0.5 m/s 自己走下台地、任务再次失败（重录时发现）→ 传送时车轮在转才落定 0.12 s（6000 N·m 制动 + 暂去轮胎抓地）。两个回归测试都先红后绿 | PASS | D-035、D-036；`evidence/tests/red_reset_car_rolls_off.xml`；`Mission_AfterAFallAndRetryTheCarStaysOnItsBench`（`playmode-20.xml`） |
| 2027-01-01 | T05（G1 反馈） | 全量测试（最终源码）：EditMode 21/21；PlayMode 38 项 = 37 通过 + 1 忽略（D-SHADOW-1）。出生点直拉测试的"卡住"判定改成忽略 0.05 s 以内的张力毛刺（绞盘自己的堵转计时本来就能扛过这种毛刺；原做法在一次毛刺后把间隔量成 0.06 s），轨迹与修复前相同（30.2 s 断开） | PASS | `evidence/tests/editmode-21.xml`、`playmode-20.xml`；D-036 |
| 2027-01-01 | T05（G1 反馈） | 重新构建：`release/RescueWorks_web_0.1.0_20270101.zip`（SHA-256 `c84e9795…47ce`，ZIP 10,631,859 B，解压后 5 个文件 10,716,958 B；53.7 s，0 错误；报告计的 3 条警告都是 Unity 自带 TextMeshPro 的 IL2CPP 提示）；ZIP 与 `release/web/` 逐文件 SHA-256 相同 | PASS | `evidence/logs/build_web_20270101-112639.json`、`release/RescueWorks_web_0.1.0_20270101.zip.sha256` |
| 2027-01-01 | T05（G1 反馈） | 浏览器冒烟 52/52：真实鼠标在路肩上放锚点；六次救援收绳 21.9 s（直拉）/ 21.8 s（锚点 + 滑轮）、都是 3 星；连续 10 次重试最慢 0.50 ms；过载保护按 E 后 30.8 s 断开；0 WebGL 错误、0 严重消息 | PASS 52/52 | `evidence/web_smoke/2027-01-01_g1/`（33 张截图） |
| 2027-01-01 | T05（G1 反馈） | 真实的失败与重试 10 次：第一轮 22/24——旧转向方式（对着坡道顶上的一个点转）让 17 次驾驶里 8 次搁在坡道边上或碎石坡上，第 7 个循环 4 次都没冲下去；把右转改成按朝向保持（D-037）后第二轮 24/24，10 次全部一次成功（TargetFell 8、TruckFell 2），每次重试后车停在原地 | PASS 24/24（第二轮；第一轮 22/24 留在工程目录外） | `evidence/web_smoke/2027-01-01_l01_failures/`；`tools/web_smoke.py`、`tools/web_record.py` |
| 2027-01-01 | T05（G1 反馈） | 重新录屏 121.0 s（1280×720，30 fps）。第一版录屏暴露了缺陷 D-RESET-2（失败 → R 之后车 6.6 s 再次掉下台地，之后布的线一无所获）；修复后的第二版：冷启动、驾驶、真实失败（`TargetFell`）与重试、鼠标布线、坡道板、两次 3 星救援，11 项分析检查全部为真 | PASS | `evidence/T05/recording.json`、`recording_stills/`（16 张）；MP4 在工程目录之外，SHA-256 `3d11c224…fa3dd` |
| 2027-01-01 | T05（G1 反馈） | 文档同步：`DECISIONS.md` D-033…D-037、`CHANGELOG.md`、`PROJECT_STATUS.md`、本文件、`docs/TEST_PLAN.md`、`evidence/T05/README.md`、`acceptance_S1.csv`、`evidence/T03`/`T04` README 的更新注记、`release/README.md`、`README.md`、`docs/PERFORMANCE_REPORT.md`、`CURRENT_STATE_AUDIT.md` | PASS | 各文件 |
| 2027-01-01 | T05（G1 反馈） | 提交并推送分支 `work/s1-core-physics`（`fe86b3baafbc3ed32ad5ae3bb0a1a5493b13c26a`，89 个文件：修复、测试、工具、新构建的证据和文档）；远端 SHA 与本地核对一致 | PASS | 第一次推送被代理以 HTTP 408 断开（上传约 5 分钟），加大 `http.postBuffer` 重试一次成功；核对命令与结果见 `PROJECT_STATUS.md` 的推送记录 |
| — | T06–T23 | 未开始。T17、T18 的部分内容在 P0 已有实现与证据，建议跳过实现但仍须验收（`CURRENT_STATE_AUDIT.md` §9） | NOT_STARTED | — |
