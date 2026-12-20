# 影子修复师

《影子修复师》是一个五关的 3D 光影解谜游戏。玩家转动或推拉残片、移动光源，让深色剪影贴合金色轮廓。到了第五关，还要移动观察位置，让近处的星和浪与远处的鲸影拼成一幅画。重合度达到本关目标并保持 0.35 秒，就能看到剪影动起来。

| 关卡 | 解谜要点 | 目标重合度 |
| --- | --- | ---: |
| 01　熄灯工坊 | 让钥匙头从窄条变成圆形，再接好杆和齿。钥匙进入锁孔，工坊亮起。 | 90% |
| 02　飞燕 | 观察左右翼尖的朝向和燕尾的缺口，沿斜轴翻转燕身，让喙朝上。修复的燕子会振翅飞出纸幕。 | 94% |
| 03　月下归帆 | 转动月轮，移动聚光灯。近处的主帆影子移动得更远，两帆之间会透出一线光。 | 94% |
| 04　归港灯塔 | 沿轨道推拉灯室、塔身和礁岸，最后把双光翼转平，让灯塔引船入港。 | 97% |
| 05　鲸跃星海 | 看三颗星找视角，转动潮浪和尾鳍，再移动引航灯、推拉鲸身。鲸跃出海面，星光重新连成钥匙。 | 96% |

![鲸跃星海](Docs/Screenshots/StarWhale.png)

## 运行游戏

Windows 64 位五关版位于 `Builds/ShadowRepairer_5Levels/`。独立程序、Unity 源码和五关演示视频分开发布。使用独立程序压缩包时，先完整解压，再运行文件夹里的 `ShadowRepairer.exe`。首次启动的默认窗口为 1600 × 900，可拖动边框改变大小，Unity 会记住上次使用的尺寸。点击关闭按钮或按 Alt + F4 退出。游戏使用系统中文字体，缺少相应字形时显示英文。

| 按键或操作 | 效果 |
| --- | --- |
| 点击悬浮残片、底部名称或按数字键 | 第一关用 1–3 选择钥匙头、钥匙杆、钥匙齿。第二关用 1–4 选择左翼、燕尾、燕身、右翼。第三关用 1–4 选择月轮、主帆、船身、前帆。第四关用 1–4 选择灯室、塔身、礁岸、双光翼，也可以点轨道上的金色滑块。第五关用 1–4 选择鲸身、尾鳍、潮浪、引航灯，前三项也可直接点画面上的剪影。 |
| Q、E 或对应按钮 | 前三关每次转动 −15°、+15°。第四关仅双光翼可旋转，每次 5°，范围为 ±25°。第五关尾鳍每格 10°，潮浪每格 5°。 |
| W、S 或对应按钮 | 第四关选中 1–3 号或第五关选中 1 号时，W 向纸幕推，影子缩小。S 向灯拉，影子放大。每次一格，端点会停住。 |
| A、D 或对应按钮 | 第五关选 4，左右移动引航灯。鲸身与尾鳍投影的位移不同，星和浪不受影响。 |
| 方向键或左侧十字按钮 | 第五关随时在 5 × 5 的观察位置间移动，三颗星套进金线时会响起提示音。 |
| Enter 或结算按钮 | 第一关结束后前往《飞燕》，第二关结束后前往《月下归帆》，第三关结束后前往《归港灯塔》，第四关结束后选「循星出海」进入《鲸跃星海》，第五关结束后从第一关重新开始。 |
| R 或重试 | 重置当前关，移动、转动和通关动画中也可用。淡入淡出期间暂时锁定操作。 |
| F1 或调试 | 切换当前剪影、目标剪影和差异图。白色为交集，橙色为多余，蓝色为缺失。 |

<details>
<summary>查看一组可复现的完整解法</summary>

每次按键前等上一格调整完。以下五组操作都从该关初始位置出发，能达到 100%。

1. **熄灯工坊**　按 1 后按 E 六次，按 3 后按 Q 七次，按 2 后按 Q 五次。开锁动画结束后按 Enter。
2. **飞燕**　按 1 后按 Q 五次，按 4 后按 E 八次，按 3 后按 Q 六次，最后按 2 后按 E 七次。等纸幕出现燕形徽记，按 Enter 前往月港。
3. **月下归帆**　按 3 后按 E 四次，按 2 后按 Q 八次，按 4 后按 Q 十次。此时两帆合拢。按 1 后按 E 六次，观察金线之间出现的光缝。也可以先转月轮，再按上述顺序调整船身和双帆。
4. **归港灯塔**　按 1 后按 S 六次，按 2 后按 W 六次，按 3 后按 S 七次，最后按 4 后按 E 五次。观察斜窗、拱门和浪纹，再看双帆船驶入港口。按 Enter 循星出海。
5. **鲸跃星海**　按 ↓ 两次、← 两次。选 3 按 E 四次，选 2 按 Q 五次，选 4 按 A 六次，选 1 按 S 六次。也可以把移动视角留到最后，演示[只改变观察位置就能让三层图案重合](Docs/鲸跃星海运行验证.md)。

</details>

