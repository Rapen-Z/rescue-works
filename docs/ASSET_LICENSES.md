# 资产授权 — Rescue Works

状态日期：2027-01-01（T06 加入 S2 阶段包的模型与图标；上次 2026-12-12）。本文件是授权记录与规则，不构成法律意见；正式发行前由用户复核（总指令要求）。

## 1. 已在项目中的资产

| 资产 | 来源 | 授权 | 备注 |
|---|---|---|---|
| 美术套件 19 GLB + 14 UI PNG + 预览图 | 交接包 `RescueWorks_ArtKit_v0.1`，由随包 `source/build_assets.py` 程序化生成（依赖 numpy / scipy / trimesh / Pillow，仅用于生成，不随构建分发） | 为本项目生成；套件声明无第三方网格、贴图包、图库照片、字体与品牌标志（套件 `docs/ASSET_LICENSES.md`）。该声明是来源记录，不是独家权利或商标清权的法律保证 | 生成脚本副本存于 `art_source/kit_v0_1/`（与套件原件 SHA-256 一致） |
| S2 阶段包美术：6 GLB（`rw_heavy_recovery_6x6`、`rw_wheel_loader_01`、`rw_bridge_deck`、`rw_support_stand`、`rw_machinery_crate`、`rw_mud_patch`）+ 5 个新 UI PNG（`icon_build`、`icon_pulley`、`icon_sound`、`icon_tension`、`icon_touch`）；包内另有 14 个与 V0.1 同名同内容的 UI PNG（哈希一致，未重复计入）、4 张特效序列帧、7 段 WAV（T07 再接入） | 阶段包 `RescueWorks_Stage_Packs_All/S2/art`（zip SHA-256 `3412efec…dae7df4`），由随包 `art/source/make_art.py` 程序化生成；包内 `assets_manifest.json` 记每个 GLB 的 SHA-256 | 包声明（`art/README.md`）：新增模型、图标、粒子、声音为本次程序化生成，无外部模型或采样；"Logo 使用环境中的 DejaVu Sans 字形渲染（未分发字体文件），正式发行需确认命名及字体/素材许可"。该声明是来源记录，不是法律保证 | 复制与哈希记录：`tools/prepare_s2_art.py` → `evidence/T06/s2_art_hashes.json`；GLB 独立解析：`evidence/T06/glb_validation_s2.json`；碰撞体与质量为本项目自定（`Art/Source/s2_physics.json`）。项目没有使用包里的 Logo 文件；若日后使用，先确认 DejaVu Sans（Bitstream Vera 许可）与命名 |
| `handoff/` 内三份文档与套件 zip | 用户提供 | 项目内部使用 | 原件未改动 |
| 地形 / 悬崖 / 安全区网格 | `TerrainBuilder`、`LevelBuilder` 运行时按关卡数据生成 | 项目自有 | 数据驱动，非外部模型 |
| Unity 6000.3.30f1 运行时与包：URP 17.3.0、uGUI 2.0.0（含 TextMeshPro）、Test Framework 1.6.0 | Unity 官方 Package Manager | Unity Personal 许可（引擎）；包随 Unity Companion License 条款（`Library/PackageCache/com.unity.ugui@*/LICENSE.md` 等） | 许可激活过程见 `DECISIONS.md` D-001 |
| TextMeshPro Essential Resources（`Assets/TextMesh Pro/`：TMP Settings、LiberationSans SDF 字体资源、TMP 着色器、EmojiOne 精灵表） | 随 uGUI 2.0 包以 unitypackage 形式提供，由 `tools/import_unitypackage.py` 解包导入 | LiberationSans 字体：SIL Open Font License 1.1（`Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt`）；EmojiOne 精灵：按 `Assets/TextMesh Pro/Sprites/EmojiOne Attribution.txt` 标注来源与许可指引 | 仅默认 SDF 字体资源用于英文 UI；游戏 UI 文本全部为 ASCII（`GameUI.cs` 无非 ASCII 字符，图标使用套件 PNG），不使用 EmojiOne 精灵；换字体须登记新授权；发行前人工复核 EmojiOne 许可条款 |
| 自定义 WebGL 页面模板 `Assets/WebGLTemplates/RescueWorks/index.html` | 本项目手写 | 项目自有 | 无第三方 JS 库、无外部请求 |

**没有**外部下载的模型、贴图包、照片、字体文件、音频或品牌标志进入仓库。**P0 没有音频资产**（场景只有 AudioListener，未实现声源）。仓库中没有密钥、账户令牌。

## 2. AI 生成内容

- V0.1 套件是**确定性脚本生成**的几何（非机器学习模型输出）；套件授权文件要求保留生成记录（`evidence/logs/artkit_hashes.json`、`glb_validation.json`）。
- 代码、关卡数据与文档由 AI 编程助手在用户指令下产出。CrazyGames 当前规则未要求披露代码辅助；**Steam 内容调查含 Generative AI 部分**，若后续使用 Meshy / Tripo 等模型生成服务，或平台规则把 AI 辅助产出纳入申报范围，提交前须如实申报（见 `docs/STEAM_RELEASE_PLAN.md`）。
- 付费生成服务（Meshy 按 Coding Plan 计费；Tripo 账号/额度未获授权）**尚未消耗**，等待用户授权。

## 3. 新资产登记规则

每项资产在 `unity/RescueWorks/Assets/RescueWorks/ASSET_MANIFEST.json` 必须有：`id`、`source`、`prefab`、面数 / 材质数、碰撞体、功能节点、`status`（planned / generated / imported / verified / rejected）、`license`、`notes`。当前 25 项均为 `imported`（19 项来自 V0.1 套件，6 项来自 S2 阶段包；`sourcePack` 与 `sha256` 字段自 2027-01-01 起记录在索引里）（导入保真由 EditMode 测试校验；美术验收未做，故不标 verified）。**授权不明的资产不进发行构建；未验证不得标 verified。**

## 4. 名称与商标

`MARKET_RESEARCH.md` §3 记录了名称查重情况（Steam / itch.io / CrazyGames / Poki / App Store / Google Play / 网页搜索均未发现同名游戏）；两个相邻用法需注意："RescueWorks" 是国际救援委员会（IRC）的生计项目名称，Stormworks: Build and Rescue 的命名模式与题材相近。**商标数据库（USPTO / WIPO）未查**——定名与任何公开提交之前必须由人工完成。

## 5. 禁止事项（对所有后续生产生效）

不复制竞品美术 / 名称 / 标语；不使用真实品牌标志与涂装；不引入无授权音乐、音效、字体；不接入未授权追踪器；不提交密钥或账户令牌。
