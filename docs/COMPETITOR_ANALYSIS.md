# 竞品分析 — Rescue Works: Build, Drive & Recover

检索日期 **2026-12-05**。原始记录（逐条来源、URL、原话引用）见 `docs/research/market_raw.md`。
标注约定：**PRIMARY** = 当天直接抓取官方页面；**SECONDARY** = 搜索摘要/第三方文章，不作事实使用。
**所有玩法描述来自商店/列表文字，没有试玩任何一款游戏，也没有看过预告片。**

## 1. 总开发指令点名的竞品（存在性已逐一核实）

### 1.1 浏览器平台（全部在 CrazyGames）

| 游戏 | 评分/10 | 票数* | 上线 (CG) | 平台/视角 | 技术 | 核心循环（页面文字） | 与本项目差异 |
|---|---|---|---|---|---|---|---|
| City Constructor | 8.2 | 25,402 | 2026-03-12 | 桌面+移动，**2D** | Unity 2022 | 操作挖掘机/吊车/卡车解物理谜题、运货、施工任务 | 2D 侧视机械解谜，无驾驶救援、无绞盘布线 |
| Offroad Delivery | 9.1 | 1,239 | 2026-11-21 | 仅桌面，3D | HTML5 | 泥地/涉水送货；绞盘（按住 E 拉向“前方树”）+ 拖车键自动复位 | 绞盘是一键自救，无锚点/滑轮布置；目标是送货不是救援 |
| Build & Drive | 8.8 | 10,688 | 2026-08-19 | 桌面+移动，3D | Unity 6 | 网格拼装车辆后跑障碍赛道 | “Build”指拼车本身；无锚点、缆绳、救援 |
| Construct a Bridge | 7.9 | 18,114 | 2018-10-15 | 桌面+移动，2D | HTML5 | 在固定节点间画杆件让卡车过桥（10 关） | “anchor points”是固定画线节点，不是可布置锚点 |
| Mechacraft.io | 9.1 | 9,908 | 2026-06-08 | 桌面+移动，3D | 外链 iframe | 模块化拼装车辆，沙盒物理驾驶 | 自由拼装沙盒，无救援目标、无绞盘 |
| Tidebound Salvage | 9.2 | 2,148 | 2026-11-10 | 桌面+移动，3D | Godot | 拖船打捞：发射/收/放缆，管理缆绳张力，接单，升级绞盘 | **最接近的同类**：打捞经营+缆绳张力手感相似，但在水上、单船、无可布置锚点/滑轮、无陆地驾驶 |

\* 票数 = 页面显示的 upvotes + downvotes 之和（本表计算）。CrazyGames 无文字评论，只有 10 分制评分和赞/踩数；**评分不是留存也不是收入**。

要点：
- 六款全部免费、`hasIap: false`。
- 六款中没有任何一款有“玩家自行布置锚点/滑轮 + 可控绞盘缆绳 + 驾驶救援车”的组合。
- Unity 6 WebGL 与 Godot Web 构建当前都在 CrazyGames 正常上线（Build & Drive、Truck Simulator: European Roads 为 Unity 6；Tidebound Salvage 为 Godot）。

### 1.2 Steam 参照作

| 作品 | 发行 | 价格 (USD) | 页面显示的英文评价摘要 | 近 30 天 | Demo | 标签（前 6） |
|---|---|---|---|---|---|---|
| RoadCraft | 2025-05-20 | $39.99 | Mostly Positive (7,047) — 71% | 305 条中 75% | 有 | Simulation, Building, Driving, Physics, Online Co-Op, Adventure |
| SnowRunner | 2021-05-17 | $29.99 | Very Positive (19,833) — 89% | 1,067 条中 94% | 无 | Simulation, Automobile Sim, Multiplayer, Driving, Adventure, Exploration |
| Teardown | 2022-04-21 | $29.99 | Overwhelmingly Positive (77,478) — 95% | 1,340 条中 96% | 无 | Destruction, Physics, Sandbox, Voxel, Multiplayer, Heist |
| Poly Bridge 3 | 2023-05-30 | $19.99 | Overwhelmingly Positive (1,515) — 96% | 32 条中 90% | 无 | Simulation, Puzzle, Building, Physics, 3D, Cartoon |

说明：匿名商店页只显示**英文**评价摘要；全语言总数未能获取（JSON 接口返回 302）。

**差评痛点（每款仅取“最有帮助差评”第一页 9 条的样本，不是统计）及对本项目的启示**

