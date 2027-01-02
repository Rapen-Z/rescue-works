# 性能报告 — Rescue Works（P0 / V0.1）

**构建版本**：`release/web`，2026-12-19 当前构建（`evidence/logs/build_web_20261219-005651.json`；打包为 `release/RescueWorks_web_0.1.0_2026-12-19.zip`，SHA-256 见 `PROJECT_STATUS.md`），Unity 6000.3.30f1 / URP 17.3.0 / IL2CPP。它和 2026-12-18 构建的区别只有路面闪烁的修复（D-RENDER-1）：显示用的地形网格在路面板下压低了几厘米，三角形数和渲染路径不变。
**测试环境**：headless Chrome 158.0.8127.108（`--headless=new`，独立临时 profile），macOS arm64，Apple M6（`WEBGL_debug_renderer_info` 实测字符串），devicePixelRatio 1，1280×720 与 907×510 / 1920×1080。
**原始证据**：`evidence/web_smoke/2026-12-19_l01/summary.json`、`evidence/logs/web_requests_2026-12-19.jsonl`、`evidence/web_probe/gl_programs_2026-12-12.json`（渲染管线负载逐帧计数测于 2026-12-12 的构建；其后只改了玩法与 HUD 代码，场景和渲染路径未动）。

以下所有数字都是真实测量值；未测项在文末单独列出，不得当作结论引用。

> **2026-12-26 构建的更新（S1，2026-12-31 记）**：下文各节的表格是 2026-12-19 构建的数字。S1 构建的同一组实测（`evidence/web_smoke/2026-12-31_s1/summary.json`，2026-12-31，同样的本机 Chrome 158 / Apple M6 / localhost）：传输 **10,716,031 B（10.7 MB）/ 4 个请求**，构建总输出 **10,719,758 B / 5 个文件**（比上一版多约 16 KB 的代码）；`load` 事件 97 ms，Unity 就绪 517 ms，`[Platform] gameplayStart` 431 ms（同一构建四轮冒烟 345 / 360 / 384 / 431 ms）；帧率：驾驶 56–63，六次救援 56–67，rAF 采样 907×510 59.9 fps（最大帧间隔 19 ms）、1920×510 59.6 fps（20 ms）；控制台 WebGL 错误 0、严重消息 0；JS 堆 used / total 18,980,241 / 23,217,289 B（冒烟结束时）。渲染管线的逐帧计数**没有重测**（场景与渲染路径没有改动；T02 之后镜头被树冠挡住时会把那棵树隐藏）。真实 CDN、10 Mbps、低端设备的未测项不变。

> **2027-01-01 构建的更新（G1 反馈之后，2027-01-01 记）**：同一组实测（`evidence/web_smoke/2027-01-01_g1/summary.json`、`evidence/web_smoke/2027-01-01_l01_failures/summary.json`、`evidence/T05/recording.json`，同样的本机 Chrome 158 / Apple M6 / localhost）：传输 **10,713,231 B（10.7 MB）/ 4 个请求**（wasm 5,761,884、data 4,854,651、framework 69,174、loader 27,522 B），构建总输出 **10,716,958 B / 5 个文件**（比 12-26 少 2,800 B）；`load` 事件 69 ms，Unity 就绪 440 ms，`[Platform] gameplayStart` **361 ms**（失败场景 335 ms、录屏 342 ms）；帧率：六次救援 53–67，录屏里路上驾驶 53–67，rAF 采样 907×510 59.7 fps（最大帧间隔 21 ms）、1920×510 59.9 fps（20 ms）；控制台 430 条记录，WebGL 错误 0、严重消息 0；JS 堆 used / total 18,984,677 / 22,819,413 B（冒烟结束时）。渲染管线的逐帧计数**没有重测**（场景与渲染路径没有改动）。未测项不变。