## 用 Unity 打开和构建

1. 在 Unity Hub 添加包含 `Assets`、`Packages` 和 `ProjectSettings` 的项目根目录。使用 **Unity 2022.3.62f3c1**，工程采用 URP 14.0.12、UGUI 和旧 Input Manager。
2. 等待导入完成。在 Project 窗口中双击 [Workshop.unity](Assets/ShadowRepairer/Scenes/Workshop.unity)，点击 Play，再点击 Game 窗口使其接收键盘输入。
3. 在 `File > Build Settings` 中确认 Workshop 为第一个启用的场景，选择 Windows、x86_64，点击 Build 并选择空的输出目录。

## 查看图形学实现

| 文件 | 关注点 |
| --- | --- |
| [ShadowPuzzle.cs](Assets/ShadowRepairer/Scripts/ShadowPuzzle.cs) 与 [RotatablePiece.cs](Assets/ShadowRepairer/Scripts/RotatablePiece.cs) | 射线点选、24 格旋转、直线滑轨和限位转轴、评分时序和通关状态 |
| [MaskWhite.shader](Assets/ShadowRepairer/Shaders/MaskWhite.shader) 与 [ShadowPanel.shader](Assets/ShadowRepairer/Shaders/ShadowPanel.shader) | 从灯的视角生成二值剪影，采样投影幕、绘制轮廓和开锁动画 |
| [ShadowMaskSampler.cs](Assets/ShadowRepairer/Scripts/ShadowMaskSampler.cs) 与 [MaskSimilarity.cs](Assets/ShadowRepairer/Scripts/MaskSimilarity.cs) | 按需读回 256 × 256 纹理，统计交并比并生成差异预览 |
| [WorkshopBuilder.cs](Assets/ShadowRepairer/Editor/WorkshopBuilder.cs)、[SwallowGeometry.cs](Assets/ShadowRepairer/Editor/SwallowGeometry.cs) 与 [WorkshopArt.cs](Assets/ShadowRepairer/Editor/WorkshopArt.cs) | 关卡配置、标准解捕获、飞燕截面建模、几何布景和材质生成 |
| [MoonlitGeometry.cs](Assets/ShadowRepairer/Editor/MoonlitGeometry.cs) 与 [MoonlitHarbor.hlsl](Assets/ShadowRepairer/Shaders/MoonlitHarbor.hlsl) | 月牙圆弧、船帆和船身的曲线建模，燕子离场、帆船启航、波纹和倒影 |
| [BeaconGeometry.cs](Assets/ShadowRepairer/Editor/BeaconGeometry.cs) 与 [BeaconFinale.hlsl](Assets/ShadowRepairer/Shaders/BeaconFinale.hlsl) | 反投影建模、门窗开口、双光翼、海面金光和归港动画 |
| [StarWhaleGeometry.cs](Assets/ShadowRepairer/Editor/StarWhaleGeometry.cs) 与 [StarWhaleBuilder.cs](Assets/ShadowRepairer/Editor/StarWhaleBuilder.cs) | 从矢量轮廓生成四组带镂空的网格，配置第五关观察窗、机关和标准解 |
| [StarWhaleRig.cs](Assets/ShadowRepairer/Scripts/StarWhaleRig.cs) 与 [ObserverMask.shader](Assets/ShadowRepairer/Shaders/ObserverMask.shader) | 灯与观察者的独立离轴投影、近远层合成、透过观察窗点选剪影 |
| [WorkshopHud.Observation.cs](Assets/ShadowRepairer/Scripts/WorkshopHud.Observation.cs) 与 [StarWhale.hlsl](Assets/ShadowRepairer/Shaders/StarWhale.hlsl) | 观察位置、机关提示、鲸尾过场与星海终幕 |

在 `Puzzle Systems > Shadow Puzzle > Levels` 可分别调整各关的通关阈值和目标图，五关共用稳定时间和机关单步时长，第五关移动视角每格 0.20 秒。在各关根节点下找到带有 `RotatablePiece` 组件的物体，可改每件的初始步数。改变投影相机或几何后，可在 Play 模式使用 `Shadow Mask Sampler` 组件菜单的“捕获当前姿态为目标遮罩”，按 Console 提示取出 PNG，替换 `Art/Masks/` 下对应的 `Key_Target.png`、`Swallow_Target.png`、`Moonlit_Target.png`、`Beacon_Target.png` 或 `StarWhale_Target.png`。编辑器的 `Shadow Repairer > Rebuild Workshop...` 会按生成脚本覆盖五关场景、目标图和程序生成的美术资源。

查看[首关技术报告](Docs/熄灯工坊技术报告.md)、[飞燕设计与验证](Docs/飞燕设计与验证.md)、[月下归帆运行验证](Docs/月下归帆运行验证.md)、[归港灯塔运行验证](Docs/归港灯塔运行验证.md)和[鲸跃星海运行验证](Docs/鲸跃星海运行验证.md)了解实际配置、截图和测试结果。[项目设计手册](Docs/影子修复师项目设计手册.md)记录了最初设计、投影推导和验收方法。工程源码、独立运行包和演示视频分别提供。
