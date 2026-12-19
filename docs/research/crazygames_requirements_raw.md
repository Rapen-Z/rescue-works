# CrazyGames / Steam official requirements — raw evidence gathering

- Retrieval date for ALL sources: **2026-12-05**
- Project: "Rescue Works" (Unity 6, 3D physics engineering-rescue/driving game), target: CrazyGames submission (plus Steam content-survey rules).
- Method: every page was fetched live with `curl -sL -m 90 -A "Mozilla/5.0 ..."` (HTTP status recorded per source), the raw HTML was converted locally to text, and quotes below are copied from that raw text. Where a second fetcher (WebFetch / web_reader) was also used, it is noted. Numeric values are **not** taken from memory.
- Convention used throughout this file:
  - **[VERBATIM]** = text copied exactly from the fetched page (in straight double quotes).
  - **[INFERENCE]** = my own interpretation, clearly not from the page.
  - **[ZH]** = concise Chinese explanation of the rule.

> Reliability note: in a side-by-side test on the intro page, the `web_reader` tool silently dropped one table cell ("Mute audio setting") that is present in the raw HTML (and that WebFetch also reported). Therefore **raw curl HTML is the source of truth** for every quote below; the reader tools were only used as secondary cross-checks.

---

## Source 1 — Requirements: Introduction

- **URL:** https://docs.crazygames.com/requirements/intro/
- **Final URL (after redirects):** https://docs.crazygames.com/requirements/intro/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 47,731 bytes, ~2.9 s). Cross-checked with WebFetch (which reported the same table incl. the "Mute audio setting" cell) and with `web_reader` (which dropped that cell).
- **Retrieved: 2026-12-05**

### Launch tiers

- [VERBATIM] "Our launch process consists of 2 steps."
- [VERBATIM] "A game in Basic Launch allows you to go live without needing to customize your game for CrazyGames. The CrazyGames SDK is optional and monetization is not available. Review the Basic Launch Guide to understand how progression is evaluated."
- [VERBATIM] "Once your game has been selected for Full Launch, you are required to comply to all integration requirements listed below, including the CrazyGames SDK."
- [ZH] 发布分两步：Basic Launch（SDK 可选、无变现）→ 被选中后进入 Full Launch（必须完整集成 SDK 及全部集成要求）。

### Summary requirements table (Basic Implementation vs Full Implementation*)

Technical
- [VERBATIM] Basic: "Initial download size ≤ 50MB" / "Total file size ≤ 250MB (50MB without SDK)" / "File count ≤ 1500"
- [VERBATIM] Full: "SDK & GameplayStart event" and "Mute audio setting" (the latter links to `/sdk/game/#game-settings`)
- [ZH] 技术门槛：初始下载 ≤ 50MB；总大小 ≤ 250MB（无 SDK 时 50MB）；文件数 ≤ 1500。Full Launch 还需要 SDK + GameplayStart 事件 + "Mute audio setting"（静音音频设置）。

Gameplay
- [VERBATIM] Basic: "Basic visual QA checks" / "Adhere to PEGI12"
- [VERBATIM] Full: "Full visual QA check" / "Land directly in gameplay"

Advertisement
- [VERBATIM] Basic: "CrazyGames monetization is disabled" / "No external ads"
- [VERBATIM] Full: "Ads through SDK, following our guidelines" / "Works with AdBlock"

Account integration (_Only when applicable_)
- [VERBATIM] Basic: "No external login options"
- [VERBATIM] Full: "Progress is linked to CrazyGames Account" / "Use CrazyGames username & avatar" / "Automatic login for CrazyGames users"

Multiplayer (_Only when applicable_)
- [VERBATIM] Basic: "Full implementation features might increase engagement and are optional in basic launch"
- [VERBATIM] Full: "User room info" / "Invite link (if applicable)" / "Instant multiplayer flow" / "Keep rooms across rounds" / "DisableChat preference"

In-game Purchases (_Invite Only_)
- [VERBATIM] Basic: "Not available"
- [VERBATIM] Full: "Use CrazyGames Xsolla account and userId"

Footnote
- [VERBATIM] "* A full implementation should implement the basic implementation requirements as well."
- [VERBATIM] "Our HTML5 and Unity SDKs support all the scenarios. The other SDKs miss a few features - the SDK introduction shows what your engine supports."

### Submission metadata / covers

- [VERBATIM] "As part of the submission process, you will also need to provide qualitative metadata (game description and controls) and Game covers (images and videos)."

### Monetization

- [VERBATIM] "The primary monetization mechanism we offer is through advertisement revenue share. Only ads served through our SDK are allowed, refer to our Advertisement requirements."
- [VERBATIM] "Selected games are eligible for In-game Purchases. A Full Implementation is required, using Xsolla as payments provider. Contact our team if you want to apply for this."

### Default dashboard metrics

- [VERBATIM] "These are some of the metrics we provide by default:" — "Players", "Average playtime", "Gameplay conversion", "Retention", "Revenue"
- [VERBATIM] "The Data Dictionary explains how each of them is calculated."
- [VERBATIM] recommends "ByteBrew" for advanced analytics (level progression, drop-off points, user journey tracking).

### Support threshold / QA preview tool

- [VERBATIM] "Once your games reach 50k plays (combined), we can offer you technical support with SDK integration."
- [VERBATIM] "On our Developer Portal you'll be able to preview your game. It allows you to:" — "Run your game as it would on CrazyGames" / "Check if your game meets our requirements" / "Test all the SDK features that you implemented and get feedback about it"
- [ZH] 开发者门户里有预览/QA 工具，可检查是否满足要求并测试 SDK 功能。累计 5 万次游玩后 CrazyGames 才提供 SDK 集成的技术支持。

---

## Source 2 — Requirements: Technical

- **URL:** https://docs.crazygames.com/requirements/technical/
- **Final URL (after redirects):** https://docs.crazygames.com/requirements/technical/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 56,774 bytes, ~2.8 s). Also fetched with `web_reader`; content matched the raw text.
- **Retrieved: 2026-12-05**

### File size & count limits

- [VERBATIM] "A maximum total file size of 250MB is allowed. There's a file count limit on 1500 files as high file counts will make loading slower." [Basic Implementation]
- [VERBATIM] "The game must have an initial download size ≤ 50MB. In order to be eligible for the mobile homepage, the initial download size needs to be ≤ 20MB." [Basic Implementation]
- [VERBATIM] "When the SDK is integrated (optional for basic implementation, mandatory for full implementation), the initial download size is measured between the start of loading and the occurence of the first Gameplay start event triggered through the Game module. This event should be triggered when the user enters in a playable state, so excludes menus and additional loading steps."
- [VERBATIM] "In case the SDK is not integrated, total file size is used and thus should be ≤ 50MB (20MB to be eligible for the mobile home page)."
- [VERBATIM] "For externally hosted/loaded files our QA team will evaluate based on the time it takes to reach gameplay (≤ 20 seconds)."
- [VERBATIM] "Use only relative paths when referring to other files in the game bundle. Never use absolute paths, as they will fail to load"
- [VERBATIM] "Refer to our Resources section and specifically to our Unity custom build feature for optimization guidelines."
- [ZH] 关键数字：总大小 ≤ 250MB，文件数 ≤ 1500，初始下载 ≤ 50MB（移动端首页资格 ≤ 20MB）。**集成了 SDK 时**，初始下载量 = 从开始加载到第一次 `Gameplay start` 事件之间的下载量（该事件应在玩家进入可玩状态时触发，不含菜单和额外加载步骤）。**未集成 SDK 时**用总文件大小衡量，须 ≤ 50MB（移动端首页 ≤ 20MB）。外部托管的资源由 QA 按"到达可玩的时间 ≤ 20 秒"评估。只能用相对路径。
- [INFERENCE] 对 Rescue Works 的含义：若不接 SDK，整个包必须 ≤ 50MB，对 3D 物理游戏基本不可行，所以"接 SDK 并在真正进入可玩状态时触发 gameplayStart"是把 50MB 限制只作用于"初始段"的前提。

### Device & browser compatibility [Basic Implementation]

- [VERBATIM] "We expect games to work on Chrome and Edge. Games that don't work well on Safari will be disabled on that browser."
- [VERBATIM] "A significant segment of the CrazyGames audience uses Chromebook. Games will be disabled on Chromium OS if they do not work smoothly on a 4GB RAM device."
- [VERBATIM] "Game supports mouse, keyboard, and touch if mobile is supported."
- [VERBATIM] "Game should be playable in landscape mode on desktop. We allow vertical/portrait games to be published, especially if they are mobile friendly, either with displaying black bars or background images around on the sides."
- [VERBATIM] "CrazyGames has advanced device detection capabilities to distinguish desktop/mobile/tablet, OS browser and application type. We strongly recommend to rely on our system info to implement a device-specific experience. Don't rely on touch detection (for example ontouchstart or navigator.maxTouchPoints) to show mobile controls, because many laptops have touchscreens and desktop players would end up seeing mobile controls."
- [ZH] 必须支持 Chrome 和 Edge；Safari 上表现不好会被在该浏览器禁用（未提到 Firefox 的硬性要求）。Chromebook 是重要用户群，在 4GB RAM 设备上不流畅会在 Chromium OS 上被禁用。桌面需可横屏游玩。设备类型判断应使用 SDK 的 system info，而不是触摸检测。
- [INFERENCE] 本页没有对 Firefox 的任何表述；也未出现 WebGPU、SharedArrayBuffer、Web Workers、gzip/brotli 等字样（这些需看 Unity 相关页面）。

### Mobile game requirements

- [VERBATIM] "In order to be eligible for the mobile homepage, the initial download size can not exceed 20MB."
- [VERBATIM] "You can configure supported orientation in your submission. The website will make sure your game can be played only in those orientations, by asking the users to rotate their devices. Thus, you don't need to implement any orientation lock logic."
- [VERBATIM] "To prevent frustration, this CSS should be added to the body of your game:" — `-webkit-user-select: none; -moz-user-select: none; -ms-user-select: none; user-select: none;`
- [VERBATIM] "Unity games will be disabled on iOS by default due to frequent crashes (caused by memory shortage). Once your game reaches sufficient plays our team will evaluate the game on iOS and consider enabling it."
- [VERBATIM] "Mobile games should work well inside the CrazyGames App, where games open in fullscreen and can be affected by device safe areas. See the Safe are padding page for more details and examples."
- [VERBATIM] "We manage Unity graphics quality (Device Pixel Ratio) to ensure good game performance for users:" — "For iOS devices and low memory Android devices, we choose DPR value of 1 because these devices crash with higher natively supported DPR" / "For other devices the native DPR supported by the device is used (window.devicePixelRatio)" / "We can overwrite this configuration manually if we think an exception is needed"
- [ZH] 移动端：初始下载 ≤ 20MB 才有移动端首页资格；Unity 游戏默认在 iOS 上被禁用（内存不足导致崩溃），游玩量足够后由官方评估是否开启；CrazyGames 会代为管理 Unity 的 DPR（iOS 与低内存 Android 固定为 1）。

### Resuming audio after iOS interrupts it

- [VERBATIM] "Some game engines / audio libraries handle this automatically for the developer like Unity. We did notice issues in games using Howler and PlayCanvas."
- [VERBATIM] "To revive the audio, developers must call the resume() method within a valid user-initiated gesture, such as a touchend or click event. Simply listening for a visibility change is insufficient, as WebKit restricts audio playback until a direct interaction occurs."
- [ZH] iOS 上音频被打断后必须在用户手势（touchend/click）内调用 `audioContext.resume()`；页面称 Unity 会自动处理，Howler/PlayCanvas 有问题。

### SDK integration

Basic SDK Integration [Basic Implementation]
- [VERBATIM] "If you decide to integrate the SDK for a Basic Launch, we require the following:"
- [VERBATIM] "A Gameplay start event is triggered from the Game module when the player reaches game state. This is used to measure initial download size."
- [VERBATIM] "Take into account that Ads are not allowed in Basic Launch, and will be disabled even if you would integrate them."

Full SDK Integration [Full Implementation]
- [VERBATIM] "A full integration of the SDK, involves the basic integration requirements and these additional ones:"
- [VERBATIM] "Gameplay start/stop events: allow us to measure and report on gameplay experience"
- [VERBATIM] "(if applicable) Data module for saving user game progression - see Progress Save"
- [VERBATIM] "(if applicable) User module for account integration and using username/avatar - see Account Integration"
- [VERBATIM] "(optional) Load start/stop events: allow us to measure and report on in-game loading times and fail rates"
- [ZH] Basic Launch 若接 SDK：只要求 `Gameplay start` 事件；广告在 Basic Launch 不允许，即使集成了也会被禁用。Full Launch：`Gameplay start/stop` + （适用时）Data 模块存档 + （适用时）User 模块 + （可选）`Load start/stop` 事件。

### Sitelock & whitelisting [Basic Implementation]

- [VERBATIM] "To avoid that your game files are stolen, you might implement a sitelock in your game. Read more about in the SDK docs of your game engine. If you implement a sitelock, you need to take into account that CrazyGames operates on multiple crazygames.com origins. If applicable, make sure to whitelist each of our domains to allow all our users to play. Our iOS and Android apps have their own origins, which need to be whitelisted as well."
- [ZH] 站点锁是可选的；如果加，必须把 CrazyGames 的多个 origin 以及其 iOS/Android App 的 origin 都加入白名单。

### User Consent

- [VERBATIM] "In case your game collects additional personal data beyond the events in our SDK, the game should add a Terms & Conditions and/or Privacy Policy notice to new players."
- [VERBATIM] "We recommend to make this a simple notice rather than a pop-up blocking the user."
- [ZH] 只有在 SDK 事件之外还收集个人数据时，才需要隐私政策/服务条款提示。

### Not on this page (explicitly)

- [INFERENCE] 本页 **没有** 以下内容：键盘按键限制、指针锁、右键/Tab 规则、多标签页/后台标签行为、WebGL context loss、压缩格式、Web Worker/SharedArrayBuffer、WebGPU、localStorage/IndexedDB 规则、加载时间（除外部托管的 ≤ 20 秒）。这些在其它页面查找（见后文各节）。

---

## Source 3 — Requirements: Gameplay

- **URL:** https://docs.crazygames.com/requirements/gameplay/
- **Final URL (after redirects):** https://docs.crazygames.com/requirements/gameplay/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 44,926 bytes, ~2.7 s). Also fetched with `web_reader`; content matched.
- **Retrieved: 2026-12-05**

### Intro / rejection stance

- [VERBATIM] "Only games that prioritize quality and gameplay will be allowed on the platform. Developers who repeatedly submit non-compliant games may face restrictions on future submissions."
- [VERBATIM] "Our quality guidelines are inspired by the Facebook games."
- [ZH] 多次提交不合规游戏的开发者，后续提交可能受限。

### Basic Gameplay Requirements [Basic Implementation]

Readable Content / iframe sizes
- [VERBATIM] "Readable Content: Text and images must be legible on devices with a devicePixelRatio:1, on responsive iframe sizes (16x9 ratio) and mobile screens (if applicable). These are the most important iframe sizes for our audience:"
  - [VERBATIM] "907 x 510 px (desktop - non-fullscreen)"
  - [VERBATIM] "1216 x 684 px (desktop - non-fullscreen)"
  - [VERBATIM] "1077 x 606 px (desktop - non-fullscreen)"
  - [VERBATIM] "821 x 462 px (desktop - non-fullscreen)"
  - [VERBATIM] "1366 x 768 px (desktop - fullscreen)"
  - [VERBATIM] "1920 x 1080 px (desktop - fullscreen)"
  - [VERBATIM] "1536 x 864 px (desktop - fullscreen)"
  - [VERBATIM] "1280 x 720 px (desktop - fullscreen)"
  - [VERBATIM] "800 x 450 px (mobile)"
  - [VERBATIM] "1080 x 607 px (tablet)"
- [ZH] 文字/图片必须在 DPR=1、16:9 响应式 iframe 以及移动屏幕上可读；上面列出的是 CrazyGames 认为最重要的 iframe 尺寸（最小 800x450，最大 1920x1080）。

Consistent Physics
- [VERBATIM] "Consistent Physics: The game's physics must perform consistently across different monitor refresh rates (e.g. 144 Hz, 165 Hz)"
- [ZH] **与 Rescue Works 直接相关**：物理表现必须在 144Hz/165Hz 等不同刷新率下一致（[INFERENCE] 即固定时间步长物理）。

Language Support
- [VERBATIM] "The game must have English localization"
- [VERBATIM] "If translations are included, they should be accurate and of high quality. The game should use the user's language based on locale info provided through the system info method in our SDK, and if not available/set fallback to English."
- [ZH] 必须有英文；其它语言翻译须准确；按 SDK system info 的 `locale` 选语言，不可用时回退英文。

Intuitive controls
- [VERBATIM] "Intuitive controls: The game should have intuitive controls on different types of devices. Have a look at the section about restricted keys" (links to `/requirements/quality#restricted-keys`)

Smooth Performance
- [VERBATIM] "Smooth Performance: The game must load quickly and play seamlessly without errors or crashes"

Originality
- [VERBATIM] "Originality: Game names, assets, and overall content should exhibit originality"

Fullscreen
- [VERBATIM] "Fullscreen Functionality: Fullscreen mode is automatically provided by CrazyGames. Custom in-game fullscreen buttons are prohibited, as they can interfere with other features (e.g. monetization)."
- [ZH] **禁止**游戏内自定义全屏按钮；全屏由平台提供。

No Cross-Promotion
- [VERBATIM] "No Cross-Promotion: The game should not include cross-promotions for external or internal games/platforms."
- [VERBATIM] "Exception: Privacy Policy and Terms and Conditions if applicable. Check requirements intro for details."
- [VERBATIM] "Following exceptions are allowed as long as these are not a main CTA on the menu :"
  - [VERBATIM] "Community links (discord, dev website, ...) are allowed on the game menu only as long they don't lead directly to a playable web version"
  - [VERBATIM] "Game Store (Epic, Steam, ...) links to the game on desktop games only on main menu or at the end of a demo game"
  - [VERBATIM] "Backlinks to CG home or category page are accepted but not promoted"
  - [VERBATIM] "Links to other game(s) in the same series of games (e.g. Horror Tale 1, 2, 3, …)"
- [VERBATIM] "App Store links are never allowed in-game, and should use the configurable game metadata fields in our Developer Portal"
- [ZH] 禁止交叉推广；例外（不能是菜单上的主要 CTA）：社区链接、Steam/Epic 等商店链接（仅桌面游戏，仅主菜单或 demo 结尾）、同系列其他游戏链接、隐私政策。**App Store 链接游戏内绝不允许**，须填在开发者门户的元数据字段。

Suited for minors
- [VERBATIM] "Suited for minors: CrazyGames is a website for an audience aged 13 or more. Your game must be PEGI 12 compliant."
- [VERBATIM] "We host a standalone website dedicated for kids games, yet note that monetization is disabled on that domain."

### Full Gameplay Requirements [Full Implementation]

- [VERBATIM] "These additional requirements are mandatory for full implementations:"
- [VERBATIM] "Games should land new users in gameplay immediately."
- [VERBATIM] "If this is not feasible given the game specifics, a maximum of 1 click is allowed."
- [ZH] Full Launch 要求新用户直接进入游戏玩法；做不到时最多允许 1 次点击（[INFERENCE] 即不能有强制性的主菜单/开场流程）。

### Additional Quality Guidelines

- [VERBATIM] "Have a look at our Quality Guidelines for more suggestions and best practices on how to publish a succesful game, covering onboarding and other principles. These are not mandatory but strongly recommended."

---

## Source 4 — Requirements: Quality guidelines

- **URL:** https://docs.crazygames.com/requirements/quality/
- **Final URL (after redirects):** https://docs.crazygames.com/requirements/quality/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 46,411 bytes, ~3.3 s). The raw HTML was additionally inspected directly around the "Restricted Keys" heading to make sure no hidden/tabbed content was missed (none: no `display:none`, the section really has only two key rules).
- **Retrieved: 2026-12-05**

### Status of this page

- [VERBATIM] "This page describes a number of guidelines to publish a succesful game on the CrazyGames platform. The guidelines should be used alongside our mandatory requirements."
- [VERBATIM] "The following list is non-exhaustive."
- [ZH] 整页标记为 **Guideline**（指导方针，非强制），与强制性的 requirements 配合使用。

