# 市场研究 — Rescue Works: Build, Drive & Recover

检索日期 **2026-12-05**（CrazyGames 从美国数据中心节点抓取；Steam 为美国区匿名会话 USD 价格）。原始记录：`docs/research/market_raw.md`。
口径说明：CrazyGames 列表页只有**累计**游玩数和赞数（赞 = upvotes，不是净分，也不是星级），游戏页才有 10 分制评分；**这些数字都不是当前流量、留存或收入**。没有试玩任何游戏。

## 1. CrazyGames 生态观察（事实）

**Hot 榜（15 款，页面自称反映最近 24 小时）**
- 分类构成：Clicker 3、Action 3、Simulation 2、Beauty 2、Arcade 2、Puzzle 1、Adventure 1。**没有一款属于 Driving 分类**；最接近的是 Indian Bike Driving 3D（归在 Action）和 Rusty Roadtrip（归在 Adventure），均为 2026 年 CrazyGames Originals。
- 累计游玩 6,684 – 1,188,821；赞 141 – 11,136。

**Driving 分类（共 336 款）前列**：Traffic Rider（7380 万）、Racing Limits（1.23 亿）、PolyTrack（4915 万）、Sky Riders（4821 万）、Rally Racer Dirt（5327 万）、Drift Hunters（3454 万）。全部是竞速/漂移/警车追逐类，没有工程或救援题材。

**Truck 标签（36 款）首屏**：15 款 + 移动 10 款全部是卡车驾驶/停车/运输模拟器（Truck Simulator: European Roads 590 万、Russian Car Driver ZIL 130 1113 万等）。**首屏没有任何拖车、救援、绞盘游戏。**（第 2–3 页为客户端渲染，无法读取。）

**Simulation 分类（530 款）前列**：以 tycoon / idle / 农场 / 商店为主；唯一“操作重型设备”的是 Dig A Hole（551 赞 / 2.9 万）。

**Physics 标签（466 款）前列**：Ragdoll Archers、Smash Karts、Slice Master 等布娃娃/体育/休闲物理。唯一“搭建后测试”类是 **Build A Plane**（Simulation，2026，Unity 6，仅桌面，12,316 赞 / 70.9 万，评分 9.1）。

**目录规模（平台自报 gamesCount）**：Driving 336、Simulation 530、Puzzle 669、Action 794；标签 Truck 36、Physics 466、Car 444、3D 1713、Building 234。

**平台技术面**：Unity 6 WebGL（Build & Drive、Truck Simulator: European Roads、Build A Plane）、Unity 2022（City Constructor）、Godot（Tidebound Salvage）、原生 HTML5 都在 CrazyGames 线上运行，Unity WebGL 路线可行。

## 2. 需求信号（事实 → 谨慎解读）

事实：
- 2026 年新上线且评分较高的“机械/工程 + 物理”浏览器游戏：Tidebound Salvage 9.2（2,148 票）、Offroad Delivery 9.1（1,239）、Build A Plane 9.1（13,542）、Mechacraft.io 9.1（9,908）、Ridgebound 9.2（4,219）；拖车题材街机 Tow N Go 9.4（19,124）。
- 相邻题材在 2026 年集中出现：Working Load（11 月）、Tidebound Salvage（10–11 月）、Offroad Delivery（10–11 月），以及 2027 年 Steam 预告的 Hold My Winch!。
- itch.io 上 “winch” 标签的 HTML5 游戏为 0，“towing” 为 2。

解读（推断，非测量）：平台受众对“操作机器 + 真实物理反馈”接受度高（评分 9.1–9.4），而 Driving/Truck 榜单被竞速和运输模拟占满，**陆地车辆救援 + 布线牵引**是一个没人占的细分。评分高不等于留存好或收入高；投票基数多在千级，样本小。

## 3. 名称查重

| 来源 | 结果 |
|---|---|
| Steam 搜索页 + 商店搜索 API | 未发现名为 “Rescue Works” / “RescueWorks” 的游戏；API 模糊匹配仅返回 DreamWorks Trolls Remix Rescue |
| itch.io 搜索 | 无同名 |
| CrazyGames / Poki（slug 探测） | `rescue-works`、`rescueworks` 均 404（站内搜索不可用） |
| Apple App Store（美区，API）/ Google Play（美区） | 前两页结果均无同名 |
| 网页搜索 | 未发现同名游戏 |

需要注意的相邻使用：
- **“RescueWorks” 是国际救援委员会（IRC）的生计项目名称**（rescue.org/topic/rescueworks，已核实）。与游戏类别不同，但单词连写形式在网页搜索中与该组织强关联。
- **Stormworks: Build and Rescue**（Steam，2020，$24.99，Very Positive 42,345）命名模式（“…works: Build and Rescue”）与题材都相近。
- **商标数据库未查**（USPTO、WIPO 均需交互式会话）。**在正式启用名称前必须由人工核查商标。**

## 4. 定价参考（Steam，USD 标价）

| 作品 | 发行 | 标价 | 页面显示评价摘要 | Demo |
|---|---|---|---|---|
| RoadCraft | 2025 | $39.99 | Mostly Positive (7,047 英文) 71% | 有 |
| SnowRunner | 2021 | $29.99 | Very Positive (19,833) 89% | 无 |
| Teardown | 2022 | $29.99 | Overwhelmingly Positive (77,478) 95% | 无 |
| Poly Bridge 3 | 2023 | $19.99 | Overwhelmingly Positive (1,515) 96% | 无 |
| The Enjenir | 2023 | $14.99 | Very Positive (697) 91% | 有 |
| GearBlocks | 2023 | $14.99 | Very Positive (785) 90% | 无 |
| MineMogul | 2025 | $14.99 | Overwhelmingly Positive (3,552) 96% | 有 |
| Nuclear Design Bureau | 2026 | $9.99 | Very Positive (535) 80% | 无 |
| Groundwork Simulator | 2026 | $24.99 | Mostly Positive (1,402) 79% | 无 |

对 US$9.99–14.99 假设的含义：这个区间与 2023–2026 年有数百到数千评价的独立物理/工程沙盒标价一致（多数在 $14.99 或以上）。数据**不能说明**一个未经测试的新 IP 在该细分能卖多少，也没有愿望单、转化率或收入数据。Steam 版计划见 `docs/STEAM_RELEASE_PLAN.md`。

## 5. 内部目标（不是平台规则，也不是预测）

与总指令一致，以下仅为项目目标，需用真实数据检验：活跃平均游玩 15–20 分钟、D1 15–20%、访问到至少 1 分钟有效游玩 85% 以上、CTR 争取同类 Basic Launch 前 20%。目前**没有任何真实玩家数据**；P0 阶段只有自动化测试结果。

## 6. 未验证 / 风险

- 未试玩任何竞品，未观看预告片；画面质量未评估。
- CrazyGames 站内搜索与列表第 2 页起不可读；Poki 未系统检索；Epic、主机商店未查。
- 玩家是否觉得“布线救援”好玩，只有等到 P1 的外部试玩才能回答。
- 商标可用性未知；名称可能需要调整（例如避免与 IRC 的 RescueWorks 及 Stormworks 混淆）。
- 需求信号集中在 2026 年末，说明题材正在被验证，也意味着**窗口有限**。
