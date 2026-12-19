# 给开发 Agent 的接入说明

## 目标
用本包搭建首个悬崖救援垂直切片，不要先做成完整40关版本。模型可以直接用于技术验证；美术精修与程序并行，但不得因为导入模型后画面能显示就宣称游戏已完成。

## 1. 导入与检查
- 保留原始ZIP及GLB文件；将单体模型导入到项目的 `Assets/RescueWorks/Art/Models/`，UI导入 `Assets/RescueWorks/Art/UI/`。
- 使用当前Unity版本支持的GLB导入方案。若使用Blender转换FBX，先验证一辆车的节点和材质再批量转换。不要合并车辆根节点和轮子。
- 车辆根节点源坐标Y=0为地面。GLB +Z车头，轮轴局部X。验证Unity中的实际车头、左右、旋转轴和尺寸；禁止自动生成巨大缩放补偿。
- 所有附件空节点必须保留。若导入器剔除空节点，依据 `assets_manifest.json` 重建并验证坐标转换。将材质按属性共享，检查URP材质及玻璃表现。

## 2. 车辆 Prefab
`rw_recovery_truck_01`：四个车轮节点 `wheel_FL`, `wheel_FR`, `wheel_RL`, `wheel_RR`；前轮父节点 `steer_FL`, `steer_FR` 用于转向；`winch_drum` 用于绞盘旋转；`winch_exit` 是绳索出口；`tow_front`, `tow_rear` 是牵引点；`camera_target` 是建议镜头跟踪点。

`rw_stranded_car_01`：同样的四轮/两转向节点以及前后牵引点。车轮、转向空节点下带独立材质几何。不要把MeshCollider添加到每个小零件。

Rigidbody、WheelCollider或自定义轮胎模型由程序创建。质量、碰撞体和半径见physics_shapes.json，属于设计起点，需用真实玩法校准。避免车轮碰撞体与车身穿插。钢索使用稳定约束和运行时曲线，静态场景里的示意线不可作为物理钢索。

## 3. 工具与场景
- `rw_ground_anchor/attach`：固定锚点连接位置。
- `rw_pulley/sheave`：局部X旋转滑轮；`attach`：安装点。
- `rw_tow_hook/attach`：吊钩上端。
- `rw_modular_ramp`：使用简化斜坡碰撞体；视觉模型并非物理网格。
- `rw_traction_plate`：增加摩擦力的模块；如大量重复使用需优化凸起细节为贴图或共享实例。
- `rw_road_segment_8m`：路面6米宽，8米长，沿Z重复拼装，路面Y=0。
- `rw_cliff_chunk`：顶面Y=0，+X悬崖方向；视觉岩石凸起不用于决定可通行范围。为可驾驶区域单独制作简化静态碰撞体，设置坠落检测。
- `rw_cliff_scene_reference.glb`：静态摆位示意。它包含重复的模型实例及示意钢索，不应直接作为可交互关卡导入使用。用独立资产重建，建立独立刚体、关卡目标和碰撞层；车辆的初始姿态需要物理测试。

## 4. UI
全部PNG使用Sprite(2D and UI)导入，启用Alpha透明，按用途配置Sprite Atlas。
- button_primary.png、button_secondary.png：256×64，建议9-slice L/R=23px, T/B=20px。
- panel_nineslice.png：128×128，建议四边24px。
- 其余128×128图标按实际界面缩放；使用动态文本，不将英文烘焙至底板。

## 5. 接入验收任务
1. 输出一张Unity真实场景截图（非概念图），核对轮胎、车窗、绞盘和颜色。
2. 确认前轮可转向、四轮可独立旋转、绞盘旋转和连接点位置正确。
3. 通过真实可交互场景完成至少两种救援方案，失败后可立即重试。
4. 验证浏览器Web构建、首屏体积、FPS、内存、碰撞稳定性及鼠标键盘/触屏操作。
5. 记录实际可复现问题，继续精修模型、场景细节、特效、声音和UI布局。
6. 不虚构玩家数据、CrazyGames审核通过情况或实机测试结果。