> **2027-01-01 最终构建的更新（S2 / T06，2027-01-01 记）**：同一组实测（`evidence/web_smoke/2027-01-01_t06/summary.json`、`evidence/web_smoke/2027-01-01_t06_failures/summary.json`、`evidence/T06/art/after/web/summary.json` 及两轮复测，同样的本机 Chrome 158 / Apple M6 / localhost）：传输 **11,435,286 B（11.4 MB）/ 4 个请求**（wasm 5,772,715、data 5,565,275、framework 68,874、loader 27,222 B），构建总输出 **11,439,013 B / 5 个文件**（比 G1 反馈的构建多 722,055 B：S2 的模型与图标、雾的着色器变体 552 KB）；`load` 事件 53 ms，Unity 就绪 426 ms，`[Platform] gameplayStart` **353 ms**（三轮同镜头采样 352–364 ms）；帧率：六次救援 53–67，驾驶 56，rAF 采样 907×510 59.7 fps（最大帧间隔 21 ms）、1920×510 59.7 fps（20 ms）；**7 个固定镜头的 1920×1080 rAF 采样**（`tools/web_art_shots.py`，每轮 6 s 驻留里取 3.5 s）：T06 之前（构建 A）2 个样本 59.7 fps / 最差 21 ms；最终构建 3 轮 6 个样本 59.7–59.9 fps / 最差 20–22 ms——软阴影、4×MSAA、雾和两台新车辆没有让最差帧变长；控制台 WebGL 错误 0、严重消息 0；JS 堆 used / total 20,124,412 / 24,138,808 B（冒烟结束时）。渲染管线的逐帧计数**没有重测**。未测项不变。

## 1. 下载体积（CrazyGames 硬指标）

| 指标 | 实测 | 平台要求 | 结论 |
|---|---|---|---|
| 初始下载（Brotli 传输字节合计） | **10,699,445 B（10.2 MB）/ 4 个请求** | ≤ 50 MB（Basic，无 SDK） | 通过，余量约 4.7× |
| 构建总输出（含 index.html） | **10,703,172 B / 5 个文件** | 总包 ≤ 250 MB，≤ 1500 文件 | 通过 |
| 移动首页资格线 ≤ 20 MB | 10.2 MB 在线内 | （移动端未宣称支持） | 仅记录，不作为结论 |

逐文件（传输 = Brotli 字节，解码 = 浏览器解压后）：

| 文件 | 传输 | 解码后 | 下载耗时（本机） |
|---|---|---|---|
| `*.loader.js` | 27,522 B | 27,222 B | 3 ms |
| `*.framework.js.br` | 69,174 B | 338,666 B | 2 ms |
| `*.wasm.br` | 5,764,341 B | 24,458,636 B | 119 ms |
| `*.data.br` | 4,838,408 B | 10,994,673 B | 87 ms |

压缩格式 Brotli（平台唯一接受的两种之一）；文件名按内容哈希（`nameFilesAsHashes`）+ `dataCaching`。

## 2. 加载时间

| 阶段 | 实测（本机 localhost） |
|---|---|
| `load` 事件 | 55 ms |
| Unity 就绪（加载覆盖层消失） | **413 ms** |
| `[Platform] gameplayStart` | 340 ms |

**限制**：这是 localhost（0 网络延迟）+ 高配 Mac 的数字。总指令要求的"10 Mbps / 100 ms RTT 冷启动 ≤ 10 s"**未测**。按 10.7 MB 估算，10 Mbps 理论下载约 9 s，但缓存/解压/编译的叠加没有实测，正式结论以真实测量为准。部署到真实 CDN 后必须重测（CrazyGames 的 ≤ 20 s 可玩是硬指标）。

## 3. 帧率与渲染负载

| 场景 | 实测 |
|---|---|
| 驾驶（W 油门） | 56–67 fps（同一天两次运行；加载后第一秒遥测报出的帧率偏高，没有计入） |
| 绞盘牵引（三次：17.7 s / 25.8 s / 15.0 s） | 56–63 fps |
| rAF 采样 907×510 | 59.85 fps（180 帧 / 3008 ms，最大帧间隔 19 ms） |
| rAF 采样 1920×1080 | 59.83 fps（180 帧 / 3009 ms，最大帧间隔 19 ms） |
| 控制台 WebGL 错误 | **0**；未捕获异常 / 严重报错 **0**（仅有 6 条 Unity 已知无害提示 + `getInternalformatParameter` 探针） |

渲染管线负载（headless Chrome 下用 `tools/web_gl_dump.py` + `tools/web_probe/probe.js` 对 GL 调用逐帧计数，多次采样，每次 494–617 帧）：

