# release — 可提交的构建输出

本目录只放**可运行的构建**及其说明；源资产在 `art_source/` 与 `unity/RescueWorks/Assets/`，证据在 `evidence/`。构建不进 Git（`.gitignore`），以 ZIP + SHA-256 单独交付。

## web/ — P0 / V0.1（0.1.0）

- Unity 6000.3.30f1 / URP 17.3.0 / IL2CPP（High stripping，OptimizeSize）/ Brotli / WASM2023；5 个文件，约 10.7 MB。
- 构建报告（含逐文件字节数与全部构建设置）：`evidence/logs/build_web_20261219-*.json` 中最新的一份。
- 首关 L01「Cliff Edge Rescue」：驾驶、建造（钢缆/锚点/滑轮/删除）、绞盘、结算、重试。操作见根目录 `README.md`。
- **状态**：仅供本地与平台预览工具验证。**未公开部署、未提交 CrazyGames 或任何商店**；未接入 CrazyGames SDK（计划 P5）。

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

ZIP 本身不入库（`.gitignore` 的 `release/*.zip`）；`.sha256` 记录入库。当前交付：`RescueWorks_web_0.1.0_2026-12-19.zip`（哈希见同名 `.sha256` 与 `PROJECT_STATUS.md`）。2026-12-18 的 ZIP 是修复路面闪烁（D-RENDER-1）之前的基线构建，只作对照保留。

### 已知限制（随构建一起交付的说明）

- 实时投射阴影在本机不可见（D-SHADOW-1，`PROJECT_STATUS.md`）。
- 2026-12-18 构建里路面逐帧闪烁（D-RENDER-1），2026-12-19 的构建已修复（`evidence/T01/flicker/`）。
- 只在 Chrome 158 / Apple M6 上验证；4 GB Chromebook、Edge/Safari/Firefox、触屏、真实 CDN 均未测。
- 无音频（P2 计划）。