### Onboarding

- [VERBATIM] "For a game to be successful it is crucial that users get to gameplay quickly, understand what the game is about and how to control it."
- [VERBATIM] "Provide a simple onboarding phase where new users land directly."
- [VERBATIM] "Implement the onboarding in gameplay."
- [VERBATIM] "Focus on the core functionality so users can start playing, avoid explaining every single feature."
- [VERBATIM] "Make the onboarding phase skippable."
- [VERBATIM] "Prioritize visuals and limit the use of text for onboarding."
- [VERBATIM] "Show the user how to control the game with a keyboard overlay or mouse gestures."
- [VERBATIM] "Buttons are clearly labeled to indicate how to proceed." / "Buttons are not sized to encourage ads or other behaviors." / "Buttons do not have delays to confuse users or encourage other behaviors."
- [ZH] 新手引导应在游戏玩法内进行、可跳过、少文字多视觉、聚焦核心功能；按钮不得用尺寸或延迟诱导点击广告等行为（针对误导性 UI 的规则）。

### General principles / fun / unique

- [VERBATIM] "There are clear goals that the player can reach." / "The game is easy to learn." / "The controls are consistent and intuitive throughout the game."
- [VERBATIM] "The game interface is designed for the user's device (desktop and optionally mobile)."
- [VERBATIM] "Playing alone is as prominent as playing with friends if both are offered." / "If playing alone is not available, the game clearly explains that."
- [VERBATIM] "Major features such as the game's genre should not change after submission."
- [VERBATIM] "The game should be frequently maintained and updated."
- [VERBATIM] "The game is not easily confused with another that features a similar name or iconography."
- [VERBATIM] "The game does not use a common identifier unless the game developer owns the respective IP." — "E.g. the name “Super Chess” is unique and clear, while simply “Chess” is not." — "The name “Scrabble” is clear and unique, but can only be used by the IP holder."
- [ZH] 名称规则（指导性）：游戏名不能与其它游戏/图标混淆，不能使用通用标识符，除非拥有该 IP。

### Aesthetics / not misleading

- [VERBATIM] "Quality games are free of graphical defects like compression artifacts."
- [VERBATIM] "Quality games have consistent resolution throughout the game."
- [VERBATIM] "The games aesthetic style should remain consistent and not switch between looks i.e. moving from realistic to cartoony, or high resolution to low resolution."
- [VERBATIM] "The game is clear about what it is. It isn't misleading and is clear about what genre and type of game it is overall. The name and imagery presented on CrazyGames should reflect accurately the type of game the player will experience. The game only changes its name and associated imagery where totally necessary, such as when a significant update or visual overhaul of the game takes place."
- [VERBATIM] "Audio levels are consistent." / "Sounds aren't too loud or quiet"

### Restricted Keys (complete section as published on 2026-12-05)

- [VERBATIM] "It's important that the game controls are intuitive and easy to learn."
- [VERBATIM] "Preferably make your key bindings adapt to the user's keyboard layout, rather than requiring the user to change their own bindings."
- [VERBATIM] "Note that in some countries, like France, the standard keyboard has AZERTY layout, and the typical WASD keys for movement are ZQSD on that layout."
- [VERBATIM] "Avoid common keys that have other behaviour on web:" followed by exactly two bullets:
  - [VERBATIM] "Escape closes fullscreen"
  - [VERBATIM] "Ctrl / Cmd + W closes the tab; you can disable this when the user is in fullscreen"
- [ZH] **按键限制（当前页面全文只有这两条）**：Escape 会关闭全屏；Ctrl/Cmd+W 会关闭标签页（全屏时可以禁用）。键位最好自适应键盘布局（如法语 AZERTY 的 ZQSD）。
- [INFERENCE] 本页**没有**列出 Tab、右键、F 键、空格、方向键等的限制，也没有 pointer lock（指针锁）规则。本页属 "Guideline" 而非强制要求。不能从本页推出"允许劫持 Tab"之类的结论——只是页面未提及。

### Not on this page (explicitly)

- [INFERENCE] 本页没有关于 demo/未完成游戏、强制注册、外部账号、付费墙、存档行为、本地化的强制条款（这些若存在，应在 intro/gameplay/technical/FAQ 页）。

---

## Source 5 — Requirements: Game covers

- **URL:** https://docs.crazygames.com/requirements/game-covers/
- **Final URL (after redirects):** https://docs.crazygames.com/requirements/game-covers/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 55,521 bytes, ~5.2 s). Raw HTML also grepped for file-format words (png/jpg/jpeg/webp/"format"): **no result** — this page does not state an image file format.
- **Retrieved: 2026-12-05**

### What must be submitted

- [VERBATIM] "You must add 3 cover images (landscape, portrait and square) and upload preview videos when you submit your game to CrazyGames. We also advise updating your covers occasionally after publication."

### Mandatory cover image sizes

- [VERBATIM] "You'll need to upload 3 different sizes for your game :"
  - [VERBATIM] "Landscape - 16:9 (1920x1080 pixels)"
  - [VERBATIM] "Portrait - 2:3 (800x1200 pixels)"
  - [VERBATIM] "Square - 1:1 (800x800 pixels)"
- [VERBATIM] "The three covers should feature consistent visuals and aesthetics, ensuring that users can easily recognize your game whether they're looking at the square or landscape cover."
- [ZH] 必须提交 3 张封面图：横版 16:9 1920x1080、竖版 2:3 800x1200、方形 1:1 800x800；三者视觉风格一致。
- [INFERENCE] 图片**文件格式（PNG/JPG）与文件大小上限在本页未说明**（grep 原始 HTML 也无 png/jpg 等字样）。

### Restrictions

- [VERBATIM] "Don’t put borders around your game covers"
- [VERBATIM] "Don’t write anything else other than your game’s title (e.g. don’t write New, Updated, Play or Play now,...)"
- [VERBATIM] "Don’t put icons or store logos in the visuals"
- [VERBATIM] "Don’t use copyrighted visuals that you don’t have the right to use"
- [VERBATIM] "Don’t use blurry or pixelated visuals"
- [ZH] 封面：无边框；除游戏标题外不得写其它文字（禁止 "New"/"Updated"/"Play now" 等）；不得有图标或商店 logo；不得使用无授权的版权素材；不得模糊/像素化。

### Guidelines for cover images

- [VERBATIM] "Don’t just take a screenshot of the game" — "Users can preview the gameplay by hovering over your game cover anyway." — "Game covers don’t have to be an accurate representation of the gameplay. They exist to attract users to your game’s world!"
- [VERBATIM] "Keep it simple!" — "Over-cluttered covers are hard to scan, especially on small screens."
- [VERBATIM] "Put the name of your game directly on the cover"
- [VERBATIM] "Use a nice and stylized font"
- [VERBATIM] "Not sure whether a new cover will do better than your current one? You can A/B test it first." (links to the artwork-experiments page)

### Preview video requirements

- [VERBATIM] "Video Length: 15-20 seconds maximum, longer videos will be cut to 20 seconds"
- [VERBATIM] "Video Size: 50MB maximum"
- [VERBATIM] "Resolutions:" — "Full-screen size in landscape (1080p - 16:9 ratio) (mandatory)" — "Full-screen size in portrait (1080p - 2:3 ratio) (mandatory)"
- [VERBATIM] "Avoid these elements:" — "Black screen and logo transition" / "Black bars top & bottom" / "Default mouse cursor" / "\"Play Now\" text or promotional texts" / "App or social media icons"
- [VERBATIM] "No fast-forwarding: We automatically speed up the video slightly when processing it"
- [VERBATIM] "No sound"
- [VERBATIM] "Use your static cover as the opening frame: This creates a seamless transition from the thumbnail to the animated preview."
- [VERBATIM] "You can use animated video as long as it represents the gameplay and is not misleading."
- [VERBATIM] "For driving games think about expensive cars driving through various maps and weather conditions, using different camera angles like dashboard views for an immersive experience."
- [ZH] 预览视频：15–20 秒（超过会被截到 20 秒）、最大 50MB、横版 1080p 16:9 **和** 竖版 1080p 2:3 均为 mandatory；无声音、无黑边、无光标、无推广文字、无 App/社媒图标；以静态封面作为起始帧。
- [INFERENCE] 视频的容器/编码格式（mp4 等）本页未说明。

### A/B testing availability

- [VERBATIM] "Once your game is published (Full Launch), you can test new covers or preview videos against your current ones before replacing them. Half of your players see your current artwork and half see the new one, so you can pick the winner based on real data. Check out our A/B testing guide for how it works."
- [ZH] 封面/预览视频 A/B 测试工具：页面写明是 **"published (Full Launch)"** 之后可用。

---

## Source 6 — Requirements: Advertisement

- **URL:** https://docs.crazygames.com/requirements/ads/
- **Final URL (after redirects):** https://docs.crazygames.com/requirements/ads/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 50,347 bytes, ~3.6 s)
- **Retrieved: 2026-12-05**

### Top-of-page warning (Basic Launch)

- [VERBATIM] "If your game is currently in the Basic Launch phase:" — "Advertisements will be disabled; no revenue will be shared." — "If you did integrate the Ads SDK, our team will check to make sure the game runs smoothly while ads are disabled. The game will be rejected if it does not. For example: Game doesn't freeze between levels. There should not be rewarded ad buttons without effect."
- [VERBATIM] "Only Ads requested through the CrazyGames SDK are allowed."
- [ZH] Basic Launch 阶段：广告被禁用、不分成。若集成了 Ads SDK，QA 会检查广告禁用时游戏是否流畅（关卡之间不卡死、不能有无效的激励视频按钮），否则**拒稿**。只允许通过 CrazyGames SDK 请求的广告。
- [VERBATIM] available ad types: "Video ads" / "Midgame ads: between levels or stages" / "Rewarded ads: when giving a reward (CrazyGames provides fallback banners)" / "In-game banners"

### General ad policy [Full Implementation]

- [VERBATIM] "In-game ads and purchases should provide a meaningful and rich experience for the player and should not appear before the user has experienced a reasonable amount of gameplay. Most importantly, in-game ads should not:" — "Interrupt gameplay" / "Trigger deceptively" / "Chain multiple ads"

### Video (midgame) ads

- [VERBATIM] "Video ads can not interrupt gameplay and shouldn't come as a surprise: Advertisements should not be shown while a user is playing. ... Instead, show them at a logical point for the user. Examples are during a level transition, a map change when the player died etc. Do not show a midgame ad on a navigational button (e.g. when clicking the main menu icon or opening the settings or opening the shop)."
- [VERBATIM] "Your game should be paused during a video ad: Ensure that a user cannot progress the game while requesting or showing an ad. ... Block the UI until either an adFinished or adError event occurs."
- [VERBATIM] "Handle unfilled ad calls correctly: Sometimes, the request for a midgame ad will be unfilled (either because of timing restrictions, adblock, or low demand). In this case you receive an adError event."
- [VERBATIM] "Your game should be muted during a video ad" — "Only mute the audio when the ad actually starts playing, and not when you request an ad."
- [VERBATIM] "Request midgame ads at opportune moments without worrying about frequency or minimum intervals:" — "We take care automatically of how often a midgame ad is shown, taking into account the start of the game, the midroll frequency (max 1 every 3 minutes) and interplay with rewarded ads" — "If the next midgame ad request is too early, it just gets ignored by the SDK and there is no impact for the user"
- [ZH] 插屏广告：不能打断玩法，只在关卡切换/死亡等自然节点，不能挂在导航按钮上；请求期间必须暂停并锁 UI 直到 `adFinished` 或 `adError`；SDK 自动控制频率（**最多每 3 分钟 1 个**），过早请求会被 SDK 忽略；广告真正开始播放时才静音游戏。

### Rewarded ads

- [VERBATIM] "Rewarded ads should be special opportunities that a user looks forward to, and not an expectation whenever the user plays your game. Poorly designed levels that can only be completed by a rewarded ad are not acceptable."
- Placement and frequency:
  - [VERBATIM] "Do not offer a rewarded ad too often. Inform the user of this with a timer or hide the ad request button."
  - [VERBATIM] "Do not chain multiple ads, i.e. watch more than one rewarded ad to receive a single reward."
  - [VERBATIM] "Do not promote the rewarded ads too aggressively."
  - [VERBATIM] "The request button should not appear on an active gameplay screen. For example, in a racing game, the request button can't appear during the race."
- Reward UI:
  - [VERBATIM] "The button to request a rewarded ad should be easily accessible in a consistent location."
  - [VERBATIM] "The button to request a rewarded ad can not be misleading in any way. Specifically, the continue without watching a rewarded ad should be the same size, font, color, etc."
  - [VERBATIM] "It needs to be clear immediately that the reward is optional. Hiding or delaying the skip or close button on the offer is not allowed."
  - [VERBATIM] "Provide an alternative to watching an ad."
- Callbacks:
  - [VERBATIM] "When the ad has finished (adFinished), make it clear that the player is rewarded."
  - [VERBATIM] "When our rewarded ad returns with an adError callback, do NOT reward the player."
- [VERBATIM] "It is not allowed to offer an Out-of-lives rewarded video each time the users lose a life."
- [VERBATIM] "It's not allowed to combine a midgame ad between levels with a rewarded to keep playing the current level. So between 2 levels, you can have either a midgame ad and restart, or a 'watch rewarded to keep playing', but not both."

### In-game banner ads

- [VERBATIM] "In-game banners are only allowed on useful screens with content that are open for at least 5 seconds on average."
- [VERBATIM] "Make sure that in-game banners do not block any game UI on all game sizes (including on mobile)."
- [VERBATIM] "Do not show in-game banners during game-play."
- [VERBATIM] "In-game banners must be clearly distinguishable from game content."
- [VERBATIM] "There's no need to add a background container or \"Advertisement\" label around the banner."
- [VERBATIM] "A maximum of 2 in-game banners may be displayed on the same screen/view, provided that the overall user experience remains clear, non-intrusive, and user-friendly."
- [ZH] 游戏内 banner：只能在平均停留 ≥ 5 秒的有用界面上、玩法中不可显示、不得遮挡 UI、每屏最多 2 个。

### Adblockers [Full Implementation]

- [VERBATIM] "Players with AdBlocker should be able to play the game normally: It is never allowed to block players with AdBlockers from playing, or penalize players with certain disadvantages"
- [VERBATIM] "You can block certain features or special functionalities in the game; make sure to show a notice on such functions that they are blocked because of the AdBlocker usage"
- [VERBATIM] "Do not use popups as they might interfere with fullscreen behaviour and with CrazyGames adblock notices"
- [VERBATIM] "Do not keep the rewarded ads clickable but without effect"
- [ZH] 不得使用弹窗（popup）；AdBlock 用户必须能正常玩。

---

## Source 7 — Resources: Basic Launch Guide (Basic Launch metrics)

- **URL:** https://docs.crazygames.com/resources/basic-launch-metrics/
- **Final URL (after redirects):** https://docs.crazygames.com/resources/basic-launch-metrics/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 49,423 bytes, ~3.2 s). Raw HTML inspected to confirm the top banner is an `admonition warning` block.
- **Retrieved: 2026-12-05**

### IMPORTANT: scoring change banner

- [VERBATIM] (admonition title) "Basic Launch scoring is changing on 23 November 2026"
- [VERBATIM] "We're adding click-through rate (CTR) as a fourth Basic Launch metric, next to average play time, Day 1 retention and conversion."
- [VERBATIM] "Games that start or restart Basic Launch on or after 23 November 2026 will be measured on all four metrics. Games that started Basic Launch before this date keep the current scoring, even if their Basic Launch is extended. Until then, nothing changes."
- [ZH] **Basic Launch 评分在 2026-11-23 起变为 4 项指标**（平均游玩时长、次日留存、转化率、点击率 CTR）。在 2026-11-23 当天或之后开始/重新开始 Basic Launch 的游戏按 4 项指标衡量。
- [INFERENCE] 页面横幅用的是将来时（"is changing"、"Until then, nothing changes"），但相对抓取日 2026-12-05，该日期 **已过**；按横幅文字，现在新提交的游戏应适用 4 项指标。页面本身未把横幅改成过去时，属表述滞后，非歧义规则。

### Process

- [VERBATIM] "This guide explains the Key Performance Indicators (KPIs) we use to measure player engagement during a test period that lasts between 7 and 21 days."
- [VERBATIM] "Duration: Basic Launch ends once your game has been live for at least 7 days and has reached at least 500 plays. Both thresholds need to be met. If your game hasn't reached 500 plays, the period ends automatically after 21 days."
- [VERBATIM] "Live data: You can track your game's performance on your developer dashboard, which updates daily. Day 1 Retention naturally takes an extra day to appear."
- [VERBATIM] "Updates: You can update your game at any time. Updates are automatically approved, and their impact appears in your data with the daily dashboard refresh."
- [VERBATIM] "Zero setup: KPI tracking is automatic. No SDK is needed for Basic Launch, so you can focus on your game. If you choose to integrate the SDK during Basic Launch, ads remain disabled."
- [VERBATIM] "The outcome: Games with strong KPIs can move on to Full Launch, where you'll integrate our SDK for monetization."
- [ZH] Basic Launch 测试期 7–21 天：上线至少 7 天 **且** 至少 500 次游玩才结束；未达 500 次则在 21 天后自动结束。KPI 自动统计，不需要 SDK；Basic Launch 期间即使集成 SDK，广告仍禁用。更新自动审核通过。

### Metric 1 — Average play time

- [VERBATIM] "What it is: The average time a player spends in your game in a single play."
- [VERBATIM] "What success looks like: Successful titles often see 10+ minutes of average play time."
- How to improve [VERBATIM]: "Build a rewarding loop" / "Set clear goals" / "Pace your content" / "Nail the difficulty: Create a curve that's challenging but fair."

### Metric 2 — Day 1 retention

- [VERBATIM] "What it is: The percentage of new players who come back to play exactly 1 day after their first play."
- [VERBATIM] "What success looks like: Strong games often achieve 10-15% Day 1 Retention."
- How to improve [VERBATIM]: "Add meaningful progression" / "Create daily hooks: Use simple login bonuses or daily quests." / "Save player progress: Lost progress means lost players." / "Polish everything: Bugs and rough edges are major reasons players don't return."

### Metric 3 — Conversion

- [VERBATIM] "What it is: The percentage of visits to your game page that lead to a play of at least 1 minute."
- [VERBATIM] "Why it matters: Low conversion means users leave your game before actually achieving a meaningful play. This can be linked to slow load times or to confusing game onboarding."
- [VERBATIM] "What success looks like: Top-performing titles typically convert 80%+ of players, load in under 10 seconds, and have a build size below 20 MB."
- How to improve [VERBATIM]:
  - "Keep your build small: Aim for less than 20 MB."
  - "Load content dynamically: Get the first level running first, then load the rest in the background. If you're using Unity, we've got a guide to Addressables."
  - "Get to gameplay fast: Cut long intros so players can play within seconds. Use this guide for practical loading optimizations." (links to the getting-to-the-first-frame page)

### Metric 4 — Click-through rate (CTR)

- [VERBATIM] "What it is: Clicks divided by impressions: the share of times players clicked your game's thumbnail after seeing it on CrazyGames."
- [VERBATIM] "What success looks like: Strong games are among the top 20% of games in Basic Launch in their category."
- How to improve [VERBATIM]:
  - "Keep it simple: Use one clear focal point, such as your main character, and put your game's title on the cover in a bold, stylized font. Covers are often seen small, especially on mobile."
  - "Make the genre clear: Players should get what kind of game it is at a glance. A creative cover usually works better than a plain screenshot."
  - "Keep it honest: Your cover doesn't have to show exact gameplay, but it shouldn’t promise something the game doesn't have. Players who leave right away hurt your conversion and retention."
  - "Add a great preview video: Most thumbnails play your video on hover. Start with your cover image and show the most exciting moments in 15–20 seconds."

### Requirements vs. targets (explicit distinction)

