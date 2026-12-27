# evidence/T01 — 恢复现状并建立缺陷清单（S0）

T01 的证据对应两个构建，都以标签 `t00-baseline`（`ffcef990f7a241f404855e6f1d1c297d772ec5d4`）为起点：

- **2026-12-18 的构建**（`RescueWorks_web_0.1.0_2026-12-18.zip`，SHA-256 `b625270c49b4989e416e8de3d8c008189bcdb449bddebb9672c4cf8abe2ecb8c`）：审计当时的现状。用户试玩时发现路面逐帧闪烁（D-RENDER-1）。
- **2026-12-19 的构建**（`RescueWorks_web_0.1.0_2026-12-19.zip`，SHA-256 `021a0692a83d6f6710f74ad9fd8db0a0ca1b6e705eedc1a35dcde960be72a594`）：修复 D-RENDER-1 之后的当前构建。除 `TerrainBuilder` / `LevelBuilder` 里这一处改动和两个回归测试外，源码与基线相同。

结论写在仓库根目录的 `CURRENT_STATE_AUDIT.md`。

| 文件 | 对应构建 | 内容 | 怎么产生的 |
|---|---|---|---|
| `acceptance_S0.csv` | 两者 | 阶段包 `qa/acceptance.csv` 的 5 个验收项，逐项填写 | 开发方自检；G0 独立验收待用户 |
| `web_smoke/summary.json`、`console.jsonl` | 2026-12-18 | T01 当时的浏览器冒烟，19 / 19 | `python3 -I tools/web_smoke.py "http://127.0.0.1:8765/?autotest=1" --out …`（Chrome 158，headless，2026-12-18 23:47 本机时间）。当前构建的冒烟在 `evidence/web_smoke/2026-12-19_l01/` |
| （不入库）`web_smoke/chrome_stderr.log` | 2026-12-18 | 同一次运行的 Chrome 进程日志 | 被 `.gitignore` 的 `*.log` 规则忽略，只留在本地；路径已替换为 `~` 和 `<tmp>` |
| `recording.json`、`recording_stills/*.jpg` | 2026-12-19 | 当前构建的录屏元数据和 11 张静帧 | 见下 |
| `flicker/` | 两者 | D-RENDER-1 的量化复现、修复前后的对比、修复说明 | `tools/frame_flicker.py`（Blender 里运行），说明见 `flicker/README.md` |
| `model_comparison.json` | 两者 | V0.1 套件与工程内模型的对比（19 / 19 一致；修复没有动模型） | `python3 -I tools/kit_vs_project.py . --out evidence/T01/model_comparison.json` |
| `competitor_recheck_2026-12-19.json` | — | 本轮读取的竞品页面与官方规则页面的记录 | 页面读取；没有试玩 |
| `iterations/recording_2026-12-18_before_road_fix/` | 2026-12-18 | 修复前的录屏元数据和静帧（路面闪烁的那一版） | 同录屏流程 |

## 录屏（当前构建）

- 逐帧抓取：`python3 -I tools/web_record.py "http://127.0.0.1:8765/?autotest=1" --out <take_dir>`（`Page.startScreencast`，1280×720，4,375 帧 / 72.9 s，60 fps）。
- 编码：`/Applications/Blender.app/Contents/MacOS/Blender -b --python tools/encode_recording.py -- <take_dir> <out.mp4> --fps 30`。
- 摘要与静帧：`python3 -I tools/recording_summary.py <take_dir> <out.mp4> --out evidence/T01/recording.json --stills evidence/T01/recording_stills --build <zip> --build-sha256 <hash>`。
- 成品 `l01_gameplay_2026-12-19.mp4`（2,187 帧，72.90 s，28,513,216 B，SHA-256 `385be418837860529a7414a7073e954a01e06fa45d2ee8da9833485174540a50`）和原始帧序列**不在 Git 里**，保存在工程目录之外（位置见 `recording.json` 的 `video.file`）。
- 录屏里的布线用的是自检键 F8 / F9（走玩家点击背后的同一套方法），不是鼠标操作；驾驶、绞盘、重试是真实按键事件。

## 没有保存在这里的

2026-12-18 那次冒烟自己生成的 12 张截图没有保留（同一个构建的截图在 `evidence/web_smoke/2026-12-18_l01/`，共 12 张）。每一次检查的结果、读数和控制台输出都在 `web_smoke/` 里。