| 作品 | 样本中的痛点（括号内为“有帮助”数） | 设计启示 |
|---|---|---|
| RoadCraft | 任务线性重复、控制被简化（973）；铺路导致存档损坏、菜单一键无确认删档（270/210）；重型机械只能与环境很小一部分互动（346）；开局引导差（167）；轮盘外设不支持（257） | 每关必须有实质不同的解法而非重复；存档/重置要稳健且有确认；可互动物体要“看起来能拉就能拉”；前 15 秒内给出可执行的第一步 |
| SnowRunner | DLC 过多且强车拆出卖（859/153）；世界空旷、跑图数小时只得到一句感谢（123）；无手动挡、轮盘支持差（126） | 网页版不做内容付费墙；任务短（1–4 分钟）且回报即时；Steam 版保留手柄/轮盘评估 |
| Teardown | 几乎全是被收购后的季票/DLC 定价与 EULA 变更，非玩法问题 | 定价与内容承诺要透明；Steam 版无广告、不做强制购买漏斗 |
| Poly Bridge 3 | 跳跃关缺乏可改进的反馈，只能反复微调（4）；自由度低，“本质是解谜”（18）；预算宽松、比前作简单（34） | 张力仪表 + 可视化受力必须让玩家看懂“为什么失败”；工具预算收紧；**可移动锚点被玩家列为优点**（3），正是本项目的核心卖点 |

## 2. 相近机制作品（2024–2026，按接近程度排序）

“接近程度”是对照“布置锚点/滑轮 + 带真实缆绳的绞盘 + 驾驶救援车救出被困车辆”这一概念做出的评估。

| # | 作品 | 年份 | 平台 / 链接 | 一句话 | 接近程度 |
|---|---|---|---|---|---|
| 1 | **Working Load: Tactical Dispatch** | 2026 | itch.io（浏览器，Three.js，**俯视**）— https://backplane-studios.itch.io/working-load-tactical-dispatch | 重型救援调度模拟：在树/护栏/地锚间布线、2:1 吊环滑轮组、收放绞盘、工作载荷上限，经营拖车公司 | **机制上非常接近**；但俯视视角、“开发中”、发布 17 天、无评分 |
| 2 | Tidebound Salvage | 2026 | CrazyGames（Godot，3D）— https://www.crazygames.com/game/tidebound-salvage | 拖船打捞，缆绳张力，救援合同，升级 | 绞盘手感与经营循环接近；水上、无布线 |
| 3 | Hold My Winch! | 2027（未发售） | Steam — https://store.steampowered.com/app/4116630/ | 合作生存：前后绞盘、把车从山上救回来 | 驾驶+绞盘自救接近；页面未提可布置锚点；未发售 |
| 4 | Offroad Delivery | 2026 | CrazyGames（HTML5，3D） | 越野送货；一键绞盘 + 自动拖车 | 中 |
| 5 | Winch It! | 无日期 | 自站 — https://planet221b.com/games/winch-it/ | 休闲“拉缆物理”：操作绞盘钩物体拉过障碍 | 中；无驾驶/救援 |
| 6 | Ridgebound | 2026 | CrazyGames（HTML5，3D）— 评分 9.2，4,219 票 | 开放世界越野，陷车时把绞盘挂到树/岩石 | 中低；收集探索 |
| 7 | Winching Simulator | Game Jam | 自站（Unity WebGL）— https://tristedw.ca/winching-simulator/ | “12 小时做出的越野救援” | 题材接近，深度为零 |
| 8 | WINCH IT OUT | 2024 | Steam（2D）— $0.99（原价 $4.99），Positive (13) | 硬核 2D 驾驶平台跳跃，绞盘是技能之一 | 低–中 |

另有参考价值：**Build A Plane**（CrazyGames，Simulation，2026，Unity 6，仅桌面，评分 9.1 / 13,542 票）—CrazyGames 上最接近“物理工程沙盒”的产品；**Tow N Go**（CrazyGames，Arcade，评分 9.4 / 19,124 票）—一键拖车街机，说明“拖车”题材在平台有受众。
**Stormworks: Build and Rescue**（Steam，2020，$24.99，Very Positive 42,345）—命名模式（“…works: Build and Rescue”）与题材相近的成熟作品。

**排除的虚假线索**：搜索工具曾给出“Snatch Block by Yager”（`yager.de/snatch-block/`），核实为 HTTP 404、itch.io 无此标题，属于搜索摘要编造，**不是真实竞品**。

## 3. 结论：市场空位与差异化机制

**事实**：没有找到任何一款游戏同时具备“3D 第三人称驾驶 + 玩家布置锚点与滑轮 + 仿真绞盘缆绳 + 救援其他车辆”。机制最接近的 Working Load 是俯视视角且在 itch.io 开发中；表现最接近的 Tidebound Salvage / Offroad Delivery / Ridgebound 都没有布线。各平台该细分都很稀薄：itch.io HTML5 “winch” 标签 0 款、“towing” 2 款；CrazyGames Truck 标签首屏约 20 款里没有救援游戏。

**可验证的差异化机制（每条都有对应的自动化测试）**