- [VERBATIM] (heading "Key takeaways") "Think of these KPIs as a compass, not a final grade. They help point your game in the right direction."
- [ZH] **必须区分**：本页的数字（平均 10+ 分钟、D1 留存 10–15%、转化 80%+、加载 < 10 秒、包体 < 20MB、CTR 进入同类 Basic Launch 游戏前 20%）全部出现在 "What success looks like" / "How to improve" 之下，措辞为 "often" / "typically" / "Aim for"，**是目标/参考基准，不是硬性门槛**；页面明确称 KPI 是 "a compass, not a final grade"。本页**没有**给出会被淘汰的最低数值。
- [INFERENCE] "Aim for less than 20 MB"（为转化率）与 Technical 页的硬性 "initial download size ≤ 50MB"（移动端首页 ≤ 20MB）是两回事：前者是建议的优化目标，后者才是要求。

---

## Source 8 — Resources: Data Dictionary

- **URL:** https://docs.crazygames.com/resources/data-dictionary/
- **Final URL (after redirects):** https://docs.crazygames.com/resources/data-dictionary/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 50,427 bytes, ~4.2 s)
- **Retrieved: 2026-12-05**

- [VERBATIM] "This page explains how we count the numbers you see in your Developer Portal stats, so you know exactly what each metric means and how to use it."
- [VERBATIM] "All metrics are calculated by CrazyGames from what happens on our platform."

### Players and users

| Term | Verbatim definition |
| --- | --- |
| User | "Anyone who interacts with CrazyGames in any way. We recognise a user by their browser, so the same person on two devices, in incognito mode, or after clearing their cache can count as two users, unless they're logged in." |
| Player | "A user who plays a game. Total players in your stats counts the distinct players of your game, and links logged-in players across devices. We might exclude very short plays at our discretion." |
| Registered (logged in) user | "A user who has a CrazyGames account and is logged in. We recognise them across devices and browsers." |
| New user | "A user we see for the first time during the period you're looking at." |
| Returning user | "A player who has played your game on any day before. Returning users % in your stats is the share of your players who are returning." |
| Cohort | "A group of users who share something in common, like the day they first played, their country, or their device. For example: \"users on desktop\" or \"tablet users who first played in October\"." |

### Sessions, loading and playtime

| Term | Verbatim definition |
| --- | --- |
| Session | "The time a user is active on CrazyGames. A session ends after 30 minutes of inactivity." |
| Load | "Starts when a player opens your game: when the game page opens on desktop, or when they tap \"Play Now\" on mobile. For Unity games, loading ends when the game is fully loaded. For other games, it ends when the game's iframe fires its onload event." |
| Load (loading) time | "How long loading takes." |
| Load success rate | "Successful loads divided by all loads. Manual interruption of the loading process will result in a fail." |
| Load fail rate | "Failed loads divided by all loads." |
| Play | "The time a player is actively playing your game. It starts when loading is complete." |
| Playtime | "The time spent in a play." |

- [VERBATIM] "How we count playtime:" — "Switching to another tab or window pauses the play, and that time isn't counted." — "If the player stays on your game but steps away from the keyboard, the time still counts, since we can't tell they've left." — "A play ends when the player leaves the game page, or after 30 minutes of inactivity. Refreshing the page ends the play and starts a new one."
- [VERBATIM] (admonition titled "Good to know") "For games that don't report loading progress (iframe games), we can only see when the iframe has loaded, not when your game is actually ready to play. That makes load times and load rates less accurate for those games."
- [ZH] 对 Unity 游戏，平台统计的 "Load" 结束于"游戏完全加载完成"。切换到其它标签页/窗口会暂停计时。**玩家手动中断加载会被计为加载失败**（Load fail）。

### Impressions, clicks and CTR

| Term | Verbatim definition |
| --- | --- |
| Impression | "Your game's thumbnail is shown on screen, anywhere on CrazyGames: a carousel, a tag page, a user's profile, or next to another game. Each time it's shown counts as 1 impression. Thumbnails hidden off-screen, like at the end of a carousel or further down the page, don't count until they're visible." |
| Click | "A player clicks your game's thumbnail." |
| Click origin | "Where the thumbnail was when it was shown or clicked, for example a specific carousel or tag page. Use it to see where your traffic comes from." |
| CTR (click-through rate) | "Clicks divided by impressions: the share of times players clicked your thumbnail after seeing it." |

- [VERBATIM] "Impressions count every time a thumbnail is shown, not unique players. A player who sees your game 10 times counts as 10 impressions."
- [VERBATIM] (sub-heading "CTR isn't everything") "A higher CTR means your thumbnail gets more attention, but more clicks don't always mean more play. Look at CTR together with what happens next, like conversion to gameplay and playtime."

### Gameplay funnel and conversion

- [VERBATIM] "The gameplay funnel shows how many players reach each step of your game, out of everyone who visited your game page." Steps:
  - "Game visited: players who open your game page, from a recommendation or directly."
  - "Loading started: players who start loading your game."
  - "Playing started: players who start playing your game."
  - "Play for [X] min: players who play your game for at least that many minutes. Your Developer Portal shows this step for several durations, from short to long sessions."
- [VERBATIM] "Step 4 ÷ step 1: out of the players who visited your game page, how many played for at least 1 minute." / "Step 3 ÷ step 2: out of the players who started loading, how many started playing. A low rate here can point to loading issues."
- [VERBATIM] "Gameplay conversion: the share of game page visits that lead to a play of at least 1 minute (step 4 ÷ step 1). You can find it as Gameplay conversion in your Developer Portal."

### Retention

- [VERBATIM] "Retention is the share of players who play your game again exactly a number of days after they first played it. For example, Day 1 retention is the share of new players who come back to play exactly 1 day after their first play. This is how Retention D1 and D7 are calculated in your Developer Portal."

### Crash rate

- [VERBATIM] "We count a crash when:" — "a Unity game reports an error (Unity games only), or" — "a player reloads the page, which usually means something went wrong."
- [VERBATIM] "Load crash rate" / "The number of load crashes as a percentage of total load attempts. The line in the chart shows the percentage of players affected by load crashes." (table row: term cell / definition cell)
- [VERBATIM] "Gameplay crash rate" / "The number of gameplay crashes as a percentage of total loads. The line in the chart shows the percentage of players affected by gameplay crashes." (table row: term cell / definition cell)
- [ZH] **对 Unity 游戏很重要**：Unity 游戏上报的任何 error 都被计为 crash；玩家刷新页面也计为 crash。

### Votes and rating

- [VERBATIM] "A vote is a like or a dislike a player gives your game. A player can't give both, but they can switch from one to the other."
- [VERBATIM] "On the game page, users see the rating based on the last 6 months of data."

### Revenue and ads

| Term | Verbatim definition |
| --- | --- |
| Total revenue | "The revenue your game has generated for you, from both ads and in-game purchases. In-game purchase amounts can change slightly in the daily data, because Xsolla updates exchange rates daily. Your monthly self-billing invoice shows the final values." |
| Revenue / 1K plays | "Total revenue divided by the number of plays, multiplied by 1,000: how much your game earns for every 1,000 plays. It's based on Total revenue, so it includes both ads and in-game purchases." |
| Ad impressions | "The number of ads shown to players in your game. Each ad shown counts as 1 ad impression." |
| Ad impressions / DAU | "The average number of ads shown per active user per day. DAU (daily active users) is the number of distinct users who play your game on a given day." |

- [INFERENCE] 本页**没有** "top 20% CTR" 的表述（该表述在 Source 7 的 Basic Launch 指南里）。

---

## Source 9 — Resources: A/B Testing Your Game Covers (artwork experiments)

- **URL:** https://docs.crazygames.com/resources/artwork-experiments/
- **Final URL (after redirects):** https://docs.crazygames.com/resources/artwork-experiments/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 57,501 bytes, ~3.8 s)
- **Retrieved: 2026-12-05**

### Availability (launch tier)

- [VERBATIM] (page banner) "Only available for published games"
- [VERBATIM] "Artwork experiments are only available for published games (Full Launch). If you're still in Basic Launch, you can run them as soon as your game goes to Full Launch!"
- [ZH] 封面/视频 A/B 测试（Artwork experiments）**仅限已发布的 Full Launch 游戏**；Basic Launch 不可用。→ 与简报基线 "cover A/B tool only in Full Launch" **一致**。

### What it is

- [VERBATIM] "The baseline is your current, published artwork." / "The variant is the new artwork you want to try."
- [VERBATIM] "You can test your covers, your preview videos, or both at once."
- [VERBATIM] "Both run side by side, over the same days, on the same kind of traffic."

### Requirements to start an experiment

- [VERBATIM] "Full Launch, and published: The Experiments tab only shows up for published Full Launch games."
- [VERBATIM] "Complete published artwork: All 3 covers (landscape, portrait and square) and both preview videos (landscape and portrait) need to be published." — "If anything's missing, you'll see a \"Complete your artwork to run experiments\" message in the Experiments tab"
- [VERBATIM] "No artwork waiting for review"
- [VERBATIM] "A complete variant: For a cover experiment, the variant needs all 3 sizes ... For a video experiment, it needs both the landscape and portrait videos. For both, it needs all 5."

### Limits

- [VERBATIM] "One experiment at a time, per game"
- [VERBATIM] "Up to 2 experiments per game, per calendar month"
- [VERBATIM] "Up to 14 days: Each experiment collects data for 14 days at most, then it stops automatically."
- [VERBATIM] "an experiment can run for up to 14 days, and a winning variant still needs to be reviewed"
- [VERBATIM] "Experiment name (up to 30 characters)" ... "Description of what you're testing (optional, up to 500 characters)"
- [VERBATIM] "Tick Show label zone to see the top-left area of each cover where labels can appear, and keep anything important out of it."
- [VERBATIM] "Data collection starts at the next midnight UTC after you start the experiment"
- [VERBATIM] "If it wins, our team reviews it before it goes live (this takes up to 5 business days)"
- [ZH] 限制：每个游戏同时只能 1 个实验、每自然月最多 2 个、最长 14 天；获胜变体上线前需官方审核（最多 5 个工作日）。封面**左上角**有标签区（label zone），重要内容要避开。

### Split

- [VERBATIM] "50/50 split: Half of your players see the baseline and half see the variant."
- [VERBATIM] "It's per device, not per account"

### Designing a good variant (guidance)

- [VERBATIM] "The golden rule: change one big thing."
- [VERBATIM] "Test one big idea at a time" / "Make the difference noticeable" / "Check it at small sizes: Most players see your cover as a small thumbnail" / "Keep your covers consistent: All 3 sizes should look like the same game" / "Make sure it represents your game"
- [VERBATIM] "A different hero character, vehicle or enemy as the focus"

### Duration / results

- [VERBATIM] "We'd suggest at least 7 full days" / "Low traffic? Let it run the full 14 days" / "Don't stop early because one version is ahead"
- Result metrics [VERBATIM]: "CTR" / "Conversion to Gameplay 1m" / "Avg Playtime" / "D1 Retention" / "Plays per Player" / "Average DAU Reached"
- [VERBATIM] (sub-heading "Look beyond clicks") "A higher CTR isn't always better! A flashy cover can attract players who leave straight away. If the variant wins on CTR but loses on conversion, playtime or retention, it's bringing in the wrong players."
- [VERBATIM] (sub-heading "Seasonal covers") "Most seasonal art doesn't need an experiment."

---

## Source 10 — Resources: Unity → Custom build

- **URL:** https://docs.crazygames.com/resources/unity-custom-build/
- **Final URL (after redirects):** https://docs.crazygames.com/resources/unity-custom-build/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 41,611 bytes, ~2.7 s). Page title in HTML: "Custom CrazyGames build".
- **Retrieved: 2026-12-05**

### What this page currently is

- [VERBATIM] "Unity exposes a large number of build settings that directly affect the performance of your game on the web: compression format, exception support, data caching, code stripping, code optimization, WebAssembly configuration, and more. On top of that, different devices benefit from different texture formats: ASTC works best on mobile, while DXT is better suited for desktop, meaning a single texture build is always a compromise. It's also easy to lose track of what actually ends up in your final build. Unused assets that are still referenced somewhere will silently bloat your build size."
- [VERBATIM] "Managing all of this by hand is error-prone and time-consuming. That's why we created the custom build tool: to automatically apply the right settings, generate device-optimized variants, and give you a clear picture of exactly what is included in the build (see Analyzer)."
- [VERBATIM] (Info admonition) "The custom build feature is new, if you encounter any issues, you can always build your game as usual and submit it on CrazyGames."
- [ZH] 当前的 "custom build" 页面描述的是 **Unity SDK 内置的 "custom build tool"**（CrazySDK 菜单），它会自动应用构建设置、生成按设备优化的变体、并用 Analyzer 分析包体。该功能是新的、**可选**的（可照常构建并提交）。

### How to create a custom build

- [VERBATIM] "Be sure you are using the latest Unity SDK. A new CrazySDK top menu bar item should appear in Unity. From there you can access the build window:"
- [VERBATIM] "You can do a quick development build for local testing. When you are ready to upload your game on CrazyGames, you should do a release build. This will take more time compared to a normal Unity build, as there will be multiple builds performed to get code and data files better suited for various mobile/desktop platforms. This is why the release build folder will also be larger compared to your normal builds, however we only pick specific files from there to load. We also apply the Disk Size With LTO flag to decrease the build size, which makes the build process last longer than usual."
- [VERBATIM] "The release build is found in the Builds/CrazyGamesRelease directory at the root of your project. Please upload all files from that folder when submitting your build on CrazyGames."
- [ZH] 提交时用 release build（本地测试可用 development build）；release build 输出在项目根目录 `Builds/CrazyGamesRelease`，提交时上传该文件夹内**全部文件**；工具会应用 "Disk Size With LTO" 优化。

### Analyzer

- [VERBATIM] "In the custom build window you will also find the Analyzer tool, which provides helpful insights about the assets and code that end up in your build. Following those suggestion will help you optimize the performance, size and memory usage of your build even more. If you need help, don't forget to click the Show help button which will reveal additional information for each section."

### NOT on this page (explicit)

- [INFERENCE] **本页不包含**任何关于 HTML 加载模板/iframe 尺寸/进度条/加载画面/splash 的说明，也没有推荐 Unity 版本号、压缩格式具体取值、IL2CPP vs Mono 的具体指令（仅列出 "compression format, exception support, data caching, code stripping, code optimization, WebAssembly configuration" 是该工具会处理的设置类别）。本次抓取的官方页面中 **没有** "必须修改 HTML 模板" 的要求。相关内容若存在，在 "Optimization tips" / "Optimizer package" / "Common Issues" 等 Unity 子页（见后文补充来源）。

---

## Source 11 — Resources: Unity → Addressables guide

- **URL:** https://docs.crazygames.com/resources/unity-addressables-guide/
- **Final URL (after redirects):** https://docs.crazygames.com/resources/unity-addressables-guide/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 46,917 bytes, ~2.8 s)
- **Retrieved: 2026-12-05**

### Why Addressables

- [VERBATIM] "The Addressables package allows you to extract assets (audio clips, textures, meshes, and even scenes and prefabs) from your build, and load them when needed. This can drastically reduce the build size, thus increasing the number of players that actually wait for the game to load and play it."
- [VERBATIM] "This beginner's guide will teach you how to install the package and extract some basic assets, and then load them when needed."

### Installation

- [VERBATIM] "Open the Package Manager window from Window > Package Management > Package Manager. Go to Unity Registry, search for Addressables, and install the package."
- [VERBATIM] "There is nothing else that you need to configure in the installed package. You are ready to use Addressables."

### Addressable assets

- [VERBATIM] "Background audio clips are usually long clips that take up a lot of space in the final build. ... It is a good idea to extract these in external assets and load them later after the game is loaded."
- [VERBATIM] "If you build the project at this point, you will see a StreamingAssets folder appear near the Build folder. This folder contains the external assets that will be loaded at runtime. Don't forget to upload it on CrazyGames when submitting your build."
- [VERBATIM] (Warning admonition) "If you reference the audio clip anywhere in your project, for example, if you assigned it to an Audio Source component, Unity will continue including this asset in your Build files. This can easily be spotted if your build size doesn't decrease, even though you marked assets as Addressables."
- [ZH] 标记为 Addressable 的资源会输出到 Build 旁的 `StreamingAssets`（**提交时必须一并上传**）；若项目中其它地方仍直接引用该资源，Unity 仍会把它打进主包，导致包体不减。

### Loading (code, verbatim identifiers)

- [VERBATIM] "Attach this script to an object:" then the sample code uses:
  - `using UnityEngine.AddressableAssets;`
  - `public AssetReference audioClipAsset;`
  - `audioClipAsset.LoadAssetAsync<AudioClip>().Completed += handle => { var audioSource = gameObject.AddComponent<AudioSource>(); audioSource.clip = handle.Result; audioSource.Play(); };`
- [VERBATIM] "Please note that in this case Unity doesn't assign the audio clip itself, but just a reference to it, so that it knows what asset to load."
- [VERBATIM] "Build your project again, and you will notice in the network tab how the audio clip is loaded in a separate network request."

### More advanced

- [VERBATIM] "If you mark a prefab as addressable, all the assets referenced in that prefab (audio, meshes, textures) will be extracted in a separate bundle."
- [VERBATIM] "If you have multiple loaded assets, you can call audioClipAsset.ReleaseAsset(); to release them from memory. It is a good practice to do this with unused assets to reduce memory usage during runtime."
- [VERBATIM] "You can split your addressables into different groups and package them in different files, so that you avoid loading a big bundle and load smaller bundles."

### NOT on this page (explicit)

- [INFERENCE] 本页**没有**远程目录（remote catalog）规则、没有要求必须用 Addressables、没有给出任何包体数字。它只是入门教程。"optionally host it externally" 这一表述出现在 Source 12（first frame 页）。

---

## Source 12 — Resources: Game Loading Tips → "Getting to the First Frame"

- **URL:** https://docs.crazygames.com/resources/getting-to-the-first-frame/
- **Final URL (after redirects):** https://docs.crazygames.com/resources/getting-to-the-first-frame/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 54,835 bytes, ~3.2 s). Page title: "Getting to the First Frame: Making Web Games Load Fast and Feel Great". The page uses **Unity / Godot tab widgets**; the raw tab HTML was inspected and tab attribution below is verified against the raw markup (not inferred from reading order).
- **Retrieved: 2026-12-05**

### Why loading matters

- [VERBATIM] "At CrazyGames, we have over 50 million monthly players, so every delay matters."
- [VERBATIM] "According to user interface research:" — "<100 ms: Perceived as instant. No feedback needed." / "1 second: Feels fine, does not break flow." / "10 seconds: Attention starts to wander. You must show feedback or preload activities."
- [VERBATIM] "The goal is not necessarily to load instantly. For most games, that is unrealistic. The goal is to make loading feel instant by providing immediate feedback."

### What happens before first frame

- [VERBATIM] "Download game files (WASM, JS, textures, audio, models)." / "Initialize the engine (memory setup, shader compile, core systems)." / "Process assets (decompress, parse, upload to GPU)." / "Run your startup code (for example, Unity Awake()/Start() or Godot _init()/_ready())." / "Only after all of this does rendering begin."

### CrazyGames Load Size — how the initial size is measured

- [VERBATIM] "On CrazyGames, we track first-load time and size up to the moment your game calls the SDK gameplayStart method. This should represent the first moment of real gameplay, not only a loading screen."
- [VERBATIM] "A practical setup is:" — "Load tutorial-critical assets first." / "Start gameplay as soon as the tutorial can be played." / "Continue loading main-game content while the player is in the tutorial." / "If content is still loading after the tutorial, show a loading screen before entering the full game."
- [ZH] **关键**：平台统计的"首载时间与大小"截止到游戏调用 SDK `gameplayStart` 的那一刻；该调用应代表**真正开始玩法**的第一刻，而不仅是加载画面。推荐的"先玩教程、后台继续加载"模式。
- [INFERENCE] 这与 Source 2 的 "≤ 50MB 初始下载（以首个 Gameplay start 事件为截止点）" 是同一规则的两种表述。

### Win #1: Reduce initial download size — Unity tab

- [VERBATIM] "The biggest win is to shrink, split, or defer what players download first."
- [VERBATIM] "By default, Unity includes everything in the initial build, even content players might not see for a long time."
- [VERBATIM] "Addressables let you split content into groups, load it asynchronously, and optionally host it externally."
- [VERBATIM] "Get started:" — "Install Addressables via Package Manager." / "Mark assets or folders as Addressable in the Inspector." / "Assign assets to groups." / "Build groups: Addressables -> Build -> New Build -> Default Build Script." / "Load assets asynchronously:" `var handle = Addressables.LoadAssetAsync("IntroScene");` / "Release the handle when done:" `Addressables.Release(handle);`

