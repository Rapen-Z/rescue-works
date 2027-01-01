# release — 可提交的构建输出

本目录只放**可运行的构建**及其说明；源资产在 `art_source/` 与 `unity/RescueWorks/Assets/`，证据在 `evidence/`。构建不进 Git（`.gitignore`），以 ZIP + SHA-256 单独交付。

## web/ — S1 核心物理与首关 + G1 反馈（0.1.0，2027-01-01 构建）

- Unity 6000.3.30f1 / URP 17.3.0 / IL2CPP（High stripping，OptimizeSize）/ Brotli / WASM2023；5 个文件，10,716,958 B（ZIP 10,631,859 B）。
- 构建报告（含逐文件字节数与全部构建设置）：`evidence/logs/build_web_20270101-112639.json`。
- 首关 L01「Cliff Edge Rescue」：驾驶、建造（钢缆 / 锚点 / 滑轮 / 坡道板 / 删除）、绞盘（堵转、过载保护）、结算、星级、重试。S1 的物理改动都在这个构建里：坡上起步的扭矩曲线、传送后的防倾杆修正、绞盘状态机（堵转 → 警告 → 断开、入区停拉、绳长 46 m）。G1 反馈（2027-01-01）之后另有：摆下的锚点和滑轮对车辆是实心的；参考解法的锚点在路肩上；被困车四轮进安全区后驻车制动；重试后车轮落定。操作见根目录 `README.md`。
- **状态**：**G1 已由用户确认（2027-01-01）**；这个构建是处理反馈之后的，开发方自检通过，用户还没有试玩它。**未公开部署、未提交 CrazyGames 或任何商店**；未接入 CrazyGames SDK（计划 P5）。

### 本地运行

```sh
python3 -I tools/serve_web.py release/web --port 8765
# 打开 http://127.0.0.1:8765/    （自检模式加 ?autotest=1：每秒打印遥测，F8/F9 套用脚本化解法）
```

文件以 `.br` 形式存储，必须由会发送 `Content-Encoding: br` 的服务器托管（CrazyGames 的托管环境即如此）；`python -m http.server` 或直接打开 `index.html` 都无法启动。`tools/serve_web.py` 复刻了这一条件。

### 重新构建

```sh
tools/unity_headless.sh build-web -executeMethod RescueWorks.Editor.BuildCommands.BuildWebRelease
```

输出会整体替换 `release/web/`（文件名按内容哈希），并新写一份构建报告。构建后必须重跑 `tools/web_smoke.py`（见 `docs/TEST_PLAN.md` §1.3）。

### 打包

```sh
# index.html at the root of the archive, next to Build/
(cd release/web && zip -r ../RescueWorks_web_0.1.0_$(date +%Y%m%d).zip . -x '*.DS_Store')
shasum -a 256 release/RescueWorks_web_0.1.0_$(date +%Y%m%d).zip | tee release/RescueWorks_web_0.1.0_$(date +%Y%m%d).zip.sha256
```

ZIP 本身不入库（`.gitignore` 的 `release/*.zip`）；`.sha256` 记录入库。当前交付：`RescueWorks_web_0.1.0_20270101.zip`（SHA-256 见同名 `.sha256` 与 `PROJECT_STATUS.md`；源码 = `work/s1-core-physics` 上处理 G1 反馈的提交，构建之后 `Assets/` 没有改动）。2026-12-26 的 ZIP 是用户在 G1 验收的 S1 构建，2026-12-19 的 ZIP 是 G0 验收的 S0 构建，2026-12-18 的 ZIP 是修复路面闪烁（D-RENDER-1）之前的基线构建，都只作对照保留。

### 已知限制（随构建一起交付的说明）

- 实时投射阴影在本机不可见（D-SHADOW-1，`PROJECT_STATUS.md`）。
- 2026-12-18 构建里路面逐帧闪烁（D-RENDER-1），2026-12-19 起已修复（`evidence/T01/flicker/`）。
- 一块坡道板（1.5 m）比卡车轮距（1.98 m）窄，要让卡车开上去得左右各放一块（每关正好两块）；触屏上没有办法转坡道板（只有鼠标右键）。
- 路肩太陡，卡车开不下去；把车开下崖唯一的路是碎石坡道。
- 摆下的锚点、滑轮和坡道板现在挡车：开着车撞上去会停下（这是 G1 反馈要的）；参考解法 2 的锚点在路肩上，别把锚点下在被困车要经过的路上。
- 被困车四轮进安全区后会自己停住（驻车制动），不再向前滑。
- 只在 Chrome 158 / Apple M6 上验证（localhost）；4 GB Chromebook、Edge/Safari/Firefox、触屏、真实 CDN 均未测。
- 无音频（P2 计划）。
