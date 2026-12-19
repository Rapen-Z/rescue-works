# art_source — 可编辑美术源

总指令要求：源资产与生成物分离，`art_source/` 保留可编辑源。本目录按 `vehicles/ tools/ environment/ buildings/ ui/ vfx/ audio/ marketing/` 组织（空目录为 V0.2+ 预留）。

## kit_v0_1/（V0.1 套件生成源，副本）

原件在 `artkit_v0.1/RescueWorks_ArtKit/source/`；此处保存一致副本（SHA256 与 `evidence/logs/artkit_hashes.json` 对应的套件校验同源）：

- `build_assets.py` — Python 3 + numpy/scipy/trimesh/Pillow，重建全部 19 GLB 与 14 UI PNG（预览渲染需系统 DejaVu 字体路径）。用法：`python3 build_assets.py <输出目录>`（在**脚本所在目录外**运行，避免把本目录加入 import 路径）。
- `convert_glb_to_fbx.py` — 可选 Blender 批量 GLB→FBX 转换（V0.1 未在 Unity 管线中使用；Unity 导入走自研 `GlbReader`）。

修改生成源后必须：重建 → `tools/validate_glb.py` 校验 → Unity 重导入 → `EditMode` 资产测试 → 更新 `ASSET_MANIFEST.json`。

## V0.2+ 工作流（按 handoff/RescueWorks_ART_PRODUCTION_ROADMAP.md）

- Blender（5.2.5 LTS 已安装）产出 `.blend` 源放对应分类目录；导出 GLB/FBX 到 `unity/…/Art/Models/` 由导入器生成 Prefab。
- 文件命名 `rw_<category>_<asset>_<variant>`；每资产在 manifest 登记 source/tool/version/license/status。
- 车辆节点规范（wheel_FL/FR/RL/RR、winch_drum、winch_exit、tow_front/rear、camera_target；机械件 boom/arm/bucket/turret/outrigger/hook）不得因美术修改丢失——`EditMode` 节点位置测试会拦截。
- 面数/贴图预算见 roadmap §3；导出前用一车做 GLB→FBX 管线验证，不批量转换。