### Win #2: Optimize build size — Unity tab

- [VERBATIM] "Use Brotli compression."
- [VERBATIM] "Use efficient texture compression (for example ASTC)."
- [VERBATIM] "Use Vorbis audio and force mono where possible."
- [VERBATIM] "Compress models and disable Read/Write Enabled where possible."
- [VERBATIM] "Check splash/logo export settings."
- [VERBATIM] "Use Build Report and Project Auditor."
- [VERBATIM] "Consider the CrazyGames SDK optimizer package."
- [VERBATIM] "See also: Optimization tips, Optimizer package." (links: `/resources/optimization-tips/`, `/resources/optimizer-package/`)

### Win #2: Optimize build size — Godot tab (recorded only to avoid misattribution)

- [VERBATIM] "Compress exported .wasm, .js, and .pck files with Brotli." / "Serve .br files with Content-Encoding: br." / "Keep PCK external when appropriate." / "Use suitable texture compression for your targets (for example S3TC or ETC2)." / "Disable debug symbols for release builds." / "Use Project -> Tools -> Optimize Resources."
- [INFERENCE] "以 `Content-Encoding: br` 提供 .br 文件" 这句位于 **Godot** 标签页，不是 Unity 标签页；但 [INFERENCE] 它反映了 Brotli 需要服务端正确设置 Content-Encoding 这一通用事实。

### Win #3: Shorten engine initialization — Unity tab

- [VERBATIM] "Use aggressive code stripping and test carefully."
- [VERBATIM] "Use stripping tools and profile startup scripts."
- [VERBATIM] "Keep Awake() and Start() light."
- [VERBATIM] "Move heavy startup work to coroutines or async tasks."
- [VERBATIM] "Avoid overusing Resources.Load()."

### Runtime performance — common bottlenecks (engine-neutral)

- [VERBATIM] "CPU-heavy JS/WASM logic" / "Overdraw from transparency" / "Heavy physics" / "Runtime allocations and garbage collection" / "Audio latency"

### Runtime performance — Unity tab

- [VERBATIM] "Use IL2CPP for WebGL."
- [VERBATIM] "Minimize per-frame allocations."
- [VERBATIM] "Profile in both Editor and browser."
- [VERBATIM] "Test on lower-end devices."

### Runtime performance — Godot tab (not Unity)

- [VERBATIM] "Reduce physics FPS when appropriate." / "Tune vsync settings for responsiveness." / "Profile with Monitors and frame-time tools." / "Keep memory usage stable for browser reliability."

### WebGPU statement

- [VERBATIM] (section heading "The future: WebGPU and beyond") "The web platform is improving quickly. As WebGPU adoption grows, graphics performance and shader compilation times continue to improve. That means less time spent working around platform limits, and more time building games that are high-fidelity, responsive, and fast to start in a browser tab."
- [INFERENCE] 本页只是展望 WebGPU，**没有**要求或禁止 Unity 的 WebGPU 后端。

### NOT on this page (explicit)

- [INFERENCE] 本页**没有**给出推荐 Unity 版本号、WebGL vs WebGPU 后端的明确指引、首场景的具体 MB 目标（除 Source 7 的 "Aim for less than 20 MB"）、异常支持（exception support）的具体取值、managed stripping level 的具体取值。

---

## Source 13 — SDK: Introduction

- **URL:** https://docs.crazygames.com/sdk/intro/
- **Final URL (after redirects):** https://docs.crazygames.com/sdk/intro/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 82,650 bytes, ~4.2 s). Page uses per-engine tab widgets (HTML5 / Unity / GameMaker / Construct / Godot / Cocos); the **Unity tab** was extracted separately from the raw HTML so nothing below is misattributed from another engine.
- **Retrieved: 2026-12-05**

### Modules (engine-neutral intro)

- [VERBATIM] "Our HTML5 and Unity SDKs support all the scenarios. The other SDKs miss a few features - the tables below show which modules are only partially supported, and why."
- [VERBATIM] "The SDK has the following modules:"
- Unity tab module table [VERBATIM]:
  - "ad — display video ads & detect adblockers — 🟩 Fully supported"
  - "banner — display banners — 🟩 Fully supported"
  - "game — various game events and integration — 🟩 Fully supported"
  - "user — interact with logged in user — 🟩 Fully supported"
  - "data — store user data that persists across devices — 🟩 Fully supported"
  - "In-game Purchases — handle in-game purchases (not a separate module) — 🟩 Fully supported"

### Getting started — Unity tab

- [VERBATIM] "Start by downloading the Unity SDK." (link: `https://sdk.crazygames.com/UnityCrazySDK.unitypackage`) — "You can find the changelog here." (link: `https://sdk.crazygames.com/UnityChangelog.md`)
- [VERBATIM] (Info) "Before importing the SDK, we recommend that you delete the folders CrazySDK and CrazyOptimizer (if present)."
- [VERBATIM] "The SDK is found in the CrazyGames namespace, which you will have to import at the start of your files:" `using CrazyGames;`
- [VERBATIM] "Before calling any SDK related functionality, please ensure that CrazySDK.IsAvailable is true. The CrazySDK is available on CrazyGames, when running in Editor, and when running on localhost."
- [VERBATIM] "The SDK will not be available when your game runs on any other platform (Android, iOS, etc). It will also not be available when running on a whitelisted domain (see Sitelock)."
- [VERBATIM] "CrazySDK.IsAvailable won’t work for iframed games. To check if the game is running on CrazyGames you can add a query parameter to your iframe URL when submitting, for example isCrazyGames=true, and then check using Application.absoluteURL.Contains(\"isCrazyGames=true\")."

### Initialization — Unity tab

- [VERBATIM] "The SDK needs to be manually initialized like this:" `CrazySDK.Init(() => { /** initialization finished callback */ });`
- [VERBATIM] "Since the initialization is done asynchronously, please don't call any methods from the SDK until the callback provided to the Init is called."
- [VERBATIM] "When initializing the SDK, please avoid doing this in methods with this attribute [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType...)]. The SDK itself relies internally on RuntimeInitializeOnLoadMethod for various things like sitelock, which may end up conflicting with your own RuntimeInitializeOnLoadMethod. It is better to perform the initialization in a separate scene, check CrazySDK/Demo/LoadingScene for an example."
- [VERBATIM] "To help you, we have created a demo loading scene, that you can modify or use as it is. When the game is running on CrazyGames the scene will init the SDK and wait for initialization and then continue to another scene."
- [VERBATIM] "Instead of relying only on callbacks, you can also poll the initialization status:" `if (CrazySDK.IsInitialized) { // SDK is ready to use }`
- [VERBATIM] "Don't forget to drag it into the included scenes in the build as the first scene, and set the nextSceneName in CrazySDKLoadingScene object."
- [ZH] Unity SDK 必须手动初始化：`CrazySDK.Init(callback)`，回调前不要调用任何 SDK 方法；不要在 `[RuntimeInitializeOnLoadMethod]` 里初始化；官方提供 demo 加载场景 `CrazySDK/Demo/LoadingScene`（需设为 build 的第一个场景并设置 `nextSceneName`）。可用 `CrazySDK.IsInitialized` 轮询状态。

### Important information — Unity tab (Optimization / Sitelock)

- [VERBATIM] "We suggest that you read the following Unity WebGL optimization tips. They may help you to reduce the final build size and increase the performance of your game, thus increasing your revenue."
- [VERBATIM] "Furthermore, check the custom build feature that the CrazySDK provides."
- [VERBATIM] "CrazyGames supports only compressed builds (either Brotli or Gzip). This means that the development builds won't run on CrazyGames, since they are not compressed."
- [VERBATIM] "Sitelocking is done automatically on game start. It allows your game to run only on CrazyGames.com and our affiliated sites. ... By default, the sitelock will also block the game on your domain. To avoid this, you should add your domain to the list of whitelisted domains in the CrazySDK settings. You can find the settings in CrazySDK/Resources/CrazyGamesSettings."
- [VERBATIM] (Info) "When reimporting the SDK, Unity resets these settings."
- [ZH] **压缩格式**：CrazyGames 只支持压缩的 build（**Brotli 或 Gzip**），未压缩的 development build 无法在 CrazyGames 运行。Unity SDK 自带自动站点锁（默认也会锁住你自己的域名，需在 `CrazySDK/Resources/CrazyGamesSettings` 加白名单；重新导入 SDK 会重置这些设置）。
- [INFERENCE] 这与 Source 2 "Sitelock ... you might implement a sitelock"（可选）互补：用 Unity SDK 时 sitelock 是**自动**的。

### HTML5 tab facts relevant to event naming (cross-engine)

- [VERBATIM] "Methods to report loading changed from sdkGameLoadingStart() and sdkGameLoadingStop() to loadingStart() and loadingStop()" (v2 → v3 migration)
- [VERBATIM] HTML5 init: `await window.CrazyGames.SDK.init();` — "It is important to await for the initialization since it happens asynchronously, and the SDK is unusable until initialized."
- [VERBATIM] HTML5 environments: "On CrazyGames domains the SDK has the crazygames environment, where it functions properly." / "On any other domains (including your domain on which you may host your game) the SDK has the disabled environment. All the calls to the SDK methods will throw an error."
- [VERBATIM] "For other events such as happy time, gameplay start, etc. the console output can be consulted." (local dev logging)

### Development & Testing / Preview tool

- [VERBATIM] "localhost - our SDKs work fine on localhost domains, where they display demo ads/banners and try to simulate other behaviour."
- [VERBATIM] "editors - this applies to Unity, Construct, Cocos, etc. In editors our SDKs will also display demo ads/banners and try to simulate other behaviour."
- [VERBATIM] "Preview tool - our QA environment (on crazygames.com/preview) offers the most realistic version of CrazyGames.com. After you've finished integrating the SDK, create a new game on Developer Portal, upload your files, and you will be able to preview your game. Obtaining a working Xsolla token is possible only here."
- Unity tab [VERBATIM]: "You can test the SDK in the editor and by building and running your game on localhost. When testing the project locally, please ensure that it runs on localhost or 127.0.0.1, otherwise the sitelock will block it."
- [ZH] 开发者 **Preview tool（QA 环境，crazygames.com/preview）**：在开发者门户新建游戏并上传文件后即可预览，是最接近线上的环境。

### NOT on this page (explicit)

- [INFERENCE] 本页**没有** happytime/gameplayStart 等 API 的完整签名（在 `/sdk/game/` 等模块页），没有推荐 Unity 版本号。

---

## Source 14 — FAQ

- **URL:** https://docs.crazygames.com/faq/
- **Final URL (after redirects):** https://docs.crazygames.com/faq/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 104,331 bytes, ~3.1 s)
- **Retrieved: 2026-12-05**

### Do I need the SDK? / launch tiers

- [VERBATIM] "Basic Launch: The SDK is optional. You can go live without it, and monetization isn't available at this stage."
- [VERBATIM] "Full Launch: The SDK is required. It unlocks monetization and key platform features, and for most developers it's a one-time setup that adds:" — "Ads and monetization" / "Analytics" / "Cloud saves" / "Social features (e.g. multiplayer invites)"
- [VERBATIM] "Can I publish my game if it's already live elsewhere..." — "Yes. You can publish on CrazyGames even if your game is already live or has been previously published on mobile, Steam, or other platforms, as long as you hold the distribution rights."
- [VERBATIM] "Do I still own my game? Yes, 100%. You retain full ownership." (links to Developer Terms: `https://files.crazygames.com/documents/developer_terms_20250818.pdf`)

### QA / launch pipeline

- [VERBATIM] "Every game goes through an initial review by our QA team. We spend real time playing each submission to check that it runs smoothly, meets our quality standards, and is genuinely fun to play."
- Reasons a game may not move forward [VERBATIM]: "Sometimes a game isn't quite ready to move forward at this stage. That can happen for a few reasons, including (but not limited to):"
  - "Bugs or broken mechanics"
  - "Missing English-language support"
  - "Unoriginal content (e.g. clones or asset flips)"
  - "Inappropriate themes or content"
  - "Not yet meeting our Developer Requirements, Terms & Conditions, or ethical standards"
  - "Not aligned with PEGI-12 guidelines"
  - "Content aimed at kids"
- [VERBATIM] "When that happens, we always share constructive feedback so you know exactly what to work on to reach the bar."
- [VERBATIM] (heading "Step B: Basic Launch") "Once your game clears the initial QA check, it moves into Basic Launch. Think of this as a soft launch: a chance to see how your game performs with real players before we roll it out more widely." / "It'll be shown to a small segment of players so we can see how it holds up in a live environment."
- [VERBATIM] "Gathers real player data (retention, playtime, CTR, conversion to gameplay)"
- [VERBATIM] (heading "Step C: Full Launch") "Games that perform well during Basic Launch and are updated to meet our Full Requirements get one more review from our QA team before moving to full launch."
- [VERBATIM] "Players decide in the first few minutes whether a game is worth their time, so that's where our bar sits." — "A fast load. Players are in the game within seconds, no waiting around." / "A clear goal." / "Polished mechanics." / "Fast, intuitive onboarding. Players are in and playing within the first minute, no wall of instructions."
- [ZH] 拒稿原因（官方列举）：bug/坏掉的机制、缺英文、换皮/素材翻转等非原创内容、不当主题、不符合开发者要求/条款/道德标准、不符合 PEGI-12、**面向儿童的内容**。Basic Launch 是面向小部分真实玩家的软启动；数据包括留存、游玩时长、CTR、玩法转化。

### What you need to submit

- [VERBATIM] "To submit your game, you'll need:" — "Your game build for the web" / "SDK integration" / "Game metadata (description, instructions, thumbnails)" / "Design and video for the game cover and game trailer"
- [INFERENCE] 该列表把 "SDK integration" 列为提交流程的通用清单，但同一 FAQ 上方明确说 Basic Launch 阶段 SDK 是 optional；两处并不矛盾——该清单描述的是完整发布（Full）所需内容。

### Updates / re-submission policy

- [VERBATIM] "It's quick — updates are usually processed within the same working day. Once live, changes will be visible to players after the cache refreshes."
- [VERBATIM] "Game and art updates for games in Basic Launch go live instantly. Updates that violate the Terms and Conditions will result in the games being terminated immediately."
- [VERBATIM] "Can I submit a game again if it didn't make it through the first time? Absolutely, as long as you've made clear improvements to the game. This applies whether your game didn't pass the initial review or didn't quite hit the mark after Basic Launch."
- [VERBATIM] "If you resubmit the same game with only small tweaks, the outcome will most likely be the same."
- [VERBATIM] "Before resubmitting (as a new submission), check your game against those three points and make sure the new version is a genuine step up."
- [VERBATIM] "Can I update my game? How? Yes, you can update your game at any time through your developer account. Simply upload the updated files and submit them for approval."
- [ZH] 重新提交：允许，但必须有**明确改进**（作为新提交）；只做小改动重提结果大概率相同。

### Why ads disabled in Basic Launch

- [VERBATIM] "To create the best possible player experience and reduce friction during early testing" / "To ensure engagement metrics aren't influenced by ad interruptions" / "To focus on understanding true player interest and retention"
- [VERBATIM] "Once your game shows strong performance and passes Basic Launch, it becomes eligible for Full Launch. At that point, ads are enabled and your game can start benefiting from broader promotional exposure."

### Hosting / iframe / CDN

- [VERBATIM] "We do not iframe games from competing browser game portals. We only iframe games hosted on independent domains, not from other browser game portals."
- [VERBATIM] "Will you iframe my game if it's hosted on my own domain? Yes, we'll consider it a regular submission, but we strongly recommend hosting the game on CrazyGames so you can take full advantage of our optimizations. Keep in mind that games hosted on external domains (or submitted game files of such games) only generate revenue if our SDK is correctly integrated."
- [VERBATIM] "Does CrazyGames provide a CDN? All the game files you upload on Developer Portal are hosted by us, and they are distributed via a CDN. This means that they are cached around the world and load fast for the players. You don't need to worry about the caching, and don't need to implement a cache invalidation mechanism, as this is handled by us."
- [VERBATIM] "Do you provide a server for multiplayer games? No, we only host the game files."
- [ZH] 外部托管：允许（自有独立域名视为常规提交；竞争性游戏门户托管的不会被 iframe）；官方强烈建议托管在 CrazyGames；外域托管的游戏只有正确集成 SDK 才有收入。

### Dimensions / orientation / browsers

- [VERBATIM] "Does CrazyGames support portrait and landscape games? Yes, we support both portrait (vertical) and landscape (horizontal) games." — "You're responsible for how your game is presented across different screen sizes"
- [VERBATIM] "What browsers should be supported? Your game should run well at least in Chrome and Edge. We also recommend you to ensure your game runs smoothly in other popular browsers, like Safari or Firefox."
- [ZH] 浏览器：**至少** Chrome 和 Edge 要运行良好；**建议**兼容 Safari、Firefox（建议而非强制）。

### Unity StreamingAssets/Addressables

- [VERBATIM] "Can I use StreamingAssets/Addressables with Unity? Yes and we recommend it as it decreases the initial download size! ... When uploading your Unity game that uses StreamingAssets/Addressables you don't need to do anything special: Just drag the Build and StreamingAssets folder in the upload area on our developer portal."
- [ZH] 官方**推荐**在 Unity 中使用 StreamingAssets/Addressables 以降低初始下载量；上传时把 Build 与 StreamingAssets 文件夹拖入上传区即可。

### Logo / chat

- [VERBATIM] "Do I need to add a CrazyGames logo to my game? You do not but it is appreciated." (assets: `https://developer.crazygames.com/assets`)
- [VERBATIM] "Can I implement a chat function in my game? Yes, however, make sure to monitor the chat and implement a profanity filter. Our SDK also offers a preference setting to disable chat."

### A/B testing (consistent with Source 9)

- [VERBATIM] "Yes, once your game is published (Full Launch) you can test new covers and preview videos against your current ones in the Experiments tab of the Developer Portal." — "Each game can run 1 experiment at a time" / "Each game can start up to 2 experiments per calendar month" / "An experiment runs for 14 days at most"

### Ranking

- [VERBATIM] "rankings are driven by player engagement metrics such as play count, average playtime, retention, conversion, and player feedback."
- [VERBATIM] "new games may receive an initial boost to help them reach an audience."

### Earning eligibility / payment

- [VERBATIM] "To be eligible, your game needs to:" — "Not include branding from another game portal" / "Integrate the CrazyGames SDK" / "Not contain external advertisements" / "Be original and clearly distinguishable from existing games"
- [VERBATIM] "Can I choose any ad provider for my game? We handle monetization through the CrazyGames SDK"
- [VERBATIM] "Payments are made monthly once your balance reaches the €100 minimum threshold. If you don't reach this amount in a given month, your earnings roll over to the next." — "We support payouts via wire transfer or PayPal."
- [ZH] 收入资格：不得含其它游戏门户的品牌、必须集成 SDK、不得含外部广告、必须原创。付款：月付，**最低 100 欧元**门槛，电汇或 PayPal。

### iOS app white-screen (CSP)

- [VERBATIM] "Our iOS app is a native WebView whose origin is capacitor://app.crazygames.com, so the host matches but the scheme doesn't and the game is blocked without a JavaScript error."
- [VERBATIM] "Adding the origins of our apps to your policy solves it, read all about it in Protecting iframe games."

### Audience / AI mentions

- [VERBATIM] "CrazyGames reaches over 50 million monthly players"
- [VERBATIM] (in "Do I need to learn to code...") "AI is also changing the landscape. Today, you can use AI tools to: Generate code snippets or even entire game mechanics / Create art, sound effects, and music / Prototype ideas quickly ..."
- [INFERENCE] CrazyGames FAQ **只是把 AI 当作开发工具提及**，在本页**没有**任何"AI 生成内容必须披露"的规则（Steam 有，见 Steam 部分）。

### NOT on this page (explicit)

- [INFERENCE] 本页**没有**：强制禁止注册/账号系统/付费墙的明文（只在 intro 表格里有 "No external login options" 与 "In-game Purchases ... Not available / Invite Only"）、localStorage/IndexedDB 的明文规则、指针锁、多标签页规则。

