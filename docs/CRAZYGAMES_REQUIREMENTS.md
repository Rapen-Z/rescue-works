# CrazyGames requirements — matrix for Rescue Works

Retrieved **2026-12-05** from the official documentation (22 CrazyGames pages + 6 Steam pages). Raw notes with verbatim quotes: `docs/research/crazygames_requirements_raw.md`. Key numbers were re-checked by hand on the official pages on the same day (technical page, SDK intro, optimization tips).

Three classes are used throughout, as the master brief asks:

- **[M]** Mandatory for the launch tier named — failing it gets the game rejected or disabled.
- **[R]** Recommended by CrazyGames — affects conversion, retention or review outcome, not a pass/fail rule.
- **[I]** Internal project target set by this team — not a platform rule.

Status column: **Pass** = verified by a test or measurement recorded in this repo (see the evidence column). **Fail** = verified not met. **Open** = not yet measured or not yet applicable at the current stage.

## 1. Launch tiers

| Tier | What it is | SDK | Monetization |
|---|---|---|---|
| **Basic Launch** | Soft launch to a limited audience, 7–21 days, ends after at least 7 days **and** 500 plays | Optional | Disabled; no revenue share |
| **Full Launch** | Global release after Basic Launch KPIs are met | Required | Ads via the SDK, revenue share |

A game must satisfy the Basic requirements first; Full requirements are additional. Rescue Works targets **Basic Launch first** (stage P4); Full Launch is stage P5.

## 2. Technical

| ID | Rule | Class | Source | Rescue Works status / evidence |
|---|---|---|---|---|
| T1 | Initial download size ≤ **50 MB** (≤ 20 MB for mobile-homepage eligibility) | M (Basic) | /requirements/technical/ | **Pass** — measured on the real Brotli build: 10,701,393 B transfer over 4 requests (`evidence/web_smoke/2026-12-18_l01/summary.json`, build log 10,705,120 B / 5 files) |
| T2 | Total file size ≤ **250 MB**, file count ≤ **1500** | M (Basic) | /requirements/technical/ | **Pass** — 10,705,120 B / 5 files (`evidence/logs/build_web_20261218-194957.json`) |
| T3 | **Without the SDK the total package must be ≤ 50 MB** (20 MB mobile). With the SDK the initial size is measured up to the first `Gameplay start` event | M (Basic) | /requirements/technical/ | **Pass** — no SDK in P0, whole build 10.7 MB ≤ 50 MB; mobile line noted but mobile not claimed |
| T4 | Only **Brotli or Gzip** builds run on CrazyGames; uncompressed/development builds do not | M | /sdk/intro/ | Pass — release build uses Brotli (`webGLCompressionFormat`), see build log |
| T5 | Relative paths only | M | /requirements/technical/ | Pass — Unity default loader, no absolute URLs (checked in browser test) |
| T6 | Works on **Chrome and Edge**; a game that runs poorly on Safari is disabled there; Firefox/Safari recommended | M (Chrome/Edge) | /requirements/technical/, /faq/ | **Pass (Chrome only)** — headless Chrome 158: 19/19 smoke checks, 0 WebGL errors, 0 exceptions. **Edge: untested** (not installed). Safari/Firefox: untested |
| T7 | Must run smoothly on a **4 GB Chromebook**; otherwise disabled on Chromium OS | M | /requirements/technical/ | **Untested** — no 4 GB device available in P0; wasm-heap memory not yet measured (only JS heap). Reported as untested, not passed |
| T8 | Landscape on desktop; mouse and keyboard (touch only if mobile is supported) | M | /requirements/technical/ | Pass by design (landscape, keyboard + mouse); touch controls exist but mobile is not claimed |
| T9 | Externally hosted content must reach gameplay in ≤ 20 s | M (if used) | /requirements/technical/ | n/a — nothing hosted externally |
| T10 | Physics consistent across refresh rates (144/165 Hz) | M | /requirements/gameplay/ | Pass — fixed 50 Hz physics step (`m_FixedTimestep 0.02`), controller logic in FixedUpdate |
| T11 | Load quickly, no errors or crashes | M | /requirements/gameplay/ | **Pass (local)** — 0 rejected draws / 0 uncaught exceptions / 0 serious console messages in the smoke run; only Unity's known benign shader notices. Crash-freeness over long sessions untested |
| T12 | English localization (other languages must be accurate; fall back to English) | M | /requirements/gameplay/ | Pass — UI is English-only |
| T13 | Text legible at devicePixelRatio 1 on iframes from **907×510** to 1920×1080 (mobile 800×450) | M | /requirements/gameplay/ | **Pass with a note** — canvas fills both iframe sizes, screenshots captured (`evidence/web_smoke/2026-12-18_l01/08_gameplay_907x510.png`, `09_…1080.png`); the top-left hint text reads small at 907×510 → polish item D-HUD-1, not a blocker. Only these two sizes plus 1280×720 were tested; the other iframe sizes the official page lists (e.g. 1216×684, 1077×606, 821×462, 1366×768, 1536×864, 1080×607, mobile 800×450) are **untested** |
| T14 | No in-game fullscreen button (platform provides fullscreen) | M | /requirements/gameplay/ | Pass — no such button exists |
| T15 | No cross-promotion; app-store links never in-game | M | /requirements/gameplay/ | Pass — none |
| T16 | **PEGI 12** compliant; audience 13+ | M | /requirements/gameplay/, /requirements/intro/ | Pass by design — vehicle rescue, no people, no blood |
| T17 | Originality of name, assets and content | M | /requirements/gameplay/ | Pass for assets (all generated for this project). Name check: see MARKET_RESEARCH.md — **trademark not checked** |
| T18 | If the SDK is integrated in Basic Launch: `Gameplay start` must fire; the game must still run with ads disabled | M (if SDK) | /requirements/technical/, /requirements/ads/ | n/a in P0 (no SDK). `PlatformAdapter` already logs start/stop from real state |

