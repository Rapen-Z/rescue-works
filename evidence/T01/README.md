# evidence/T01 — 恢复现状并建立缺陷清单（S0）

全部证据对应同一个被测对象：标签 `t00-baseline`（`ffcef990f7a241f404855e6f1d1c297d772ec5d4`）的源码和由它构建的 `release/RescueWorks_web_0.1.0_2026-12-18.zip`（SHA-256 `b625270c49b4989e416e8de3d8c008189bcdb449bddebb9672c4cf8abe2ecb8c`）。T01 没有改动 `unity/` 下的任何文件。结论写在仓库根目录的 `CURRENT_STATE_AUDIT.md`。

| 文件 | 内容 | 怎么产生的 |
|---|---|---|
| `acceptance_S0.csv` | 阶段包 `qa/acceptance.csv` 的 5 个验收项，逐项填写 | 开发方自检；G0 独立验收待用户送审 |
| `web_smoke/summary.json` | 本轮重新运行的浏览器冒烟，19 / 19，含每次检查的读数、计时与资源传输量 | `python3 -I tools/web_smoke.py "http://127.0.0.1:8765/?autotest=1" --out …`（Chrome 158，headless，2026-12-18 23:47 本机时间） |
| `web_smoke/console.jsonl` | 同一次运行的页面控制台 | 同上 |
| （不入库）`web_smoke/chrome_stderr.log` | 同一次运行的 Chrome 进程日志 | 同上。被 `.gitignore` 的 `*.log` 规则忽略，只留在本地；其中的主目录路径和临时目录路径已替换为 `~` 和 `<tmp>` |
| `recording.json` | 录屏的元数据：时间点、结果、静帧清单、视频哈希 | 见下 |
| `recording_stills/*.jpg` | 从录屏取的 11 张静帧 | 同上 |
| `model_comparison.json` | V0.1 套件与工程内模型的对比 | `python3 -I tools/kit_vs_project.py . --out evidence/T01/model_comparison.json` |
| `competitor_recheck_2026-12-19.json` | 本轮读取的竞品页面与官方规则页面的记录 | 页面读取；没有试玩 |

## 录屏

- 逐帧抓取：`python3 -I tools/web_record.py "http://127.0.0.1:8765/?autotest=1" --out <take_dir>`（`Page.startScreencast`，1280×720，4,368 帧 / 72.78 s）。
- 编码：`/Applications/Blender.app/Contents/MacOS/Blender -b --python tools/encode_recording.py -- <take_dir> <out.mp4> --fps 30`。
- 成品 `l01_gameplay_2026-12-18.mp4`（2,184 帧，72.80 s，34,706,817 B，SHA-256 `c4e53807cdcb3be2df9eb763382a65c11cf4d33b37131715718fd60acc226618`）和原始帧序列**不在 Git 里**，保存在工程目录之外（位置见 `recording.json` 的 `video.file`）。
- 录屏里的布线用的是自检键 F8 / F9（走玩家点击背后的同一套方法），不是鼠标操作；驾驶、绞盘、重试是真实按键事件。

## 没有保存在这里的

本轮冒烟运行自己生成的 12 张截图没有保留（同一个构建的截图已在 `evidence/web_smoke/2026-12-18_l01/`，共 12 张）。本轮每一次检查的结果、读数和控制台输出都在 `web_smoke/` 里。