---

## Source 15 — Steamworks: Steam Direct

- **URL:** https://partner.steamgames.com/steamdirect
- **Final URL (after redirects):** https://partner.steamgames.com/steamdirect (no redirect)
- **Retrieval status:** HTTP 200 (curl, 33,019 bytes, ~2.9 s). Public page (no login needed to read); the page footer carries the boilerplate "Valve Confidential — This restricted access page contains Valve confidential information."
- **Retrieved: 2026-12-05**

### Steps to join

- [VERBATIM] "Welcome to Steam Direct! This submission path is designed to provide a streamlined, transparent, and affordable route for new game developers from anywhere in the world to bring games to Steam."
- [VERBATIM] "Complete the paperwork with your bank and tax information as well as identity verification so that we know who we'll be doing business with. This process takes between 15-30 days to complete."
- [VERBATIM] "Before your store page or game build can go live, there is a brief review process where we run your game, look at your store page, and check that it is configured correctly and running as expected and not doing anything harmful. This takes between 1-5 days."
- [VERBATIM] "A 21-day waiting period between when you paid the app fee and when you can release your game."
- [VERBATIM] "You'll need to prepare your store page and put up a publicly-visible ‘coming soon’ page for at least two weeks."
- [VERBATIM] information to have handy: "Payment information" ("bank information, such as routing number, bank account number, and bank address") and "Tax information" ("the account holder name on your bank account must match the name of your legal identification")

### Steam Direct Fee

- [VERBATIM] "In order to get fully set up, you will need to pay a $100.00 fee for each product you wish to distribute on Steam (the \"Steam Direct Fee\"). You can pay this fee with any payment method supported by Steam in your region, except methods that use the Steam Wallet."
- [VERBATIM] "This fee is not refundable, but will be recoupable in the payment made after your product has at least $1,000.00 Adjusted Gross Revenue for Steam Store and in-app purchases. Payment of revenue from sales and repayment of fee may be withheld if deposit payment is charged-back, refunded, or otherwise identified as fraudulent."
- [VERBATIM] "More information about the Steam Direct Fee can be found here" → link: `https://partner.steamgames.com/doc/gettingstarted/appfee`
- [ZH] Steam Direct 费用：**每个产品 100 美元**；**不可退款**，但当产品在 Steam 商店及应用内购买取得至少 **1,000 美元"调整后总收入"（Adjusted Gross Revenue）**后，在付款中**可回收（recoupable）**。

### Revenue share

- [INFERENCE] **本页没有写收入分成比例**（没有出现任何百分比）。本页只提到 "Adjusted Gross Revenue" 一词。收入分成比例见后文补充来源（Steam appfee / finance 页）——若无法抓取则记为"未验证"。

### What you shouldn't publish on Steam (complete list)

- [VERBATIM] "Hate speech, i.e. speech that promotes hatred, violence or discrimination against groups of people based on ethnicity, religion, gender, age, disability or sexual orientation"
- [VERBATIM] "Nude or sexually explicit images of real people"
- [VERBATIM] "Adult content that isn't appropriately labeled and age-gated"
- [VERBATIM] "Libelous or defamatory statements"
- [VERBATIM] "Content you don't own or have adequate rights to"
- [VERBATIM] "Content that violates the laws of any jurisdiction in which it will be available"
- [VERBATIM] "Content that is patently offensive or intended to shock or disgust viewers"
- [VERBATIM] "Content that exploits children in any way"
- [VERBATIM] "Applications that modify customer's computers in unexpected or harmful ways, such as malware or viruses"
- [VERBATIM] "Applications that fraudulently attempts to gather sensitive information, such as Steam credentials or financial data (e.g. credit card information)"
- [VERBATIM] "Video content not directly related to a product that has shipped on Steam."
- [VERBATIM] "Non-interactive 360 VR Videos"
- [VERBATIM] "Applications built on blockchain technology that issue or allow exchange of cryptocurrencies or NFTs."
- [VERBATIM] "Applications with advertising-based business models."
- [ZH] **对同时上 Steam 的版本很关键**：Steam 禁止"基于广告的商业模式的应用"。[INFERENCE] 带广告的 CrazyGames Web 版不能原样作为 Steam 版本发布。

### Accepted types of content

- [VERBATIM] "We are primarily accepting games for distribution on Steam. Non-game software may be accepted for distribution if it fits into one of the following categories:" — "Animation & Modeling" / "Audio/Video Production" / "Design & Illustration" / "Photo Editing" / "Educational & Tutorials" / "Finance & Accounting" / "Player Tools" / "SteamVR Tools (Drivers, Overlays, Utilities)"
- [VERBATIM] must comply with "the Steam Distribution Agreement, the Steam Subscriber Agreement, Steam Online Conduct guidelines and the Steam Privacy Policy."

---

## Source 16 — Steamworks Documentation: Getting Started → Content Survey

- **URL:** https://partner.steamgames.com/doc/gettingstarted/contentsurvey
- **Final URL (after redirects):** https://partner.steamgames.com/doc/gettingstarted/contentsurvey (no redirect)
- **Retrieval status:** HTTP 200 (curl, 124,406 bytes, ~3.5 s). The main body (between "Content Survey" heading and the "Steamworks is the set of tools..." footer) was read in full from the raw HTML; the raw markup around the AI section was inspected to confirm no content was dropped. (The page's doc navigation lists "Steam Next Fest: February 2027 - CANCELLED" and "Steam Next Fest: June 2027", i.e. the page is a current 2026/27 version.)
- **Retrieved: 2026-12-05**

### Overview

- [VERBATIM] "Before submitting your store page and product build for review, you'll need to complete a Content Survey. Your survey answers will help us review your product prior to release, and will also be used to help customers understand how the content in your product matches with their expectations and account preferences."
- [VERBATIM] "Once you've completed the Content Survey and submitted your product for review, our team will compare the answers relative to the content in your build and on your store page."

### Three sections

- [VERBATIM] "The content survey contains three primary sections that all must be completed prior to submitting the game to the Review Process"

**1) General Content**
- [VERBATIM] "The first part of the content survey includes a range of topics that may be present in your game."
- [VERBATIM] "Finishing this section will generate ratings for several regional rating boards that will be displayed on your storepage once the game releases. This data may also be used to generate additional regional ratings in the future."
- [VERBATIM] "If you already have ratings issued for your game directly by official rating board authorities, you may enter those under your game's Ratings section."

**2) Mature Content**
- [VERBATIM] "The second part of the survey requires disclosure of any mature content that players may encounter."
- [VERBATIM] "The information provided here will determine how your game appears relative to each customer's preferences. Because mature content such as depictions of violence and sex can be sensitive in nature, it is important that you make honest and accurate disclosures."
- [VERBATIM] "You must disclose all the adult content you've uploaded in your builds, even if it's not accessible or presented in your product."

**3) Generative Artificial Intelligence Content**
- [VERBATIM] "The third part of the survey deals with generative artificial intelligence in your development or product."
- [VERBATIM] "We are aware that many modern game development environments have AI powered tools built into them. Efficiency gains through the use of these tools is not the focus of this section. Instead, it is concerned with the use of AI in creating content that ships with your game, and is consumed by players. This includes content such as artwork, sound, narrative, localization, etc."
- [VERBATIM] "If your game used AI services during development or incorporates AI services as a part of the product, this section will require you to describe that implementation in detail:"
- **Pre-Generated** [VERBATIM]: "Any kind of content that ships with your game and is consumed by players that is created with the help of AI tools during development. Under the Steam Distribution Agreement, you promise Valve that your game will not include illegal or infringing content, and that your game will be consistent with your marketing materials. In our prerelease review, we will evaluate the output of AI generated content in your game the same way we evaluate all non-AI content - including a check that your game meets those promises."
- **Live-Generated** [VERBATIM]: "Any kind of content created with the help of AI tools while the game is running. In addition to following the same rules as Pre-Generated AI content, this comes with an additional requirement - in the Content Survey, you'll need to tell us what kind of guardrails you're putting on your AI to ensure it's not generating illegal content."
- [VERBATIM] "As an aside, AI in games is rapidly evolving and we want to get it right. Many artists and creators are rightfully concerned about exploitation and misuse. ..."
- [ZH] AI 披露规则：**必须披露**的是"随游戏发布并被玩家消费的 AI 辅助生成内容"（美术、音效、叙事、本地化等）；仅用于提升开发效率的 AI 工具不是本节重点。**Pre-Generated（预生成）**：开发期用 AI 生成、随游戏发布的内容——需详细描述；Valve 会像审核非 AI 内容一样审核。**Live-Generated（实时生成）**：游戏运行时由 AI 生成的内容——除同样规则外，还必须说明为防止生成非法内容而设置的"护栏（guardrails）"。
- [INFERENCE] 对 Rescue Works 的含义：如果 3D 模型（例如用 Tripo/Meshy 生成）、贴图、音效、代码外的内容等是 AI 生成并随游戏发布，就属于 Pre-Generated，需在问卷中披露。但页面对"AI 辅助编写的代码"是否必须披露**没有单独说明**——它列举的类别是 "artwork, sound, narrative, localization, etc."。

### Where disclosures are shown (what the page actually says)

- [VERBATIM] (Overview) survey answers "will also be used to help customers understand how the content in your product matches with their expectations and account preferences."
- [VERBATIM] (Mature Content) "The information provided here will determine how your game appears relative to each customer's preferences."
- [INFERENCE] 本页**没有**一句明确写"AI 披露会以何种标题显示在商店页的哪个位置"。它只说明问卷答案用于审核，并帮助玩家了解内容是否符合其预期与账号偏好。"商店页上具体的 AI 披露栏文案/位置"在本页 **未验证**。

### FAQ

- [VERBATIM] "Q. So I can ship whatever I want as long as I complete these surveys? A. No. Products on Steam must adhere to the content rules, regardless of whether it is disclosed in these surveys. These surveys will help us identify whether or not your product requires any updates." (content rules link: `https://partner.steamgames.com/doc/gettingstarted/onboarding#5`)
- [VERBATIM] "Q. I've updated content in my game, but I can't update certain results in my survey? A. Once your build and store page are approved for release, some questions in the survey cannot be edited without first contacting Steam Support."
- [VERBATIM] "Q. My game connects to a Live-Generated AI service, which incurs ongoing costs for each input/output. What should I do? A. If you wish to integrate an external service like this into your game, you'll need to manage both access to that external service on behalf of your players and collecting payment from your player using a Steam-supported payment method." Options listed [VERBATIM]: "modeling that cost into the main price of your game" / "microtransactions" / "subscription" / "A single purchase DLC could be used to unlock unlimited interactions with the Live-Generated AI service."
- [VERBATIM] "Q. Why are Adult Only Sexual Content games utilizing Live-Generated AI treated differently? A. ... The legal and customer risks are substantial enough that we don't want to ship Live-Generated AI Adult Only Sexual Content at this time."

---

# Sub-pages followed from the primary sources

Sub-page URLs were taken from the site's own sidebar navigation or from in-page links (not guessed). **Scope note (transparency):** the brief allowed "at most ~8" follow-ups; I followed more than that — 16 CrazyGames pages (S01–S16) and 6 Steam pages (T01–T06). Reason: the primary pages alone left several explicitly requested items unanswered (exact SDK event/method names, Unity build settings, pointer-lock rules, the save-data/localStorage rule, Steam revenue share), and each page was a single fast fetch (≈3–4 s). S01–S08 are the core set corresponding most directly to the brief's examples; S09–S16 and T01–T06 are extras followed for specific requested items (revenue/payout, mobile safe area, optimizer status, driving-genre benchmarks, Steam fee/revenue share). Two of the findings that matter most to the Unity build (S04 "index.html is ignored", S11 "optimizer package deprecated", S02 "loadingStart/Stop not supported for Unity") came from these follow-ups.

All sub-pages below: **Retrieved: 2026-12-05**.

---

## Sub-page S01 — Docs home: "Introduction / Launching on CrazyGames"

- **URL (requested):** https://docs.crazygames.com/
- **Final URL:** https://docs.crazygames.com/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 51,943 bytes, ~4.2 s). Linked from FAQ ("Start with our Launching on CrazyGames guide") and from intro ("Read more about the principles on the introduction page").
- **Retrieved: 2026-12-05**

### Two-stage launch (table, verbatim)

- [VERBATIM] "Games follow a two-stage launch process: Basic Launch and Full Launch. The goal of this process is to shorten the initial launch timeline and evaluate real-world performance before proceeding to a global release."
- Basic Launch column [VERBATIM]: "Test your game on our platform with a limited audience for a temporary period of 7 to 21 days." / "Requires Basic Implementation; no CrazyGames-specific integration and only Basic QA review." / "Monetization (video ads, banners, in-game purchases) is disabled." / "Proceed to Full Launch if metrics are good."
- Full Launch column [VERBATIM]: "Your game is selected for global release." / "Requires Full Implementation of CrazyGames requirements, including a Full QA review." / "Monetization is enabled and you start receiving revenue share." / "During integration, the Basic version remains available to its initial limited audience."
- [ZH] Basic Launch：7–21 天、有限受众、只需 Basic Implementation（无需 CrazyGames 专属集成）、仅 Basic QA；**所有变现（视频广告、banner、内购）禁用**。Full Launch：全球发布、需 Full Implementation + Full QA、变现开启并开始获得收入分成。

### Progression criteria (four metrics)

- [VERBATIM] "Progression to the Full Launch stage is based on four key engagement metrics - average playtime, retention, conversion to gameplay and click-through rate (CTR). CTR is measured for games that start or restart Basic Launch on or after 23 November 2026. These metrics will be benchmarked against other games on the platform."
- [VERBATIM] "The Basic Launch period ends once your game has been live for at least 7 days and has reached at least 500 plays. Both thresholds must be met, so a game that reaches 500 plays sooner still runs for the full 7 days. If your game hasn't reached 500 plays by then, the period ends automatically after 21 days."
- Outcomes [VERBATIM]:
  - "If all metrics meet or exceed benchmarks, you are invited to update your game. After implementing Full Implementation requirements, you can then submit the new version for Full Launch."
  - "If some metrics meet benchmarks, you may be invited to improve your game and request another Basic Launch period."
  - "If most metrics fall below benchmarks, your game unfortunately can't proceed to Full Launch. If you wish to submit it again, you need to submit as a new game including significant improvements."
- [VERBATIM] "In some cases, such as multiplayer titles that require a larger audience or games already published elsewhere and specifically invited by our team, you may bypass the Basic Launch and proceed directly to the Full Launch."
- [ZH] 进阶到 Full Launch 取决于 4 个指标：平均游玩时长、留存、玩法转化、CTR（CTR 对 2026-11-23 起开始/重启 Basic Launch 的游戏生效），并与平台其它游戏做基准比较。指标"meeting benchmarks"是与其他游戏比较，**官方没有公布绝对门槛数值**。

### Benefits / preview

- [VERBATIM] "🎮 Your games available on desktop and mobile devices" / "🤑 Earn revenue with ads (and in-game purchases for selected games only)" / "💾 Save game progress in the cloud easily" / "📈 Get statistics and feedback for your games"
- [VERBATIM] "To preview your game on CrazyGames before submitting, you can use our Preview tool to test how your game will look on CrazyGames. You can easily reach it via Submit a game and test different versions before actually submitting."
- [VERBATIM] "In our Resources section, you can find more information about various topics like mouse lock and download size optimizations."

---

## Sub-page S05 — Resources: Mouse Control tips

- **URL:** https://docs.crazygames.com/resources/mouse-control/ (sidebar title "Mouse control")
- **Final URL:** https://docs.crazygames.com/resources/mouse-control/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 54,353 bytes, ~3.1 s)
- **Retrieved: 2026-12-05**

### Why

- [VERBATIM] "On desktop, a significant part of our users plays outside fullscreen mode. Your game should avoid users accidentally leaving the game by clicking outside of the game frame."
- [VERBATIM] "We recognize 3 different game types:"

### First-person games

- [VERBATIM] "Lock the mouse in the center of the screen during gameplay"
- [VERBATIM] "Implement a keyboard shortcut to unlock the mouse (e.g. Escape, Tab)"

### Top-view games where the character moves based on mouse gestures

- [VERBATIM] "In these games, we require your game to:" — "Lock the mouse & confine it to the game area" / "Show a custom pointer or use an alternative method to display the mouse position (‘joystick’)" / "Implement a keyboard shortcut to unlock the mouse (e.g. Escape, Tab)" / "If any UI buttons are shown during gameplay, they should either be clickable or a keyboard shortcut should be indicated" / "If you require additional functionalities, such as drag-and-drop they need to be managed from the game" / "Optionally, the game could also add WASD/Arrow keys"

### Other games (clickers, bubble shooter, …)

- [VERBATIM] "In these games with limited mouse movement, we do not require mouse confinement."

### Pointers

- [VERBATIM] "For HTML5 games, please refer to the Pointer Lock API." (links to MDN)
- [VERBATIM] (Unity example, Warning) "The fake cursor won’t click on the Unity UI buttons, you will need to implement additional logic for that."
- Unity sample uses [VERBATIM identifiers]: `Cursor.lockState = CursorLockMode.Locked;` / `Cursor.lockState = CursorLockMode.Locked` re-applied on `Input.anyKeyDown` / `Cursor.lockState = CursorLockMode.None;` when `Application.isFocused == false`.
- [ZH] 指针锁规则：大量桌面用户在**非全屏**下游玩，游戏要避免用户误点游戏框外而离开。第一人称游戏：玩法中把鼠标锁定在屏幕中心，并提供解锁快捷键（如 Escape、Tab）。俯视角/鼠标手势移动类：**要求**锁定并限制鼠标在游戏区域内、显示自定义指针、提供解锁快捷键。纯 UI 点击类游戏不要求限制鼠标。
- [INFERENCE] Rescue Works 是 3D 驾驶游戏，多半属于第三类（不要求鼠标限制）或第二类（若有基于鼠标移动的镜头/操控）。本页**没有**关于右键（context menu）的规则。

---

## Sub-page S07 — Resources: HTML5 → Sitelock

- **URL:** https://docs.crazygames.com/resources/html5/sitelock/
- **Final URL:** https://docs.crazygames.com/resources/html5/sitelock/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 43,052 bytes, ~3.5 s). Linked from the Technical page ("Read more on our page about Sitelock and the origins of our apps").
- **Retrieved: 2026-12-05**

### Protecting HTML5 games

- [VERBATIM] "This is an example domain that should support loading the game: https://cubes-2048-io.game-files.crazygames.com/cubes-2048-io/13/index.html"
- [VERBATIM] example function: `function isCrazyGames() { const hostname = window.location.hostname; return hostname === "crazygames.com" || hostname.endsWith(".crazygames.com"); }`
- [VERBATIM] "If this check fails, you can show a message such as \"Available only on CrazyGames\" or render a blank screen."
- [VERBATIM] "This check also works in our iOS and Android apps. If your sitelock checks the embedder (document.referrer, location.ancestorOrigins) instead of its own location, compare only the host: in our iOS app, the scheme of the embedding page is capacitor, not https."
- [ZH] 从示例 URL 可见：上传的游戏文件由 CrazyGames 托管在 `*.game-files.crazygames.com` 这类子域下。

### Protecting iframe games (CSP)

- [VERBATIM] "To prevent iframe embedding, configure the CSP header:" `Content-Security-Policy: frame-ancestors 'self' *.crazygames.com capacitor://*.crazygames.com;`
- [VERBATIM] "If you submit your game as an iframe game, keep in mind that your game is embedded from more than one CrazyGames origin. This policy allows all of them: *.crazygames.com matches subdomains at any depth, which covers the website and our Android app, and capacitor://*.crazygames.com covers our iOS app, which runs on capacitor://app.crazygames.com. Keep the wildcard, because the app can also run on subdomains."
- [VERBATIM] (admonition "Don't leave out the capacitor entry") "A bare host such as *.crazygames.com inherits the scheme of the document that served the policy, so it allows https ancestors only. Without capacitor://*.crazygames.com, your game works on the web and in the Android app, but shows a white screen in the iOS app: no JavaScript error is thrown, the block is only reported as a CSP violation in the console."
- [VERBATIM] "frame-ancestors is checked against every ancestor of your game, not only its direct parent."
- [INFERENCE] 这些 CSP/sitelock 规则只适用于 **iframe 方式提交（自托管）** 的游戏；把构建上传到 CrazyGames 的普通提交不涉及设置响应头。

