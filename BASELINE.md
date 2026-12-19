# BASELINE — Rescue Works（任务 T00，2026-12-18）

仓库：https://github.com/Rapen-Z/rescue-works（公开）。本文记录首次推送时的基线；之后的状态以 `PROJECT_STATUS.md` 为准。

T00 的交付物：工程盘点、备份记录、仓库 / 分支 / SHA、构建交付与检查结果。**本任务只保存，不新增功能。** 详细数据见 `evidence/T00/inventory.json`。

## 1. 工程与版本控制

| 项 | 值 |
|---|---|
| 工作目录 | `~/Downloads/zcode数据/Rescue Works` |
| 引擎 | Unity **6000.3.30f1 LTS**（arm64）+ WebGL Build Support；`/Applications/Unity/Hub/Editor/6000.3.30f1/` |
| 包 | URP 17.3.0、uGUI 2.0.0（含 TextMeshPro）、Test Framework 1.6.0；传递依赖（Burst 1.8.31、Collections 2.7.1、Mathematics 1.3.3、ShaderGraph 17.3.0 等）锁定在 `unity/RescueWorks/Packages/packages-lock.json` |
| 其他工具 | Python 3.9（标准库）、headless Chrome 158（浏览器测试）、Blender 5.2.5 LTS（已安装，P0 未产出）。Meshy / Tripo 插件未在工程中使用，付费额度未消耗 |
| 仓库 | 本地 Git 2.54.0，新建于本任务（此前没有版本控制） |
| 分支 | `main` |
| 基线提交 | `ffcef990f7a241f404855e6f1d1c297d772ec5d4` — T00: baseline（根提交；标签 `t00-baseline`） |
| 远端 / 推送 | **PASS** — 公开仓库 https://github.com/Rapen-Z/rescue-works（用户 2026-12-18 决定公开），`origin` = https；`main` 与标签 `t00-baseline` 已推送，远端 SHA 与本地一致（`gh api repos/Rapen-Z/rescue-works/commits/main`）。GitHub CLI 2.108.0 为官方二进制（release 校验文件与 API 摘要一致），装在 `~/.local/bin/gh`，账号已在钥匙串登录，无需弹窗授权 |

## 2. 备份

| 项 | 值 |
|---|---|
| 位置 | `~/Downloads/zcode数据/RescueWorks_backups/RescueWorks_worktree_before-git_2026-12-18.zip`（工程目录之外） |
| 大小 / 文件数 | 57,967,416 B / 1,257 个文件（git init 之前的完整工作树，含未提交文件、`release/web/`、`游戏规划/`） |
| SHA-256 | `591808beec21ef17092b9d02ff8c39130f901931c7be78f8a97c15e6a4e762be`（同名 `.sha256` 文件） |
| 不含 | `.git`、`.tools_dl/`（1.5 GB 可重新获取的安装包与缓存）、Unity `Library/Temp/Logs/UserSettings/obj`、生成物 `tools/web_probe/site/`、`.DS_Store` |

## 3. 可试玩构建（单独交付，不进 Git）

| 项 | 值 |
|---|---|
| 构建 | `release/RescueWorks_web_0.1.0_2026-12-18.zip`（`index.html` 在压缩包根目录；未压缩版本在 `release/web/`） |
| 大小 | 10,617,484 B（解压后 10,705,120 B / 5 个文件） |
| SHA-256 | `b625270c49b4989e416e8de3d8c008189bcdb449bddebb9672c4cf8abe2ecb8c`（同名 `.sha256` 文件已入库） |
| 构建报告 | `evidence/logs/build_web_20261218-194957.json`（IL2CPP、Brotli、WASM2023、无 splash） |
| 对应源码 | 基线提交 `ffcef990f7a241f404855e6f1d1c297d772ec5d4`：构建之后只改了测试与文档，运行时代码没有再动 |
| 运行 | `python3 -I tools/serve_web.py release/web --port 8765` → http://127.0.0.1:8765/ （必须由发送 `Content-Encoding: br` 的服务器托管；直接打开 `index.html` 不行） |
| 状态 | 本地验证用。**未公开部署、未提交 CrazyGames 或任何商店** |

## 4. 工程清单（基线提交内容：1157 个文件；其中盘点时暂存的原有文件 1,152 个、53,486,485 B，其余是 T00 自己的状态与证据文件）

