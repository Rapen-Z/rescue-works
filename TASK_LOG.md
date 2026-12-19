# TASK_LOG — Rescue Works

一行一个最小可交付子项。状态只用 PASS / FAIL / BLOCKED / IN_PROGRESS / NOT_RUN，并且只写实际做过的（命令与证据在对应文件里）。2026-12-18 之前的条目是按续开发手册补记的，当时还没有任务卡。

| 日期 | 任务 | 子项 / 做了什么 | 状态 | 证据 / 提交 |
|---|---|---|---|---|
| 2026-12-05 | （手册前）P0 | 交接包阅读与工具链审计：Unity CLI 1.3.0、Unity Personal 许可激活、Unity 6000.3.30f1 + WebGL 模块安装、Blender 5.2.5 LTS 安装 | PASS | `evidence/logs/unity_installer_verify_2026-12-05.log`、`DECISIONS.md` D-001 |
| 2026-12-05 | （手册前）P0 | V0.1 美术套件独立校验（19 GLB + 14 UI PNG 的哈希、面数、节点） | PASS | `evidence/logs/artkit_hashes.json`、`glb_validation.json`、`ui_png_validation.json` |
| 2026-12-05 | （手册前）P0 | 市场 / 竞品 / CrazyGames 与 Steam 规则研究（官方页面原始引用） | PASS | `docs/MARKET_RESEARCH.md`、`COMPETITOR_ANALYSIS.md`、`CRAZYGAMES_REQUIREMENTS.md`、`docs/research/` |
| 2026-12-11 | （手册前）P0 | Unity 工程（URP 17.3.0）、资产导入、EditMode / PlayMode 测试、首个 Web 构建 | PASS | `evidence/tests/vehicle-1.xml`（`iterations/`）、`evidence/logs/build_web_20261211-*.json` |
| 2026-12-12 | （手册前）P0 | 修复 URP 17.3 WebGL 空场景缺陷（`ShadowOffVariants`）；自定义页面模板；本地 Brotli 服务；浏览器冒烟 16 项通过 | PASS | `DECISIONS.md` D-003–D-006、`evidence/web_smoke/2026-12-12_l01/` |
| 2026-12-12 | （手册前）P0 | 阴影缺陷排查（13 项实验）→ 记为未决缺陷 D-SHADOW-1 | FAIL（缺陷未决，已登记） | `evidence/web_probe/`、`evidence/screenshots/editor_shadow_exp_*.png`、`docs/TEST_PLAN.md` |
| 2026-12-12 | （手册前）P0 | 设计 / 物理 / 关卡 / 技术 / 测试 / 性能 / 美术 / 授权 / Steam / 留存文档 | PASS | `docs/` |
| 2026-12-18 | （手册前）P0 | 修复 D-RESET-1：重试后钢缆绷紧拖走两车。`CableLink.Reslack` + HUD 提示；回归测试先在关闭修复时跑红 | PASS | `evidence/tests/red_retry_no_fix.xml`、`playmode-15.xml`、`DECISIONS.md` D-013 |
| 2026-12-18 | （手册前）P0 | 修复 D-HUD-2（张力条 / 损伤条恒满）与 D-HUD-3（入区后的提示、断缆提示配色） | PASS | `Hud_BarsShowTheirValues`（`playmode-15.xml`）、`evidence/web_smoke/2026-12-18_l01/07b_after_retry_solution2.png` |
| 2026-12-18 | （手册前）P0 | 最终构建 + 全量复测：EditMode 12/12、PlayMode 17 通过 + 1 Ignore、浏览器冒烟 19/19 | PASS（Ignore 的 1 项 = D-SHADOW-1） | `editmode-12.xml`、`playmode-15.xml`、`evidence/web_smoke/2026-12-18_l01/summary.json`、`build_web_20261218-194957.json` |
| 2026-12-18 | T00 | 读取续开发手册（`游戏规划/`，2026-12-15）并对齐：构建改为 ZIP + SHA-256 单独交付，不再入库 | PASS | `DECISIONS.md` D-016 |
| 2026-12-18 | T00 | 本地备份：完整工作树打包到工程目录之外，记录 SHA-256 | PASS | `RescueWorks_backups/RescueWorks_worktree_before-git_2026-12-18.zip`、`BASELINE.md` §2 |
| 2026-12-18 | T00 | 构建打包与哈希 | PASS | `release/RescueWorks_web_0.1.0_2026-12-18.zip`（SHA-256 `b625270c…ecb8c`） |
| 2026-12-18 | T00 | 工程盘点：引擎、包与锁文件、源码 / 资产 / 文档 / 证据数量、`.meta` 完整性 | PASS | `evidence/T00/inventory.json`、`BASELINE.md` §4 |
| 2026-12-18 | T00 | 密钥 / 令牌 / 个人信息 / 许可 / 大文件检查 | PASS（35 个证据文件含本机主目录路径，公开前已替换为 `~`） | `BASELINE.md` §5、`evidence/T00/publication_scrub.json` |
| 2026-12-18 | T00 | Git 基线：`git init`（`main`）、暂存 1,152 个文件（53.5 MB，无缓存 / 构建产物）、根提交打标签 `t00-baseline`；提交身份改为 GitHub noreply 邮箱 | PASS | 提交 SHA 见任务回报与 `RescueWorks_backups/T00_baseline_shas.txt` |
| 2026-12-18 | T00 | 公开前处理：文本证据里的主目录路径替换为 `~`（35 个文件 63 处）；历史重建为单个根提交；提交身份改为 GitHub noreply 邮箱 | PASS | `evidence/T00/publication_scrub.json`、`commit.json` |
| 2026-12-18 | T00 | 建公开仓库并推送：`Rapen-Z/rescue-works`，`main` + 标签 `t00-baseline`，远端 SHA 与本地核对一致 | PASS | https://github.com/Rapen-Z/rescue-works ，基线 `ffcef990f7a241f404855e6f1d1c297d772ec5d4` |
| 2026-12-18 | T00 | 状态文件记录远端、推送结果与基线 SHA | PASS | 提交见 `git log main`（在基线之后） |
| — | T01–T23 | 未开始（T02–T05 的内容在 P0 已有实现与证据，按手册"已实现并有可复现证据的任务可以跳过实现，但仍须验收"，由 T01 逐项核对） | NOT_STARTED | — |