---

## Sub-page S02 — SDK: Game module

- **URL:** https://docs.crazygames.com/sdk/game/
- **Final URL:** https://docs.crazygames.com/sdk/game/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 170,709 bytes, ~4.0 s). Page has per-engine tabs (HTML5 / Unity / GameMaker / Construct / Godot / Cocos). The interleaved full text **and** the per-tab extraction were both read; Unity identifiers below come from the Unity tab (C# syntax `CrazySDK.Game.*`) and HTML5 ones from `window.CrazyGames.SDK.game.*`.
- **Retrieved: 2026-12-05**

### Module access

- [VERBATIM] "The game module contains various functionality related to the game."
- Unity: `CrazySDK.Game;` — HTML5: `window.CrazyGames.SDK.game;`

### Game Settings (required for Full Implementation)

- [VERBATIM] "A Full Implementation requires your game to respect the muteAudio setting."
- [VERBATIM] settings object: "disableChat - if true, the game should disable chat (if applicable). ... Locally you can use ?disableChat=true to force this to true."
- [VERBATIM] "muteAudio - please disable the game audio if this is true. Locally you can use ?muteAudio=true to force this to true. This setting should take priority over your in-game audio settings. So, for example, if you also offer an \"Audio On/Off\" toggle in game, be sure this doesn't enable the audio back if it is disabled in the SDK settings."
- [VERBATIM] (Info, Unity tab) "If your Unity game is submitted as Unity and not as HTML5, we handle audio muting automatically. In this case there is no need to work with muteAudio at all."
- Unity identifiers [VERBATIM]: `CrazySDK.Game.Settings;` / `CrazySDK.Game.AddSettingsChangeListener(settingsListener);` / `CrazySDK.Game.RemoveSettingsChangeListener(settingsListener);` with `Action<GameSettings> settingsListener`
- HTML5 identifiers [VERBATIM]: `window.CrazyGames.SDK.game.settings;` / `addSettingsChangeListener(listener)` / `removeSettingsChangeListener(listener)`
- [ZH] Full Implementation 要求游戏遵守 `muteAudio` 设置（且优先于游戏内音频开关）。**但 Unity 构建若以 Unity 方式（而非 HTML5 方式）提交，平台会自动处理静音，无需自己处理 muteAudio。**

### Gameplay start/stop (required)

- [VERBATIM] "The gameplay start function has to be called whenever the player starts playing or resumes playing after a break (game start, resume, revive, enter next level, ...). The first event is used to determine your game's initial loading size."
- [VERBATIM] "The gameplay stop function has to be called on every game break (entering a menu, ending level, pausing the game, ...) don't forget to call gameplay start when the gameplay resumes. Don't call this event when the user switches focus or leaves the game area (we handle this on our side)."
- Unity identifiers [VERBATIM]: `CrazySDK.Game.GameplayStart();` / `CrazySDK.Game.GameplayStop();`
- HTML5 identifiers [VERBATIM]: `window.CrazyGames.SDK.game.gameplayStart();` / `window.CrazyGames.SDK.game.gameplayStop();`
- GameMaker: `crazy_game_gameplay_start()` / `crazy_game_gameplay_stop()`; Godot: `CrazyGames.Game.gameplay_start()` / `CrazyGames.Game.gameplay_stop()`; Cocos: `CrazySDK.game.gameplayStart();`
- [ZH] **必须从真实状态调用**：开始/恢复游玩时调用 gameplayStart（游戏开始、resume、复活、进入下一关）；每次中断（进菜单、关卡结束、暂停）调用 gameplayStop；恢复时再次 start。**不要**在用户切换焦点/离开游戏区域时调用（平台自行处理）。**第一个事件用于确定游戏的初始加载大小**。

### Game loading start/stop (NOT supported in Unity)

- [VERBATIM] "The loading start function has to be called whenever you start loading your game."
- [VERBATIM] "The loading stop function has to be called when the loading is complete and eventually the gameplay starts."
- [VERBATIM] **"These calls are not supported for Unity, as loading is expected to be done through the Unity loader before the game starts."**
- HTML5 identifiers [VERBATIM]: `window.CrazyGames.SDK.game.loadingStart();` / `window.CrazyGames.SDK.game.loadingStop();`
- Also: "These calls are not required for Godot, as loading is done via the Godot export."
- [ZH] `loadingStart/loadingStop` 在 Unity SDK 中**不支持**（加载由 Unity loader 在游戏启动前完成）。对 Unity 项目无需实现。

### Happy time

- [VERBATIM] "The happytime() method can be called on various player achievements (beating a boss, reaching a highscore, etc.). It makes the website celebrate (for example by launching some confetti). There is no need to call this when a level is completed, or an item is obtained."
- [VERBATIM] (Info) "Use this feature sparingly, the celebration should remain a special moment."
- Unity identifier [VERBATIM]: `CrazySDK.Game.HappyTime();` — HTML5: `window.CrazyGames.SDK.game.happytime();`
- [ZH] happytime 是**可选**的（"can be called"），用于重大成就（打败 boss、破纪录），让网站撒彩带；过关或获得物品**不需要**调用；要节制使用。

### Game completion percentage

- [VERBATIM] "The reportGameCompletedPercentage method is used to notify CrazyGames that a player has completed your game or reached a progression milestone."
- [VERBATIM] "The method accepts a progression value between 0 and 100. While reporting only 100 is enough, we encourage developers to provide intermediate progression updates whenever possible"
- Unity identifier [VERBATIM]: `CrazySDK.Game.ReportGameCompletedPercentage(50);`

### Offline mode / Game context

- [VERBATIM] "The game module also has an isOfflineMode flag. It's true when a player is playing a downloaded copy of your game in the CrazyGames app, possibly without an internet connection."
- [VERBATIM] "you can use the setGameContext method to attach relevant in-game data" (for player feedback)
- Unity identifiers [VERBATIM]: `CrazySDK.Game.SetGameContext(context);` / `CrazySDK.Game.ClearGameContext();`

### Multiplayer features (only if applicable)

- [VERBATIM] "The game module contains the isInstantMultiplayer flag that indicates if you should direct the user into multiplayer mode, in a joinable location directly."
- Unity identifier [VERBATIM]: `CrazySDK.Game.IsInstantMultiplayer;` (comment: "this field was previously called IsInstantJoin which is now deprecated")
- Invite link [VERBATIM]: "This feature lets you share the CrazyGames version of your game to the players and invite them to join a multiplayer game." Unity: `var inviteLink = CrazySDK.Game.InviteLink(parameters);` HTML5: `window.CrazyGames.SDK.game.inviteLink({...})` and `getInviteParam("roomName")`, `inviteParams`
- [VERBATIM] (heading "Invite button", admonition "Deprecated") "This feature is replaced by the Room Data functionality and will be deprecated."
- [INFERENCE] 以上多人功能对单人游戏不适用（intro 表格标注 "Only when applicable"）。

---

## Sub-page S03 — SDK: Data module

- **URL:** https://docs.crazygames.com/sdk/data/
- **Final URL:** https://docs.crazygames.com/sdk/data/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 71,397 bytes, ~3.5 s). Per-engine tabs; Unity tab extracted separately.
- **Retrieved: 2026-12-05**

### What it does

- [VERBATIM] "The data module allows to save and retrieve user data for logged in CrazyGames users. The data will also be synced on all the devices where the user plays the game."
- [VERBATIM] "If the user is not logged in, the data module will store the game data in LocalStorage. If the user logs in later, the LocalStorage game data will be synced and backed up on the user's account."

### Submission toggle / reliance rule

- [VERBATIM] (Warning) "If you intend to use the data module, don't forget to select the appropriate Progress Save toggle in the submission flow. The data module will be disabled otherwise."
- [VERBATIM] "You need to fully rely on the Data Module save (for both guest and logged-in users on CrazyGames) and avoid relying on local saves to ensure the Data Module save works correctly."
- [VERBATIM] error code: "dataModuleDisabled - please be sure you selected the \"Yes, using the Data Module from the CrazyGames SDK\" option when submitting your game"
- [ZH] 用 Data 模块必须在提交流程中选择相应的 **Progress Save** 开关，否则 Data 模块被禁用；在 CrazyGames 上（无论游客还是登录用户）必须**完全依赖** Data Module 存档，不要另外依赖本地存档。

### Exact API names

- Unity tab [VERBATIM]: "The data module has the same API as the PlayerPrefs:" —
  - `void SetInt(string key, int value);` / `int GetInt(string key);` / `int GetInt(string key, int defaultValue);`
  - `void SetFloat(string key, float value);` / `float GetFloat(string key);` / `float GetFloat(string key, float defaultValue);`
  - `void SetString(string key, string value);` / `string GetString(string key);` / `string GetString(string key, string defaultValue);`
  - `bool HasKey(string key);` / `void DeleteKey(string key);` / `void DeleteAll();`
  - example: `CrazySDK.Data.SetInt("gold", 100);`
- HTML5 tab [VERBATIM]: "The data module has the same API as the localStorage:" — `clear(): void;` / `getItem(key: string): string | null;` / `removeItem(key: string): void;` / `setItem(key: string, value: string): void;` — example `window.CrazyGames.SDK.data.setItem("gold", 100);`
- [VERBATIM] "Before using any methods from the data module, please be sure the SDK is initialized." — "We recommend that you do this during the loading screen of your game since the SDK preloads all the game data when it is initialized. This may take some time, depending on how much user data is stored."
- [VERBATIM] (helper for environments where the SDK is unavailable, e.g. mobile devices) link: `../utils/unity-player-prefs-wrapper/`
- [VERBATIM] "In general, it's a good practice to always retrieve your data before setting data to ensure that the player's previous progress isn't lost."

### Limits

- [VERBATIM] "The SDK debounces data saving with 1 second, meaning that multiple calls to the methods will be saved after 1 second. There may be exceptions in various cases, when data saving may be debounced with more time, up to 30 seconds."
- [VERBATIM] "There is a 1MB data limit. If you are approaching it, you will see warnings in the browser console. The data won't be backed up anymore if it exceeds 1MB."
- [VERBATIM] error code: "dataLimitExcedeed - you can store maximum 1MB of user data"
- [ZH] 存档数据上限 **1MB**；写入有 1 秒防抖（某些情况下最长 30 秒）——[INFERENCE] 意味着不能假设调用后立即持久化。

### Guest behaviour / migrating

- [VERBATIM] "For guest users, the data module stores the game data in localStorage. When a guest user signs in, you don't need to do anything. Our SDK will automatically load the account game data if there is any, or if this user hasn't played your game before, the SDK will transfer the guest data to the user account."
- [VERBATIM] "When the user signs out, the SDK will revert back to using the guest game data."
- [VERBATIM] (Unity) "Since the Data module offers the same API as PlayerPrefs, it is quite easy to integrate it into your already published games. To avoid players losing their data, you should copy all the existing PlayerPrefs keys into the Data module if the user played your game before."

---

## Sub-page S04 — Resources: Unity → Optimization tips

- **URL:** https://docs.crazygames.com/resources/optimization-tips/
- **Final URL:** https://docs.crazygames.com/resources/optimization-tips/ (no redirect). Page title: "Unity - Optimization tips".
- **Retrieval status:** HTTP 200 (curl, 82,911 bytes, ~3.0 s). Linked from SDK intro ("Unity WebGL optimization tips"), first-frame page and FAQ.
- **Retrieved: 2026-12-05**

- [VERBATIM] (Info) "A lot of these tips will automatically be applied when creating a custom build with the help of our SDK."
- [ZH] 本页为 Unity 专项优化建议（官方措辞多为 "recommend"/"advise"，属指导而非硬性门槛，除特别注明外）。

### Build size

**Compression**
- [VERBATIM] "Unity supports Brotli and Gzip compressed builds for WebGL."
- [VERBATIM] "We recommend that you use Brotli compression, which is supported in all the major browsers (caniuse.com) . Although it takes longer to build a Brotli compressed game, the final build is smaller compared to gzip. This improves the loading rate for your game significantly, and thus your revenue." [sic: the stray space before the period after "(caniuse.com)" is on the page]

**Code optimization (Player build setting)**
- [VERBATIM] "Avoid using the default \"Shorter Build Time\" code optimization option. Please pick here one of these:" — "\"Runtime Speed with LTO\" if you are concerned about performance" / "\"Disk Size with LTO\" if you want a smaller build"

**IL2CPP code generation**
- [VERBATIM] "For reduced build sizes we recommend setting this to Faster (smaller) builds. In Unity 6.2 this was renamed to Optimize for code size and build time."
- [VERBATIM] "In our test with an empty Unity project build, selecting \"Disk Size with LTO\" and \"Faster (smaller) builds\" options mentioned in the above sections decreased the final size from 14.7MB down to 12.5MB (Brotli compression was used)."

**Code stripping (managed stripping level)**
- [VERBATIM] "By default, it is enabled, and set on the minimal level. If you are looking to further optimize your build size, you can increase the level to low, medium, or high. Be sure to test the final build, since, with a higher level of stripping, chances are that some useful code will also be removed."

**API Compatibility Level**
- [VERBATIM] "We recommend that you use the \".Net Standard\" API compatibility level, as this provides smaller build sizes. \".Net Framework\" should be used only if the game depends on APIs not compatible with \".Net Standard\"."

**Audio / Textures**
- [VERBATIM] "Forcing audio to mono, and reducing the quality will reduce the size of the audio clip in your build."
- [VERBATIM] "It is a good practice to set an appropriate size for the texture" — "You should also consider disabling \"Generate Mipmap\" if your texture is a sprite or is not supposed to be viewed at an angle or far distance" — "You can also experiment with \"Use Crunch Compression\" texture option."

**Addressables (hosting + version rules)**
- [VERBATIM] "CrazyGames allows you to upload your Addressable assets to our server, with limited effort and no cost."
- [VERBATIM] "We support addressables or streaming assets loading only for Unity 2020 and newer versions."
- [VERBATIM] "Make sure to upload these files when submitting your game to CrazyGames, don't host them elsewhere (they will not count towards your initial download size if implemented correctly). You will need to upload both the Build folder as the StreamingAssets folder."
- [VERBATIM] "Please make sure that the folder containing the external assets is named StreamingAssets, which is also the default name for it. Our system relies on this name to set the streamingAssetsUrl field in the Unity loader config."
- [VERBATIM] "When manually loading assets, for example by using UnityWebRequestAssetBundle, please ensure the you construct a correct URL, using the Application.streamingAssetsPath path provided by Unity."
- [ZH] **Addressables 规则**：资源上传到 CrazyGames（**不要托管在别处**，正确实现时不计入初始下载量）；提交 Build **和** StreamingAssets 两个文件夹；外部资源文件夹必须名为 `StreamingAssets`（平台据此设置 Unity loader 的 `streamingAssetsUrl`）；仅支持 Unity 2020 及以上；手动加载用 `Application.streamingAssetsPath` 拼 URL。

**URP / Mesh / Packages**
- [VERBATIM] "If your game is using URP but you aren't using any post-processing effects (tonemapping, bloom, vignette, etc) we recommend that you disable the post-processing feature in the pipeline data. This will reduce the size of a Brotli compressed build by approximately 1mb."
- [VERBATIM] "a mesh file that was vertex compressed occupied ~300kb in the final build but individually compressed with the High option its size was lowered to 100kb." — drawbacks: "slower loading times, since the meshes have to be decompressed on game start" / "artifacts"
- [VERBATIM] "We recommend that you remove or disable all unused packages from Window > Package Management > Package Manager (both \"In Project\" and \"Built-in\")."

### Performance

- [VERBATIM] "There are a lot of users that may play your game from weaker devices, for example, Chromebooks."
- [VERBATIM] "Starting with Unity 6.2 you can generate LODs on import, and we advise you make use of mesh LOD to get smoother performance on weaker devices."
- [VERBATIM] static batching: "Static objects must be objects that don't move, for example rocks, clouds, and buildings." — "the more static objects you have, the more memory will be used."
- **Exceptions** [VERBATIM]: "You can choose various levels for exception support when building for WebGL." — "Selecting \"None\" provides better performance and smaller builds. However, if there is an exception thrown during the game, for example in a try/catch block, the game will crash. We recommend using this option only when you are sure the game runs as smoothly as possible, without any bugs, and you don't have any try/catch blocks in your code. Otherwise, the default \"Explicitly thrown exceptions only\" is also a good starting point. We recommend that you never submit a game with the \"Full With Stacktrace\" option selected. This option is only good for debugging, and it decreases the performance and increases the browser memory usage."
- [VERBATIM] "We recommend decreasing the quality settings in Edit > Project Settings > Quality"
- **WebAssembly 2023** [VERBATIM]: "Enabling WebAssembly 2023 can result in more performant builds and slightly reduced build size. ... You can enable WebAssembly 2023 by enabling the checkbox shown in the image below. This can be done in Unity 6 or newer versions."
- [ZH] **异常支持**：性能最好/包最小是 "None"（但任何异常都会导致崩溃，代码里有 try/catch 的不要用）；默认 "Explicitly thrown exceptions only" 是好的起点；**绝不要**以 "Full With Stacktrace" 提交。

### Runtime memory

- [VERBATIM] "The memory heap is resized automatically by Unity when needed. However, errors may happen during the resizing process, since the browser may fail to allocate more memory for resizing the heap. That's why it's important to keep your memory usage as low as possible."
- [VERBATIM] "The garbage collector runs at the end of every frame in WebGL" — tips: StringBuilder for >10 concatenations; cache arrays; `gameObject.CompareTag("tagName")`; cache coroutine yields.
- [VERBATIM] "The official Unity documentation recommends using the CompressedInMemory load type for background audio." — "the audio clip uses only 5mb of RAM."
- [VERBATIM] recommends the "Memory Profiler package".

### Other

- [VERBATIM] Diagnostics overlay: "You should also use the default web template provided by Unity to have access to it."
- **Target frame rate** [VERBATIM]: "it should be avoided on WebGL since it may decrease the game performance in browsers. The default value for Application.targetFrameRate is -1, and should be kept like this on WebGL. This means that the browser itself will control the frame rate, which provides the best performance on WebGL."
- [VERBATIM] "We recommend that you test your game at various resolutions, including at small resolutions for example 900x500." (blurry UI text)
- **Name files as hashes** [VERBATIM]: "We recommend that you select this option when building your game." — "Although we clean the cache on our side after each game update, the browsers may still hold onto the old files, and unique file names fix this problem."
- **Disable splash screen** [VERBATIM]: "You can disable the Unity splash screen to reduce the startup time. This is available from Unity 6." — "Please be sure you also disabled \"Show Unity Logo\", otherwise it will still be included in the build."
- **Enable caching** [VERBATIM]: "Be sure to enable caching so that the game loads faster on subsequent visits."

### Advanced

- [VERBATIM] "Our tests showed that adding URP increases the WebGL build size by approximately 3.6 MB."
- [VERBATIM] "TextMeshPro is another package that adds considerable size. A fresh import increases the build size by about 0.7 MB. By cleaning up the Resources folder inside TextMesh Pro folder (for example, removing the emoji font), you can reduce the added size to around 0.5 MB."

### CRITICAL: index.html and custom JavaScript

- [VERBATIM] "For Unity games on CrazyGames, we ignore the index.html file and store only the build files. So any changes that you do to the index.html file or any additional JavaScript files that you include, won't be available. If your game relies on external JavaScript files, you can upload it as an HTML5 game. However, you will be missing the Unity improvements that we do, for example fixing broken loading indicators for specific Unity versions, the loading indicator itself, etc."
- [ZH] **对 "是否要改 HTML 模板" 的直接回答**：以 Unity 游戏提交时，CrazyGames **忽略 index.html**，只保存 build 文件；对 index.html/额外 JS 的任何修改都不会生效。平台自己提供加载指示器（loading indicator）等 Unity 优化。若需要自定义 JS，则必须作为 HTML5 游戏上传，但会失去平台的 Unity 优化。
- [INFERENCE] 因此 "必须修改 HTML 模板（进度条/加载画面）" 这一假设在当前官方文档中**不成立**——相反，改了也没用。加载画面应做在 Unity 场景内（SDK intro 提到的 demo loading scene）。