| 内容 | 数量 / 位置 |
|---|---|
| 运行时代码 | 20 个 C# 文件 / 5,936 行（`Assets/RescueWorks/Scripts/Runtime`：`Core` 18 个、`UI` 2 个） |
| 编辑器代码 | 4 个 / 1,924 行（`Scripts/Editor`：工程引导与构建、GLB 导入、美术套件导入、MiniJSON） |
| 测试 | 4 个 / 1,522 行（`Assets/RescueWorks/Tests`：EditMode 2、PlayMode 2） |
| 关卡 | 1（`Resources/Levels/L01_cliff_rescue.json`） |
| 美术 | 19 个 Prefab（来自 V0.1 套件 19 个 GLB）、14 张 UI PNG；索引 `Assets/RescueWorks/ASSET_MANIFEST.json` |
| 工具 | `tools/` 10 个脚本（构建包装、本地服务器、浏览器冒烟、GL 探针、GLB 校验、套件准备） |
| 文档 | `docs/` 13 篇 + `docs/research/` 2 篇原始笔记；根目录 README / PROJECT_STATUS / TASK_LOG / DECISIONS / CHANGELOG / BASELINE |
| 证据 | `evidence/` 105 个文件：测试 XML、构建报告、浏览器冒烟（12 张截图）、GL 取证、阴影实验截图 |
| 用户提供的材料（未改动） | `handoff/`、`RescueWorks_Developer_Handoff.zip`、`artkit_v0.1/`、`游戏规划/`（2026-12-15 的续开发手册与分阶段包，44 个文件） |
| Unity `.meta` | `Assets/` 下 468 个条目，0 个缺 `.meta`；`Packages/manifest.json` 与 `packages-lock.json` 均在 |

## 5. 检查结果

| 检查 | 结果 |
|---|---|
| 密钥 / 令牌 | 凭据模式扫描 0 命中；关键词 3 处均已人工查看，为空字段或日志过滤语句；证据日志中没有许可证或令牌行；Unity 云服务（分析 / 内购 / 崩溃报告）在 `UnityConnectSettings` 中全部关闭 |
| 个人信息 | 文本证据里有 35 个文件带本机主目录路径（含用户名）。**公开前已替换为 `~`**（63 处，记录在 `evidence/T00/publication_scrub.json`）；提交身份用仓库级配置的 GitHub noreply 邮箱，不暴露全局 git 邮箱 |
| 大文件 | 最大 5.66 MB（`evidence/tests/iterations/playmode-7.xml`，文本）；没有需要 Git LFS 的模型 / 贴图 / 音频。构建 ZIP 按手册单独交付 |
| 许可 | 全部资产为项目自有或随 Unity 许可（TextMeshPro 的 LiberationSans 为 OFL 1.1）；记录见 `docs/ASSET_LICENSES.md`。名称商标（USPTO / WIPO）**未查**，须人工完成 |
| 用户文件 | `游戏规划/`、`handoff/`、`artkit_v0.1/` 未修改；只读引用 |

## 6. 已验证与未验证（摘要，详见 `PROJECT_STATUS.md`）

- **已验证（最终构建）**：EditMode 12/12；PlayMode 17 通过 + 1 Ignore；浏览器冒烟 19/19（Chrome 158，Apple M6，localhost）。
- **未决缺陷**：D-SHADOW-1（实时投射阴影不可见）等，见 `PROJECT_STATUS.md` 缺陷表。
- **未测**：4 GB Chromebook、Edge / Safari / Firefox、真实 CDN、触屏真机、wasm 堆内存、真实玩家。
- **阶段门**：基线内容**尚未通过任何阶段门**（G0 = T01 待做）。

## 7. 复现

```sh
cd "~/Downloads/zcode数据/Rescue Works"
tools/unity_headless.sh tests-editmode --no-quit -runTests -testPlatform EditMode -testFilter "RescueWorks.Tests" -testResults "$PWD/evidence/tests/editmode.xml"
tools/unity_headless.sh tests-playmode --no-quit -runTests -testPlatform PlayMode -testFilter "RescueWorks.Tests" -testResults "$PWD/evidence/tests/playmode.xml"
tools/unity_headless.sh build-web -executeMethod RescueWorks.Editor.BuildCommands.BuildWebRelease
python3 -I tools/serve_web.py release/web --port 8765 &
python3 -I tools/web_smoke.py "http://127.0.0.1:8765/?autotest=1" --out evidence/web_smoke/<date>_l01
```

同一时间只能运行一个 Unity 实例；一次完整构建约 1–4 分钟。本机 8766 端口属于另一个无关进程，本地服务用 8765。
