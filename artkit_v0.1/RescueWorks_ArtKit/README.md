# Rescue Works — Art Kit 0.1

首个悬崖救援任务的**真实可编辑低多边形3D启动资源包**。这是技术验证和垂直切片的美术起点，而不是最终商业美术。所有模型由程序生成，无外部下载模型或图片；没有绑定第三方品牌。

## 内容
- `models/`：18个独立GLB模型 + 1个静态悬崖救援组合场景。
- `ui/`：14张透明PNG游戏UI资源（无烘焙文字）。
- `assets_manifest.json`：每个独立模型的尺寸、三角面数、节点层级、功能说明。
- `physics_shapes.json`：建议碰撞体/质量/车轮尺寸；是起始配置，不是已经实现的Unity组件。
- `source/`：Python建模脚本，可重现模型及PNG，附可选Blender批量FBX转换脚本。
- `preview/`：基于实际GLB几何的软件渲染，不是实机截图。
- `docs/`：美术规范、接入任务、质量检查。

## 开发Agent优先阅读
1. `docs/INTEGRATION.md`，2. `docs/ART_BIBLE.md`，3. `assets_manifest.json`，4. `physics_shapes.json`。

## GLB 导入
GLB为二进制glTF 2.0文件，内含几何、节点和PBR基础色材质。Unity工程可使用支持GLB的glTF导入器（如glTFast，需Agent确认项目和包版本），或者使用Blender导入后导出FBX。此包未直接包含FBX，也未在Unity或Blender内实际运行。可选转换脚本见 `source/convert_glb_to_fbx.py`。

资产单位为米，Y向上，车头局部+Z（glTF源坐标）。车辆模型根节点在地面中心；车轮各自的旋转轴为局部X。Unity导入器可能做坐标手性转换，请实测方向并使用节点变换，不应直接硬编码转换前数值。

## 原始脚本
Python 3，依赖 numpy、scipy、trimesh、Pillow。执行 `python source/build_assets.py` 重建资源（预览需要DejaVu字体路径或修改为本机路径）。PNG图标无外部字体资产；预览标题使用系统字体，不包含字体文件。