| # | 机制 | 为什么竞品没有 | 如何验证 |
|---|---|---|---|
| D1 | **绳路即受力**：缆绳真实压在岩石/护栏上，张力沿折线传递，滑轮按矢量合成改变牵引方向 | 竞品的绞盘是“一键挂到前方树”，绳是直线，不参与场景几何 | `Cable_RidesOverObstaclesAndPullsAlongTheBentPath`、`Pulley_RedirectsThePull` |
| D2 | **停车位置是谜题的一部分**：绞盘在车尾，护栏缺口决定可行绳路；同一关至少两条实质不同的布线解法 | 竞品车辆停哪里不影响结果 | `L01_ReferenceSolutions_CompleteTheRescue`（两条解法必须都通关）、`L01_LazyPullFromSpawn_DoesNotComplete`（无视护栏的直线不行） |
| D3 | **整车入区才结算 + 额定拉力/过载**：车必须完整回到安全区并静止；绞盘有张力上限，过载有提示 | 竞品以“送到点/自动复位”结算 | `Mission_RescueCountsOnlyInsideTheSafeZone`、`Winch_TensionIsClampedAndPullsTheTruck` |
| D4 | **绞盘反力真实施加于卡车**：反力按张力实测（23,978 N，方向指向锚点）；驻车时车轮锁死（引擎静滞规律 E3/E4）使卡车成为稳定锚点（位移 ≤ 0.02 m），停车位置因此成为纯粹的驾驶/布置决策 | 多数竞品的绞盘对自身车辆无反力（一键挂前方树/自动复位） | `Winch_TensionIsClampedAndPullsTheTruck`（断言反力大小与方向、驻车位移） |

**重合风险与对策**：Working Load 证明了“布线救援”有人在做，但它选择俯视 2D 与硬核调度。本项目若在 P1 试玩中发现核心谜题与之高度重合，按总指令**优先调整核心谜题**（强化 D2 的车辆驾驶与场景约束、D3 的救援判定），而不是换皮。

## 4. 未验证 / 局限

- 没有试玩任何竞品，玩法均来自页面文字；“2D/3D/俯视”等表现形态来自平台标签和引擎标注，**画面质量完全未评估**。
- CrazyGames 站内搜索是客户端渲染，无法检索；只能靠网页搜索 + 猜测 slug。Truck 标签第 2–3 页无服务端内容，“Truck 标签里没有救援游戏”仅覆盖首屏。
- CrazyGames 没有文字评论，**无法获得浏览器竞品的差评主题**；只有赞/踩数（本文件里的差评占比为推算值）。
- Steam 痛点来自每款 9 条差评样本，带“有帮助”数供判断权重，不是统计结论。
- Poki、Epic、主机商店、非美区移动商店未查。
- 商标数据库**未查**（USPTO/WIPO 需要交互式会话）。

## 5. 复核记录

### 2026-12-19（任务 T01）

只读页面，没有试玩。机器可读记录：`evidence/T01/competitor_recheck_2026-12-19.json`。

| 游戏 | 本轮 | 变化（对比 2026-12-05） |
|---|---|---|
| [Tidebound Salvage](https://www.crazygames.com/game/tidebound-salvage) | 在线；9.1；3,383 票；Godot；桌面 + 移动 + 平板 | 9.2 → 9.1；票数 2,148 → 3,383 |
| [Offroad Delivery](https://www.crazygames.com/game/offroad-delivery-uqn) | 在线；9.1；1,661 票；HTML5；仅桌面 | 票数 1,239 → 1,661 |
| [City Constructor](https://www.crazygames.com/game/city-constructor) | 在线；8.5；Unity 2022；2D | 8.2 → 8.5 |
| [Build & Drive](https://www.crazygames.com/game/build-drive-jnh) | 在线；9.0；Unity 6 | 8.8 → 9.0 |
| [Construct a Bridge](https://www.crazygames.com/game/construct-a-bridge) | 在线；7.9；18,193 票 | 票数 18,114 → 18,193 |
| Mechacraft.io、Ridgebound、Steam 参照作、Winching Simulator、Winch It、Deadbolt Salvage | **未复核** | 沿用 2026-12-05 记录 |
| [Truck 标签页](https://www.crazygames.com/t/truck) | 首屏 14 款，没有 winch / rescue / tow / cable / crane | 无变化 |
| Hold My Winch!（Steam） | 搜索结果显示 2027 年发售 | 未变 |
| Working Load: Tactical Dispatch（itch.io） | 仍在开发中 | 未变 |

注意：CrazyGames 页面现在标注评分"based on last 6 months"，与 12 月 5 日的数值不完全可比。

**结论不变**：读过的浏览器游戏里，没有一款同时具备"玩家布置锚点 / 滑轮 + 可控绞盘钢缆 + 驾驶救援车"。§3 的差异化机制 D1–D4 保持不变。