### Unity-specific recommendations [R] (from /resources/optimization-tips/, /resources/issues/)

| Advice | Applied? |
|---|---|
| Brotli over Gzip | Yes |
| Avoid "Shorter Build Time" code optimisation | Partially — `PlayerSettings.SetIl2CppCodeGeneration(..., OptimizeSize)` is set; the separate LTO code-optimisation option is not exposed under a public API name in 6000.3 and was left at default (reported honestly in the build log's `settings` list) |
| .NET Standard API level | Yes |
| Exception support "Explicitly thrown exceptions only"; never "Full with stacktrace" | Yes |
| WebAssembly 2023, data caching, name files as hashes | Yes |
| Splash screen and Unity logo off (Unity 6) | Yes |
| Remove unused packages | Yes — kept only URP, uGUI (TextMeshPro), Test Framework; removed Input System, Visual Scripting, Timeline, NavMesh, Collaborate, IDE packages |
| Disable post-processing in the pipeline if unused | Not applied — post-processing is used (tonemap, bloom, vignette) |
| Addressables / StreamingAssets for later content | Not in P0 (single level); planned for P2+ |
| Mac + URP: disable Depth Priming Mode | Yes — both renderer assets have `m_DepthPrimingMode: 0` |
| Delay cursor locking until the user has interacted | n/a — no pointer lock |
| `index.html` is ignored for Unity submissions | Noted — no HTML template changes are relied on |

## 3. Quality guidelines [R]

Onboarding inside gameplay, skippable, visual rather than textual; clear goals; consistent controls; consistent art style; audio levels consistent; buttons not sized or delayed to push ads.

**Restricted keys (the page lists exactly two):** Escape closes fullscreen; Ctrl/Cmd+W closes the tab. Prefer bindings that adapt to keyboard layout (AZERTY users have ZQSD).

Rescue Works: control scheme is WASD/arrows + Space, **B** build mode, **E/Q** winch, **R** retry, **Z** undo, **P** pause. Escape only cancels the current build step and is never required — **P** is the pause key (checked in `InputRouter`). Arrow keys are offered alongside WASD for non-QWERTY layouts.

## 4. Full Launch requirements (stage P5) [M when in Full Launch]

| Rule | Note for Rescue Works |
|---|---|
| SDK required; `CrazySDK.Init` in a separate loading scene, not in `[RuntimeInitializeOnLoadMethod]` | Needs a dedicated first scene at P5 |
| `gameplayStart` / `gameplayStop` from real state: on start, resume, revive, next level; on every break — **not on focus change** | Current `GameBootstrap` pauses on focus loss and reports a stop; the adapter must learn to distinguish "break" from "focus loss" before P5 |
| New users land in gameplay immediately, at most 1 click | Already true: the scene opens on the level |
| `muteAudio` setting | Handled automatically for Unity submissions |
| Data module for saves (1 MB limit, writes debounced), "Progress Save" toggle at submission; rely on it alone once used | Save system is planned for P2 |
| Guest play, no external login | Yes |
| `loadingStart/Stop` | Not supported in the Unity SDK — not needed |
| `happytime()`, `ReportGameCompletedPercentage` | Optional; candidate on mission complete |
| Ads only through the SDK: midgame ads at logical breaks (never on navigation buttons), game paused and muted during an ad, UI blocked until `adFinished`/`adError`; ≤ 1 midgame ad per 3 min enforced by the SDK; rewarded ads optional with an alternative; no popups; ad-blockers can play | Design constraint for the P5 monetisation pass |

## 5. Submission material [M]

- 3 covers: **16:9 1920×1080, 2:3 800×1200, 1:1 800×800**, consistent visuals, no borders, no text except the game title, no icons/store logos, no copyrighted or blurry visuals.
- Preview video: **15–20 s**, ≤ 50 MB, **1080p landscape and 1080p portrait both mandatory**, no sound, no black bars/logo transitions, no cursor, no promotional text, starts on the static cover.
- Metadata: description and controls.
- Developer Portal **Preview tool** runs the game as on CrazyGames and checks requirements.
- Cover A/B testing: Full Launch only, one experiment at a time, 2 per month, 14 days max.
- Payout minimum €100; billing onboarding before submitting.
- Not stated on the pages read: cover image file format/size cap, video codec. To be confirmed in the Developer Portal when submitting.

## 6. Basic Launch metrics — targets, not thresholds [R]

Basic Launch is scored on four metrics (CTR added for games starting on/after 2026-11-23). The page says these are "a compass, not a final grade" and publishes **no pass/fail numbers**.

| Metric | What the page calls successful | Platform figure for driving games (/resources/monetizing-driving/) |
|---|---|---|
| Average play time | 10+ minutes | 8.7 minutes |
| Day-1 retention | 10–15 % | 5.7 % |
| Conversion (visits → play of ≥ 1 min) | 80 %+, load under 10 s, build under 20 MB | — |
| CTR | Top 20 % of Basic Launch games in the category | — |

Rescue Works has **no platform data yet**. Nothing in this repo may be read as a result on these metrics.

## 7. Steam (for the paid PC edition)

- Steam Direct fee **US$100 per product**, not refundable, recoupable once the product reaches US$1,000 adjusted gross revenue.
- 21-day wait after paying; "coming soon" page for at least two weeks; store review 1–5 days.
- "Applications with advertising-based business models" may not be published — the ad-supported web build cannot ship unchanged.
- Content survey has a Generative AI section: Pre-Generated AI content shipped with the game must be described; Live-Generated content also needs its guardrails described.
- Not found on the public pages read: the revenue-share percentage (defined in the signed agreement).

## 8. Could not verify

- Numeric Basic Launch pass thresholds (none published).
- Cover image file format and size cap; preview video container/codec.
- Network profile used for loading-time QA (only the ≤ 20 s figure for externally hosted files).
- WebGL context-loss, SharedArrayBuffer/web worker, cookie and CORS rules.
- A recommended Unity version (only per-feature minimums).
- Not read: CrazyGames Developer Terms PDF, SDK changelog, multiplayer and banner-specific SDK pages.

## 9. How this repo checks the mandatory items

| Check | Where |
|---|---|
| Package size and file count of the real Brotli build | `BuildCommands.BuildWeb` writes `evidence/logs/build_web_<timestamp>.json` |
| Build starts in a browser over HTTP with the exact `Content-Encoding` CrazyGames uses, console clean | `tools/serve_web.py` + browser smoke test, screenshots in `evidence/web_smoke/` |
| Physics at a fixed step, retry latency, two real solutions | `Assets/RescueWorks/Tests/PlayMode/GameplayTests.cs`, results in `evidence/tests/` |
| Text legible at 907×510 and 1920×1080, DPR 1 | browser smoke test at both iframe sizes |

## 10. 中文摘要（详见上方英文矩阵与 docs/research/crazygames_requirements_raw.md 原始引用）

规则复核：本页的官方条目于 2026-12-05 取自官方文档并在当天人工复核关键数字，实测值更新到 2026-12-18 的最终构建。用户的续开发手册（`游戏规划/RescueWorks_Continuation_Plan/06_PLATFORM_REQUIREMENTS.md`）于 2026-12-15 另行核对过官方规则（体积上限、压缩格式、iframe 尺寸清单、Basic Launch 口径），未发现与本页冲突之处；T01 将按手册逐条再核一遍，提交当天以官方原文为准。

**已通过（有测量证据）**：初始下载 10.2 MB（≤50 MB）、总包 10.7 MB/5 文件（≤250 MB/1500 文件）、无 SDK 总包线、Brotli、相对路径、Chrome 158 冒烟 19/19 无报错、固定 50 Hz 物理（144/165 Hz 一致性）、英文 UI、无全屏按钮、无外链/无交叉推广、PEGI 12 内容定位、资产原创。907×510 与 1920×1080 布局通过（提示字号偏小记打磨项）。

**未测（不得宣称）**：4 GB Chromebook 实机、Edge/Safari/Firefox、真实 CDN 托管、长会话稳定性、移动端触屏真机。

**P0 不适用**：SDK 相关条目（T18、Full Launch 表）——P0 无 SDK，`PlatformAdapter` 已按真实状态打点，P5 接入。

**内部目标（非平台规则）**：平均游玩 15–20 分钟、D1 15–20%、访问→≥1 分钟游玩 85%+、CTR 争取同类前 20%——目前**没有任何平台数据**，全部为待测目标。

## 11. 2026-12-19 复核（任务 T01）

**读了**：`requirements/intro`、`/technical`、`/gameplay`、`/quality`、`/game-covers`、`/ads`、`/resources/basic-launch-metrics`、`/resources/getting-to-the-first-frame`、`/resources/unity-custom-build`、`/sdk/intro`、`/faq`。**没有重读**：`data-dictionary`、`artwork-experiments`、`unity-addressables-guide`、Steam 两个页面。机器可读记录在 `evidence/T01/competitor_recheck_2026-12-19.json`。

**没有变化**：首包 ≤ 50 MB、总包 ≤ 250 MB / ≤ 1500 文件、无 SDK 总包 ≤ 50 MB、外部托管 ≤ 20 s、最小 iframe 907×510、Basic Launch ≥ 7 天且 ≥ 500 次游玩、封面三种尺寸、预览视频 15–20 s / ≤ 50 MB。

**此前本文档没有记录的规定**：

| 来源 | 原文 | 对本项目的影响 |
|---|---|---|
| FAQ | "You can only restart during the first 7 days of your Basic Launch."（每个游戏一次） | T21 / T22：准备好再提交，不指望反复重启 |
| FAQ | "If you are using Unity 6.6 or newer, you can enable it to make your game start faster." | 现在是 6000.3.30f1，用不上；升级引擎时在 T17 重新评估 |
| `requirements/intro` | Full Implementation 含 "Mute audio setting" | 现在没有音频也没有设置界面；T07 带上静音选项 |
| `getting-to-the-first-frame` | 平台统计加载时间和体积"up to the moment your game calls the SDK `gameplayStart` method"，该时刻应是真正的游戏开始 | 现在关卡加载完成即触发（`GameBootstrap.cs:174`）；T20 接 SDK 时确认时机 |
| `requirements/quality` | "Escape closes fullscreen"；"Ctrl / Cmd + W closes the tab" | 工程模式用 Esc 退回上一步，平台全屏下可能收不到；T20 用 Preview 验证 |

**一条需要用户决定的事**：`requirements/intro` 建议用 ByteBrew 做更细的分析。总指令禁止接入未授权的追踪器，所以**没有接入**；平台后台自带的指标足够 Basic Launch。如果以后要接，先问用户。

**Unity custom build**（`/resources/unity-custom-build`）：官方称为新功能，从 Unity SDK 的 `CrazySDK` 菜单使用，发布产物在 `Builds/CrazyGamesRelease`；原文说明遇到问题"you can always build your game as usual and submit it on CrazyGames"。本项目继续用标准构建，T17 / T20 时再评估。