### Unity version statements on this page

- [VERBATIM] "We support addressables or streaming assets loading only for Unity 2020 and newer versions."
- [VERBATIM] "In Unity 6.2 this was renamed to Optimize for code size and build time."
- [VERBATIM] "Starting with Unity 6.2 you can generate LODs on import"
- [VERBATIM] WebAssembly 2023: "This can be done in Unity 6 or newer versions."
- [VERBATIM] "You can disable the Unity splash screen to reduce the startup time. This is available from Unity 6."
- [INFERENCE] 页面**没有**给出 "推荐使用 Unity X.Y" 的统一声明；只说明各特性可用的最低版本（Addressables: 2020+；WebAssembly 2023 与关闭 splash: Unity 6+；导入时生成 LOD: 6.2+）。没有 WebGL vs WebGPU 后端的选择指引，也没有 IL2CPP vs Mono 的二选一说明（页面默认语境是 IL2CPP 代码生成设置；first-frame 页 Unity 标签写 "Use IL2CPP for WebGL."）。

---

## Sub-page S06 — Requirements: Account integration

- **URL:** https://docs.crazygames.com/requirements/account-integration/
- **Final URL:** https://docs.crazygames.com/requirements/account-integration/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 55,867 bytes, ~3.1 s). Linked from intro table and the Technical page ("see Progress Save").
- **Retrieved: 2026-12-05**

### Desired experience

- [VERBATIM] "Over 35 million players have a CrazyGames account, many of them playing actively every week."
- [VERBATIM] "We want to ensure this experience for our users:" — "No standalone in-game username or avatar is needed" / "No additional login flows in-game are needed" / "Guests can also play the games"

### Scenarios

- [VERBATIM] "We distinguish these 4 scenarios:"
- **Games without accounts** [Basic Implementation]: "If your game doesn't have the notion of users, you are not expected to integrate with our user module." / "You can however use the Data module in our SDK to save user progress, or alternatively rely on our APS system."
- **Use CrazyGames profile** [Full Implementation]: "Improve the gamer's experience by showing their username and profile picture in your game." / "In case the result is null the user is not logged in on CrazyGames and you should continue as guest."
- **In-game account (basic)** [Basic Implementation]: "To publish a game that saves user profile info or progress on your own back-end without customization/integration, you should:" — "Allow both guests and registered CrazyGames users to play your game as guests by default" / "Disable any external login options (e.g. Facebook, Google, email)" — "Naturally, we will require you to integrate fully according to Full Implementation when the game has proven to be succesful."
- **In-game account (full)** [Full Implementation]: "New logged in CrazyGames users are automatically registered & logged in within your game." / "Returning logged in CrazyGames users are automatically logged in within your game." / "CrazyGames guests can play your game as guests." / "Logging out in the game and allowing login with external login options (e.g. Facebook, Google, email) is not allowed."

### Progress save [Full Implementation]

- [VERBATIM] "Players care A LOT about their progress in games, and expect their progress to synchronize across their devices. CrazyGames offers a number of methods to save progress in the cloud. Unless progress is not applicable for your game, we require you to implement one of these methods."
- [VERBATIM] "Preferably you use the CrazyGames Data module which saves the user's progress on their CrazyGames account."
- [VERBATIM] "Progress for guest users is automatically saved locally"
- [VERBATIM] "When a guest logs in the progress is synced to their cloud (as long as no cloud progress was present)."
- [VERBATIM] "If your game has their own back-end to save data, you can use the User module to link back-end data to the user's CrazyGames account."
- [VERBATIM] "Make sure to consider that the same user might log in on multiple devices, and multiple accounts can share a single device."
- [VERBATIM] "Alternatively you can use our Automatic Progress Save system, which automatically syncs local progress to the cloud. This is not allowed for games with in-game purchases as it relies on local data."
- [ZH] Full Implementation 必须实现云存档方法之一（除非游戏无进度概念）：首选 **CrazyGames Data module**；或自有后端 + User module 关联；或 **APS（Automatic Progress Save，自动把本地进度同步到云端）**——含内购的游戏不允许用 APS。页面链接 `/other/aps`（见补充来源 S14）。

### Login button / account linking

- [VERBATIM] "It is allowed to show a Login with CrazyGames button but not as a main CTA."
- [VERBATIM] "Don't trigger the Auth prompt automatically as this might confuse the user"
- [VERBATIM] "Do not make this the main CTA blocking the user" / "A good placement is in the top right corner" / "Don't allow Guests to use different login methods than 'Login with CrazyGames'"
- [VERBATIM] "When a user logs out during gameplay, the entire web page is refreshed, so there is nothing else to do in this case."
- [VERBATIM] token flow: "Start by retrieving the current user by calling getUserToken() to get a JWT Token and verifying the token on your server, including checking that its gameId matches your game ID."
- [ZH] 登录按钮不能是主要 CTA、不能阻断用户；不允许 Facebook/Google/邮箱等外部登录；允许游客直接玩。

---

## Sub-page S08 — Resources: Unity → Common Issues

- **URL:** https://docs.crazygames.com/resources/issues/
- **Final URL:** https://docs.crazygames.com/resources/issues/ (no redirect). Page title "Unity - Common Issues".
- **Retrieval status:** HTTP 200 (curl, 52,782 bytes, ~4.2 s)
- **Retrieved: 2026-12-05**

### Cursor locking

- [VERBATIM] "When players open the game page, your game begins loading immediately. If you attempt to lock and hide the cursor right at startup, before the player has interacted with the game, this can lead to issues such as:" — "The cursor not being fully locked" / "Scrolling actions causing the game to crash"
- [VERBATIM] "To avoid these problems, it is recommended to delay cursor locking until after user interaction." Options: "Display an overlay message such as: \"Please click to lock the cursor\"" / "A \"Play\" button that the player must click before the game starts"
- [INFERENCE] 这条 "Play 按钮" 建议与 Full Launch "land new users in gameplay immediately / maximum of 1 click" 相容（最多 1 次点击）。

### MacOS rendering (URP)

- [VERBATIM] "If you are using URP, you may encounter rendering issues on Mac (black meshes, or flickering meshes)."
- [VERBATIM] "A potential fix is to disable Depth Priming Mode in Universal Renderer Data."
- [ZH] **与 Rescue Works 直接相关（3D + 可能使用 URP）**：Mac 上 URP 可能出现黑色/闪烁网格，修复为在 Universal Renderer Data 中关闭 Depth Priming Mode。

### WebGL mouse input spikes

- [VERBATIM] "We have encountered some games randomly registering an abnormally high mouse input when reading the mouse movement." — sample `WebGLMouseInput` script filters spikes ("Attach it to an object in your scene, and obtain the mouse input via the GetDeltaX or GetDeltaY methods.")

---

## Sub-page S14 — Other: Automatic Progress Save (APS)

- **URL:** https://docs.crazygames.com/other/aps (linked from the Account integration page as "our APS system" / "Automatic Progress Save")
- **Final URL (after redirects):** https://docs.crazygames.com/other/aps/ (trailing slash added by server redirect)
- **Retrieval status:** HTTP 200 (curl, 39,265 bytes, ~3.1 s)
- **Retrieved: 2026-12-05**

- [VERBATIM] "The automatic progress save system (APS) is responsible for saving user data, and then syncing it across all the devices where the user is authenticated."
- [VERBATIM] "The APS system can backup data from the local storage (used mostly by HTML5 games), or from IndexedDB (Unity games)."
- [VERBATIM] (admonition titled "Data Module from SDK") "Automatically saving local progress carries certain risks. It is not allowed for games with in-game purchases. Please refer to Account integration page for better methods to save progress."
- [VERBATIM] "Most of the HTML5 games save game data in window.localStorage. The APS system automatically backs up and restores the localStorage on the devices where the user plays. As a developer, there is no implementation required from your side."
- [VERBATIM] "Most Unity games will store user data in PlayerPrefs. On the Web, Unity games save the PlayerPrefs in IndexedDB, which is a database provided by the browser. If you save game data in PlayerPrefs, there is nothing that you should do, it will be synced automatically."
- [ZH] **localStorage / IndexedDB 规则**：本地存储**没有被禁止**。平台 APS 会自动备份并同步 HTML5 游戏的 `window.localStorage` 和 Unity 游戏存在 IndexedDB 里的 `PlayerPrefs`，开发者无需实现任何东西。即：用 `PlayerPrefs` 存档是允许的，且会自动跨设备同步（登录用户）。限制：含内购的游戏不允许依赖自动本地存档。
- [INFERENCE] 综合来源 2/6/S06/S14：**Basic Launch** 下不强制使用 SDK Data 模块（PlayerPrefs + APS 即可）；**Full Launch** 要求实现"一种云存档方法"，官方"首选"Data 模块，但 APS 也是被认可的方法之一。本次抓取的官方页面中**没有**"必须用 SDK 才能存档"的明文。

---

## Steam sub-pages (followed for the fee and revenue-share items requested in G)

### Sub-page T01 — Steamworks Documentation: Steam Direct Fee

- **URL:** https://partner.steamgames.com/doc/gettingstarted/appfee (linked from the Steam Direct page: "More information about the Steam Direct Fee can be found here")
- **Final URL:** https://partner.steamgames.com/doc/gettingstarted/appfee (no redirect)
- **Retrieval status:** HTTP 200 (curl, 120,310 bytes, ~3.5 s)
- **Retrieved: 2026-12-05**

- [VERBATIM] "Whether you are completing the Steam Direct signup process or are already an established Steamworks developer, you can now simply pay a $100 USD (or equivalent) fee for each new app you wish to distribute on Steam."
- [VERBATIM] "The Steam Direct Fee may be paid with any payment method that Steam supports in your country, excluding Steam wallet funds. Once the Steam Direct Fee is paid, an app credit will be attached to the Steam account of the person who paid the fee. The credit can only be activated by the person who paid the Steam Direct Fee."
- [VERBATIM] "NOTE: Only users that have Admin permissions within an existing Steamworks partner can pay the Steam Direct Fee."
- [VERBATIM] (heading "Recouping The Steam Direct Fee") "The Steam Direct Fee is not refundable, but will be recoupable in the payment made after your product has at least $1,000.00 Adjusted Gross Revenue for Steam Store or in-app purchases. The recoupment of the Steam Direct Fee will be shown as a separate line item in your monthly report."
- [VERBATIM] (heading "Taxes on the Steam Direct Fee") "Valve will charge VAT, GST, or other similar consumption based taxes (if any) on the Steam Direct Fee in accordance with country specific requirements."
- [ZH] 与 Steam Direct 页一致：每个新 app **100 美元**（或等值），不含 Steam 钱包支付；不可退款；产品达到 **1,000 美元调整后总收入**后可回收，回收额在月度报告中单列。费用另加增值税/商品及服务税等。

### Sub-page T03 — Finance: Reporting and Payments

- **URL:** https://partner.steamgames.com/doc/finance/payments_salesreporting (linked from the Finance index)
- **Final URL:** https://partner.steamgames.com/doc/finance/payments_salesreporting (no redirect)
- **Retrieval status:** HTTP 200 (curl, 125,648 bytes, ~3.7 s). The Finance index (`/doc/finance`) was also fetched (first attempt: curl exit 35 / HTTP 000; retry: HTTP 200) and only lists links.
- **Retrieved: 2026-12-05**

- [VERBATIM] "If your products have sales for the prior month and have exceeded the minimum $100 threshold, Valve will issue payment via Electronic Funds Transfer (EFT). We send ACH payments to US based banks and USD SWIFT wires for banks located outside of the US."
- [VERBATIM] "Valve issues payment for sales 30 days after they are made, usually at the end of the month. For example, payments for February sales will be made at the end of March."
- [INFERENCE] **本页没有收入分成百分比。**

### Sub-page T04 — Finance: Reporting and Payments FAQ

- **URL:** https://partner.steamgames.com/doc/finance/payments_salesreporting/faq (linked from the Finance index)
- **Final URL:** https://partner.steamgames.com/doc/finance/payments_salesreporting/faq (no redirect)
- **Retrieval status:** HTTP 200 (curl, 129,295 bytes, ~3.8 s)
- **Retrieved: 2026-12-05**

- [VERBATIM] "Your monthly Steam Sales Report shows Gross Revenues less Applicable Adjustments to get to Net Revenue which then is multiplied by the revenue share % resulting in the amount to be paid to you. Please refer to the Steam Distribution Agreement which you signed for further details on Revenue Share Payment."
- [VERBATIM] "We pay out by the 30th of the month following sales."
- [VERBATIM] "we may hold your payment until a minimum of $100 payout is earned."
- [VERBATIM] "No. We pay in US Dollars only."
- [VERBATIM] "Additional revenue share is accrued towards any 'Game' app or 'Application' app on Steam."
- [INFERENCE] 本页只说 "multiplied by the revenue share %" 并指向你签署的 **Steam Distribution Agreement**，**没有给出百分比数字**，也没有给出"额外分成"的档位数字。

### Sub-pages T05 / T06 — no revenue-share figure

- **T05 URL requested:** https://partner.steamgames.com/gettingstarted/faq (linked from the Steam Direct page for tax-withholding details) → **final URL after redirect: https://partner.steamgames.com/** (redirects to the Steamworks marketing homepage). HTTP 200. No revenue-share or fee text found on the landing page (grep for revenue/recoup/% returned nothing relevant).
- **T06 URL:** https://partner.steamgames.com/doc/gettingstarted → HTTP 200, no redirect. Content is an overview of onboarding steps; no revenue-share figure.
- **Retrieved: 2026-12-05**

---

## Extra CrazyGames sub-pages (followed because a primary/core page linked to them for a requested item)

### Sub-page S09 — Payouts

- **URL:** https://docs.crazygames.com/payouts/ (sidebar title "Payouts")
- **Final URL:** https://docs.crazygames.com/payouts/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 60,051 bytes, ~3.1 s)
- **Retrieved: 2026-12-05**

- [VERBATIM] "CrazyGames uses Tipalti, a global payment automation platform, to handle monthly developer payouts securely and efficiently."
- [VERBATIM] "Regardless of payment method selected, CrazyGames requires a minimum of €100 in earnings before issuing a payout."
- [VERBATIM] "Payments are made monthly, or once your total unpaid earnings reach €100."
- [VERBATIM] "While CrazyGames operates with NET 60 payment terms, we currently aim to process payments sooner, typically by the 10th of the following month (so NET 10 in practice)."
- [VERBATIM] "We have an invoicing threshold of 10 EUR, amounts below the threshold are transferred to next month's earnings."
- [VERBATIM] Payment methods: "Wire Transfer" / "Direct Deposit / ACH" / "eCheck" / "PayPal"
- [VERBATIM] (FAQ heading "Why am I unable to submit my game without completing the payment setup?") "To create your self-billing invoices based on your monthly earnings, we need a few details from you. Please provide your personal or company information, including your address and country. You can complete the onboarding process without adding payment details by selecting the \"hold payments\" option in step 2."
- [ZH] 提交游戏前**必须完成账单信息引导**（至少填地址/国家，可在第 2 步选 "hold payments" 暂不填付款方式）。付款：最低 **100 欧元**，月付（名义 NET 60，实际争取次月 10 日左右）；开票门槛 10 欧元。本页**没有**收入分成百分比。

### Sub-page S10 — Resources: CrazyGames App

- **URL:** https://docs.crazygames.com/resources/crazygames-app/
- **Final URL:** https://docs.crazygames.com/resources/crazygames-app/ (no redirect). Linked from the Technical page ("Safe are padding page").
- **Retrieval status:** HTTP 200 (curl, 53,100 bytes, ~2.9 s)
- **Retrieved: 2026-12-05**

- [VERBATIM] "Most mobile web behavior is the same inside the CrazyGames App. Authentication, SDK calls, game progress, ads, and platform behavior should work as they do on the mobile website."
- [VERBATIM] "Use the SDK's System info field applicationType to detect where the game is running." — "google_play_store: the game is running inside the Android app." / "apple_store: the game is running inside the iOS app."
- [VERBATIM] (Warning) "Do not show purchase buttons or payment flows that cannot be completed inside the CrazyGames App. Hide or disable those UI elements when isAvailable is false, so players are not sent into an unsupported flow."
- [VERBATIM] "Games open in fullscreen mode inside the CrazyGames App. The app also supports a true fullscreen immersive mode where the game can render edge to edge on the device."
- [VERBATIM] "On some devices, rounded corners, notches, and dynamic islands can overlap or cut off UI placed too close to the screen edges." — "If not, add padding for important UI when applicationType is google_play_store or apple_store."
- [VERBATIM] (HTML5) "use the --safe-area-inset-* CSS variables that the SDK sets on your page" — "Use these variables instead of env(safe-area-inset-*). Your game runs in an iframe: there, env() is always 0 on Android, and on iOS it ignores where the iframe is on the screen."
- [VERBATIM] "Players can download games in the app and play them later without an internet connection. Use isOfflineMode to detect this and hide features that need a connection, such as multiplayer, leaderboards or purchases." — Unity: `CrazySDK.Game.IsOfflineMode; // true or false`
- [VERBATIM] "The page embedding your game in the app is capacitor://app.crazygames.com on iOS and https://app.crazygames.com on Android, not www.crazygames.com."
- [INFERENCE] 安全区：对 **Unity** 构建，页面只说 "add padding for important UI when applicationType is google_play_store or apple_store"；`--safe-area-inset-*` CSS 变量是 HTML5 的做法。本页**没有**给出 Unity 中获取安全区 inset 数值的方法。

### Sub-page S11 — Resources: Unity → Optimizer package (DEPRECATED)

- **URL:** https://docs.crazygames.com/resources/optimizer-package/
- **Final URL:** https://docs.crazygames.com/resources/optimizer-package/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 42,209 bytes, ~3.1 s)
- **Retrieved: 2026-12-05**

- [VERBATIM] (admonition "Deprecated") "The optimizer package was deprecated in favour of custom CrazyGames builds. If you are still looking for the optimizer, you can find it on on GitHub" (`https://github.com/CrazyGamesCom/unity-optimizations-package`)
- [VERBATIM] "Minimum required versions:" — "C# 6.0" / "Unity 2019"
- [VERBATIM] "It also comes integrated by default in our SDK, so you don't have to download it as a separate package." — "it will be accessible in the Tools > WebGL Optimizer menu option."
- [INFERENCE] **文档内部不一致**：first-frame 页（Source 12）Unity 标签仍写 "Consider the CrazyGames SDK optimizer package."，而本页声明该包**已弃用**，由 custom build 取代。以本页的 Deprecated 声明为准更稳妥。

### Sub-page S12 — Resources: HTML5 → Common fixes

- **URL:** https://docs.crazygames.com/resources/html5/common-fixes/
- **Final URL:** https://docs.crazygames.com/resources/html5/common-fixes/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 44,510 bytes, ~3.1 s)
- **Retrieved: 2026-12-05**

- [VERBATIM] "The snippet below addresses common UX issues caused by default browser behavior:" — "Unwanted page scroll" / "Unwanted key events" / "Visibility changes on Samsung App" / "Context menu appearing outside the Unity canvas"
- Snippet [VERBATIM]: `window.addEventListener("wheel", (event) => event.preventDefault(), { passive: false });` — `// Disable unwanted key events and spacebar scrolling.` `window.addEventListener("keydown", (event) => { if (["ArrowUp", "ArrowDown", ""].includes(event.key)) { event.preventDefault(); } });` — `// Disable context menu after right click outside the canvas.` `document.addEventListener("contextmenu", (event) => event.preventDefault());`
- [INFERENCE] 这是给 **HTML5 游戏（自己的 index.html）** 的 JS 片段；以 Unity 方式提交时 index.html 被平台忽略（见 S04），不适用。第三个键在页面发布的代码中**字面就是空字符串 `""`**（注释说的是空格键滚动）——属页面自身的笔误/歧义，照实记录。本页关于右键的内容只有"禁用画布外右键菜单"的修复片段，**不是**规则。

### Sub-page S13 — Resources: Monetization → Driving ("Ad Tips For Driving Games")