| 指标 | 实测 |
|---|---|
| draw calls | 约 **216 / 帧**（107,941 / 499 帧） |
| 三角形 | 约 **58,000 / 帧**（29.1M / 499；地形网格 18,880 tris） |
| 阴影 pass | 主光阴影图 1024×1024 DEPTH_COMPONENT16，每帧约 87 次投射物绘制（GL 程序 #0），casters 关闭颜色写入、开启 polygonOffset |
| 主相机颜色目标 | 1024×576 R11F_G11F_B10F（HDR；1280×720 × renderScale 0.8）+ DEPTH32F_STENCIL8 深度；Mobile 档 MSAA 1 |
| 后处理 | Neutral Tonemapping + Bloom + Vignette（全局 Volume） |
| 质量档 | WebGL 默认 **Mobile**（`m_PerPlatformDefaultQuality: WebGL: 0`）：阴影 1 cascade、1024²、无附加光阴影、renderScale 0.8、MSAA 1 |

P50/P95 帧时间**未测**（只测了平均 fps 和最大帧间隔）。若后续在低配设备上掉帧，优先顺序：Bloom → renderScale 0.8 → 阴影分辨率 → 绘制调用合批。

## 4. 内存

| 指标 | 实测 | 说明 |
|---|---|---|
| JS 堆 used / total | 18,472,424 / 21,042,260 B | `performance.memory`，仅 JS 堆（一次约 3 分钟的会话结束时） |
| **wasm 线性内存** | **未测** | Unity 堆（initialMemory 64 MB / maximum 768 MB 已配置）不在 `performance.memory` 里；4 GB Chromebook 的真实约束正是这一项，须用 `WebAssembly.Memory` 或 Unity `FMOD.WebGL` 式探针在真实设备上补测 |

## 5. 与内部预算对照（总指令 §4，非平台规则）

| 内部预算 | 实测 | 状态 |
|---|---|---|
| 初始下载 ≤ 15 MB | 10.2 MB | 通过 |
| 网页总包 ≤ 100 MB | 10.7 MB | 通过 |
| 文件尽量 < 800 | 5 | 通过 |
| 指定网络冷启动 ≤ 10 s | 未测（仅本机 0.41 s） | 未测 |
| 普通桌面 60 FPS | 56–67 fps（M6） | 通过（单机型） |
| 低配稳定 30 FPS | 未测（无低配设备） | 未测 |

## 6. 已明确的性能风险与控制手段

1. **阴影（2027-01-01 更新）**：D-SHADOW-1 结案——阴影一直在渲染，是测试读错了像素（D-039）。T06 起 Web 质量档打开软阴影和 4×MSAA（D-040），本机 1920×1080 的最差帧间隔 21 → 20–22 ms；低端 GPU 上的代价未测。Mobile 档仍是 1 cascade / 1024² / 50 m。
2. **地形是运行时生成的 18,880 三角网格**，每关一次性构建（实测 44–83 ms，构建在加载期，不影响帧率）。2026-12-19 起显示网格和碰撞网格分开生成（D-RENDER-1 的修复），多生成一次网格；构建耗时没有重测，Unity 就绪时间 413 ms，与之前相当。
3. **物理固定 50 Hz**，与刷新率解耦（CrazyGames T10）；求解器迭代 12/6 已按稳定性需要设定，车辆 2 台 + 绳约束 ≤ 8 段，物理成本有上界。
4. **绘制调用 ~216/帧**：19 个 GLB 预制件 + 地形 + 绳渲染。URP SRP Batcher 已开启。V0.2 车辆/关卡增多后需要合批/LOD，预算内不需要现在处理。
5. **后处理**：Neutral Tonemapping + ColorAdjustments（曝光 +0.12 / 对比 +6 / 饱和 +8）+ Vignette 0.26 + Bloom（强度 0.18 / 阈值 1.1 / 散射 0.55），Mobile 档同样启用。**各后处理项的单独耗时未测**；若 Chromebook 实测不达标，按 Bloom → Vignette → renderScale 的顺序削减。

## 7. 未测清单（不得宣称兼容）

- 4 GB RAM Chromebook 实机（CrazyGames T7 硬指标，当前阶段无设备）。
- Safari / Firefox / Edge（Chrome 已测，158；Edge 未装）。
- 10 Mbps / 100 ms 网络剖面的冷启动。
- 真实 CrazyGames CDN 的 `Content-Type` / `Content-Encoding` 行为（本地 `tools/serve_web.py` 已复刻 Brotli 头）。
- wasm 堆峰值内存。
- 移动端触屏（触屏 UI 已实现但未在真机验证）。
- 长时间会话（内存泄漏 / GC 波动只观察了约 5 分钟的会话）。