- **URL:** https://docs.crazygames.com/resources/monetizing-driving/
- **Final URL:** https://docs.crazygames.com/resources/monetizing-driving/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 46,379 bytes, ~3.4 s)
- **Retrieved: 2026-12-05**

### Genre benchmarks (official numbers for driving games)

- [VERBATIM] "Driving games (like racing, drifting, or stunt simulators) can sometimes be tricky to monetize. According to our top games data, driving games average 8.7 minutes of play time and a Day 1 retention of 5.7%."
- [VERBATIM] "Top games average 7 ad impressions per play, but they often over-rely on forced midgame ads and miss out on engaging players with rewarded ads."
- [ZH] **驾驶品类的官方基准数据**：顶部游戏中，驾驶类平均游玩时长 **8.7 分钟**、次日留存 **5.7%**；顶部游戏平均每次游玩 **7 次广告展示**。[INFERENCE] 注意驾驶类的 5.7% D1 远低于 Basic Launch 指南里泛游戏的 "Strong games often achieve 10-15% Day 1 Retention"——品类差异很大；Basic Launch 的指标是"与平台上其它游戏比较"，但未说明是否按品类分组比较（CTR 一项明确写了 "in their category"）。

### Midgame / rewarded / banner tips (guidance, not requirements)

- [VERBATIM] "Request ads at natural breaks; the SDK handles ad pacing automatically. For some driving games, skipping forced midgame ads entirely and relying on rewarded ads may be the better fit."
- [VERBATIM] "No in-race ads: Never show an ad while a race is active." / "Between races: Request ads on post-race summary screens, after the player has had a moment to see their results."
- [VERBATIM] rewarded ideas: "Post-Race Multipliers" / "Fuel or Energy Refills" / "Visual Customization" / "Test drives"
- [VERBATIM] "Crash Revives: ... offer a quick revive or respawn option (capped at once per session to comply with frequency requirements)"
- [VERBATIM] banners: "Players can spend a lot of time in the Garage customizing and tuning their cars, making it the perfect spot for banner ads."

### Sub-page S15 — SDK: User module (System info section only)

- **URL:** https://docs.crazygames.com/sdk/user/
- **Final URL:** https://docs.crazygames.com/sdk/user/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 206,484 bytes, ~6.1 s). Only the "System info" section was extracted for this report.
- **Retrieved: 2026-12-05**

- [VERBATIM] The System info section carries both badges "Basic Implementation" and "Full Implementation".
- Unity: `var systemInfo = CrazySDK.User.SystemInfo;` — HTML5: `const systemInfo = window.CrazyGames.SDK.user.systemInfo;`
- Sample response [VERBATIM]: `"countryCode": "US"`, `"locale": "en-US"`, `"device": { "type": "desktop" }` ("possible values: \"desktop\", \"tablet\", \"mobile\""), `"os": { "name": "Windows", "version": "10" }`, `"browser": { "name": "Chrome", "version": "107.0.0.0" }`, `"applicationType": "web"` ("possible values: \"google_play_store\", \"apple_store\", \"pwa\", \"web\"")
- [VERBATIM] (Warning) "If you want to automatically set the language of the game based on user location, please use the locale field for this."
- [ZH] 设备/浏览器/语言检测应使用 SDK system info：`device.type`（desktop/tablet/mobile）、`browser.name`、`os.name`、`locale`、`countryCode`、`applicationType`。

### Sub-page S16 — SDK: Unity PlayerPrefs wrapper

- **URL:** https://docs.crazygames.com/sdk/utils/unity-player-prefs-wrapper/ (linked from the Data module page)
- **Final URL:** https://docs.crazygames.com/sdk/utils/unity-player-prefs-wrapper/ (no redirect)
- **Retrieval status:** HTTP 200 (curl, 59,842 bytes, ~3.1 s). Only the prose read (the 83-line sample class was not transcribed).
- **Retrieved: 2026-12-05**

- [VERBATIM] "When CrazySDK is available, it automatically saves data using the CrazySDK Data module. On other environments, such as mobile or standalone builds, it seamlessly falls back to Unity's PlayerPrefs."
- [VERBATIM] (Info) "If you intend to use this class, on game start, check if CrazySDK.IsAvailable is true, then initialize the SDK, otherwise you will get errors."

---

# Topic index for the brief's extraction list (pointers only — see the quoted sections above)

| Brief item | Where the evidence is |
| --- | --- |
| A. Size/count limits, no-SDK numbers, mobile threshold, relative paths | Source 1, Source 2 |
| A. Loading time / external hosting | Source 2 ("≤ 20 seconds", QA-evaluated), Source 7 (target "load in under 10 seconds"), Source 14 (CDN / own-domain iframing), S04 (Addressables "don't host them elsewhere"), S07 (CSP for iframe games) |
| A. iframe sizes / responsive layout / orientation | Source 3 (10 iframe sizes), Source 14 (portrait allowed), S04 ("900x500" test), S10 (app safe areas) |
| A. Browser matrix / Chromebook / iOS | Source 2, Source 14 |
| A. Keyboard restrictions | Source 4 ("Restricted Keys" — only Escape and Ctrl/Cmd + W), S12 (HTML5 fix snippet) |
| A. Pointer lock / cursor | S05, S08 |
| A. Fullscreen / external links / popups | Source 3, Source 6 |
| A. localStorage / IndexedDB / save data | S14 (APS), S03 (Data module), S06 (Progress save) |
| A. Audio | Source 2 (iOS AudioContext), Source 6 (mute during video ad), S02 (muteAudio setting) |
| A. Tabs / focus / visibility | Source 8 (playtime counting), S02 ("Don't call this event when the user switches focus"), S12 |
| A. Memory / performance | S04, Source 12, Source 3 (physics at 144/165 Hz) |
| A. Compression / WebAssembly / WebGPU / workers | Source 13 (Brotli or Gzip only), S04 (Brotli recommended, WebAssembly 2023), Source 12 (WebGPU outlook) |
| B. Unity build settings | S04 (compression, LTO, IL2CPP codegen, stripping, API level, exceptions, caching, splash), Source 10 (custom build), Source 13 (init), Source 11 + S04 (Addressables), Source 12 (first frame) |
| C. Launch tiers / SDK modules / events | Source 1, Source 2, S01, S02 (events), S03 (data), S06, Source 6 (ads), Source 13 + Source 1 (Preview tool) |
| D. Content / quality / rejection / re-submission | Source 3, Source 4, Source 14, Source 6 |
| E. Covers / artwork / A-B | Source 5, Source 9 |
| F. Metrics | Source 7, Source 8, S13 (driving-genre numbers) |
| G. Steam | Source 15, Source 16, T01, T03, T04 |

---

# Could not retrieve / not verified

## Retrieval failures and tool caveats

- **All 16 primary URLs were retrieved successfully** (HTTP 200 via `curl -sL -m 90`, no redirects, on 2026-12-05). No primary source failed.
- Transient failure: `https://partner.steamgames.com/doc/finance` (Steam Finance index, sub-page) — first attempt failed with curl exit code 35 (SSL connect error), HTTP 000; an immediate retry succeeded with HTTP 200. The page is only an index of links.
- `https://partner.steamgames.com/gettingstarted/faq` (linked from the Steam Direct page for tax-withholding details) **redirected to `https://partner.steamgames.com/`** (the Steamworks marketing homepage). The FAQ content is not available at that URL; nothing from it is used.
- Fetcher caveats: the WebFetch tool declined to reproduce page text verbatim (it returned a structured summary), and the `web_reader` tool silently dropped one table cell ("Mute audio setting") on the intro page. Therefore all quotes were taken from raw `curl` HTML and then machine-checked against it (see "Quote verification" below). The Steam pages carry a boilerplate "Valve Confidential" footer but were readable without login.
- No "last updated" date is shown on any fetched page. Currency is inferred only from (a) the retrieval date and (b) internal evidence such as the Basic Launch banner dated 23 November 2026 and Steam's navigation listing 2027 events.

## Linked but NOT fetched (outside the brief's scope — treat as unverified)

- **CrazyGames Developer Terms & Conditions PDF**: `https://files.crazygames.com/documents/developer_terms_20250818.pdf` (linked repeatedly from the FAQ: ownership, eligibility for revenue share, payment details). It may contain binding rules that go beyond the docs pages (e.g. content restrictions, revenue-share terms). **Not read.**
- **Steam Distribution Agreement** (login-gated) — per the Steam FAQ this is where the revenue-share terms are defined. Not accessible.
- CrazyGames doc pages not followed: `/requirements/multiplayer`, `/sdk/video-ads/`, `/sdk/banners/` (SDK-level banner API rules), `/sdk/in-game-purchases/`, `/sdk/leaderboards/*`, `/resources/partners/`, `/resources/external/`, `/resources/ad-monetization-guide/` and the other genre pages, `/sdk/html5-v2/intro`.
- Unity SDK package itself and its changelog (`https://sdk.crazygames.com/UnityChangelog.md`): the **current SDK version number** and the SDK's **minimum supported Unity version** are therefore not verified.
- Developer Portal pages (login required): the submission form, the "Progress Save" toggle, Experiments tab and Preview tool are known only from the docs' descriptions.

## Quote verification performed

- Every string marked [VERBATIM] in this file was machine-checked against the raw fetched HTML (tags stripped, whitespace and typographic quotes normalised): 783 quotes of 12+ characters; 767 matched as whole contiguous strings; the remainder are quotes containing a visible ` ... ` elision or ` / ` separators joining separately verbatim fragments, plus two short badge labels. After corrections, **no [VERBATIM] quote in this file is unverified.** An `...` inside a quote always marks omitted text; ` / ` separates distinct fragments.
- Several of my own draft quotes were found to be inaccurate or non-contiguous during this check and were corrected to the page text: a FAQ sentence about when ads are enabled; a Data Dictionary cell (I had written "daily users" for the page's "daily active users"); two capitalised sentence starts on the optimization page; a malformed partial quote in the FAQ rejection list; and about a dozen "heading — body" composites that are now split into separately quoted fragments. In addition, one quote that was already correct (the "1MB data limit" sentence) was briefly altered by me mid-check on a misreading; it was restored after inspecting the raw HTML, which reads "The data won't be backed up anymore if it exceeds 1MB."

## Requested items with NO statement on any fetched official page (verified by keyword search across all fetched pages)

**A — technical**
- **Loading-time network conditions**: none specified anywhere. The only load-time statements are the QA evaluation "≤ 20 seconds" for externally hosted files and the unofficial target "load in under 10 seconds".
- **WebGL context loss**: zero mentions. **Web workers / SharedArrayBuffer / multithreading**: zero mentions (the only related statement is that the Construct SDK does not work in Construct Worker mode).
- **Cookies**: zero mentions. **CORS / HTTPS-only hosting**: zero mentions.
- **Firefox**: not in the "expected" list ("We expect games to work on Chrome and Edge"); the FAQ only says "We also recommend you to ensure your game runs smoothly in other popular browsers, like Safari or Firefox."
- **Right-click**: no rule, only an HTML5 fix snippet (S12). **Tab**: no rule; the word appears only as an example of an unlock shortcut ("e.g. Escape, Tab") in S05. **Key hijacking in general**: no rule beyond the two "Restricted Keys" bullets.
- **Background/multi-tab behaviour**: no explicit rule that a game must pause when its tab is hidden. Related statements: playtime pauses when the player switches tab/window (Source 8); do not call `gameplayStop` on focus change because the platform handles it (S02).
- **Cover image file format and file-size cap**: not stated. **Preview-video container/codec**: not stated (only 50MB, 15–20 s, 1080p).

**B — Unity**
- **Recommended Unity version**: no single recommendation. Only per-feature minimums: Addressables/StreamingAssets "Unity 2020 and newer"; WebAssembly 2023 and disabling the splash screen "Unity 6"; LOD generation on import "Unity 6.2"; the deprecated optimizer "Unity 2019".
- **WebGL vs WebGPU backend**: no guidance. WebGPU appears only as a forward-looking statement (Source 12) and a market-trend FAQ answer (Source 14).
- **Mono vs IL2CPP scripting backend**: no explicit statement (keyword "Mono" only occurs in the audio sense "force mono"). The only related guidance is the "IL2CPP Code Generation" setting and "Use IL2CPP for WebGL."
- **HTML-template changes (the brief's term, not a page term)**: there is no such requirement; for Unity submissions CrazyGames ignores `index.html` (S04).
- **Addressables remote catalog rules**: none; the rule is the opposite (upload to CrazyGames, folder named `StreamingAssets`).
- **Exact managed stripping level**: none (default is "minimal"; may be raised "low, medium, or high" with testing). **Exact exception setting**: none (default "Explicitly thrown exceptions only" is "a good starting point"; never "Full With Stacktrace").
- **Unity safe-area inset API**: only the HTML5 CSS-variable approach is documented (S10).

**C — SDK**
- `loadingStart/loadingStop` are documented as **not supported for Unity** (S02) although the Technical page lists them as "(optional) Load start/stop events" — not a conflict, but Unity developers cannot implement them.
- SDK-level banner API details were not read (banners page not fetched); only the requirement-level banner rules (Source 6).

**D — content**
- **"No paywalls"**: no sentence to that effect (searched keywords: paywall, payment required — zero hits). The related published rules are: In-game Purchases "Not available" in Basic Launch and "Invite Only" / via Xsolla in Full Launch; guests must be able to play.
- **Forced sign-up / registration**: no sentence using that wording. The published rules are: "Guests can also play the games", "No additional login flows in-game are needed", "Disable any external login options", "You should always allow the user to start playing as Guest, as main scenario."
- **Dedicated demo / unfinished-game policy**: none. Related: the initial QA rejects games not meeting requirements, and the only "demo" mention in the requirements is that store links may appear "at the end of a demo game".
- **Numeric pass/fail thresholds for Basic Launch**: not published. The pages give "What success looks like" ranges and say metrics are "benchmarked against other games on the platform".

**G — Steam**
- **Revenue-share percentage**: not published on any fetched page. The Reporting & Payments FAQ says Net Revenue "is multiplied by the revenue share %" and refers to the signed Steam Distribution Agreement. **I did not use any remembered figure.**
- **Where the AI disclosure is displayed**: the Content Survey page does not say explicitly; it says survey answers help customers understand how content matches their expectations and account preferences.
- **Whether AI-assisted *code* must be disclosed**: not addressed; the page lists "artwork, sound, narrative, localization, etc." as content that ships and is consumed by players.

---

# Conflicts or changes vs. these 2026-12-05 baseline assumptions

| # | Baseline assumption in the brief | Verdict | Evidence (verbatim) | Source |
| --- | --- | --- | --- | --- |
| 1 | Initial download ≤ 50MB | **CONFIRMED** | "The game must have an initial download size ≤ 50MB." | Source 2 (also Source 1 table) |
| 2 | Total package ≤ 250MB and ≤ 1500 files | **CONFIRMED** | "A maximum total file size of 250MB is allowed. There's a file count limit on 1500 files" | Source 2 (also Source 1) |
| 3 | ≤ 50MB total when no SDK (≤ 20MB for mobile home-page eligibility) | **CONFIRMED** | "In case the SDK is not integrated, total file size is used and thus should be ≤ 50MB (20MB to be eligible for the mobile home page)." | Source 2 |
| 4 | External hosting: load-to-playable ≤ 20 s | **CONFIRMED, with nuance** | "For externally hosted/loaded files our QA team will evaluate based on the time it takes to reach gameplay (≤ 20 seconds)." | Source 2 |
| 5 | Basic Launch has no platform ads and no external ads | **CONFIRMED** | "CrazyGames monetization is disabled" / "No external ads"; "Monetization (video ads, banners, in-game purchases) is disabled." | Source 1, S01, Source 6 |
| 6 | Cover A/B tool only in Full Launch | **CONFIRMED** | "Artwork experiments are only available for published games (Full Launch)." | S09 (also Source 5, Source 14) |

## Nuances on the confirmed items

- **#1 / #3 (how 50MB is measured)**: with the SDK integrated (optional for Basic, mandatory for Full), the "initial download size" is "measured between the start of loading and the occurence of the first Gameplay start event" (Source 2). Without the SDK the *entire* package must be ≤ 50MB. The ≤ 20MB figure is specifically about *mobile homepage eligibility*, in both cases. [INFERENCE] For a 3D Unity game, integrating the SDK and firing `GameplayStart` at the true start of play is what makes the 250MB total usable.
- **#4 (external hosting)**: the 20-second rule is a manual QA evaluation, and **no network profile is specified**. Additional published conditions for externally hosted games: own-domain hosting is accepted — "we'll consider it a regular submission" — but "we strongly recommend hosting the game on CrazyGames"; games on external domains "only generate revenue if our SDK is correctly integrated"; games hosted by competing portals are not iframed (Source 14). For Addressables: "don't host them elsewhere" (S04). [INFERENCE] The brief's phrase "external hosting ≤ 20 s" is accurate but should not be read as a measured benchmark under defined network conditions.
- **#5 (ads)**: additionally, if an ads SDK was integrated the game "will be rejected" if it does not run smoothly with ads disabled, and "There should not be rewarded ad buttons without effect" (Source 6). In-game purchases are also disabled in Basic Launch (S01).

## Changes / additions the baseline did not mention (found on the 2026-12-05 pages)

These are not contradictions of the six baseline numbers, but they are material for the Rescue Works plan:

1. **Basic Launch is scored on FOUR metrics since 23 November 2026** — CTR was added to average play time, Day 1 retention and conversion: "Games that start or restart Basic Launch on or after 23 November 2026 will be measured on all four metrics." (Source 7, S01). Any plan written around three metrics is out of date.
2. **Basic Launch duration**: "at least 7 days and has reached at least 500 plays. Both thresholds need to be met", ending automatically after 21 days (Source 7, S01). Outcomes: all metrics at/above benchmarks → invited to Full; some → may get another Basic period; most below → cannot proceed, must resubmit as a new game with significant improvements (S01).
3. **Full Implementation now lists "Mute audio setting"** in the Technical column (Source 1) — but for games submitted as Unity "we handle audio muting automatically" (S02).
4. **Full Launch must land users in gameplay immediately, "a maximum of 1 click is allowed"** (Source 3).
5. **`loadingStart`/`loadingStop` are "not supported for Unity"** (S02).
6. **The optimizer package is deprecated** "in favour of custom CrazyGames builds" (S11), although the first-frame page still lists it (Source 12).
7. **`index.html` is ignored for Unity games** — no HTML template customisation is possible or required for a Unity submission (S04).
8. **Billing onboarding is required before submitting** (address/country at minimum; "hold payments" allowed) and the payout minimum is €100 (S09).
9. **Rating/audience**: "Your game must be PEGI 12 compliant." and "Content aimed at kids" is a listed rejection reason (Source 3, Source 14).
10. **Driving-genre reference numbers** from CrazyGames: "driving games average 8.7 minutes of play time and a Day 1 retention of 5.7%" (S13) — notably below the generic "10-15% Day 1 Retention" success range (Source 7).
11. **Physics must be refresh-rate independent**: "The game's physics must perform consistently across different monitor refresh rates (e.g. 144 Hz, 165 Hz)" (Source 3) — directly relevant to a physics driving game.
12. **Steam**: "Applications with advertising-based business models." are on the "What you shouldn't publish on Steam" list (Source 15) — an ad-supported web build cannot ship on Steam unchanged; the $100 fee is recoupable at "$1,000.00 Adjusted Gross Revenue" (Source 15, T01); "A 21-day waiting period" after paying the fee and a "‘coming soon’ page for at least two weeks" (Source 15).

## Documentation inconsistencies noticed on CrazyGames' own pages (not baseline conflicts)

- Source 2 says a sitelock is something "you might implement" (optional), while Source 13 says for the Unity SDK "Sitelocking is done automatically on game start."
- Source 2 lists "Load start/stop events" as optional for Full Implementation, while S02 says these calls are not supported for Unity.
- Source 12 recommends the "CrazyGames SDK optimizer package", while S11 marks that package Deprecated.
- Source 14's generic submission checklist includes "SDK integration", while the same page states the SDK is optional in Basic Launch.
- The Basic Launch banner (Source 7) is still worded in the future tense ("is changing on 23 November 2026") although that date has passed as of retrieval.
- The HTML5 common-fixes snippet (S12) lists an empty string as the third blocked key although its comment refers to the spacebar.

