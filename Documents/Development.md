# 青木灵境 · 团结版历史试玩记录（提交 `977aa5c`）

使用团结引擎 1.11.3（2022.3.62t20），内置渲染管线。打开仓库内的 [UnityProject](../UnityProject) 文件夹，在 Project 窗口双击 `Assets/JadeValley/JadeValley.scene`，按播放并点击 Game 窗口。原场景 `Assets/Azurewood/Azurewood.scene` 保留用于对照。

从岩台沿草坡小路向右走可以到东岸。也可以按 F 御空，按住空格越过树冠，朝神树飞行。按住 Ctrl 降到地面会自动结束飞行。落水会回到起点。

| 操作 | 按键 |
| --- | --- |
| 移动和加速 | WASD、左 Shift |
| 转向和调节距离 | 鼠标、滚轮 |
| 跳跃、飞行升降 | 空格、飞行时空格或左 Ctrl |
| 切换飞行、瞬移 | F、G |
| 投影、蓄力释放 | 按住鼠标左键、按住右键蓄力后松开 |
| 操作提示、隐藏界面 | Tab、H |
| 返回起点、释放鼠标 | R、Esc |

## 进度与范围

- 已确认方向沿用 F 飞行、G 瞬移和鼠标左右键的法宝操作。人物动作、镜头、加速度、瞬移距离、冷却和地形连接均为试玩候选参数。
- 已替换为 `../临时资产/04_人物与动画/人物` 最新的 FBX 和贴图。人物有 65 根蒙皮骨骼、6 段 24 帧每秒的动画。行走和奔跑用控制器驱动水平位移，保留骨骼的起伏。尚无敌人、伤害结算、传送阵玩法或网页构建。
- 神树、山门、石桥和 378 棵场景树使用 `../临时资产/03_生成模型/青木灵境` 内的四份模型，按距离切换三档细节。按用户要求增大树木、减少碎石、增加植被。当前树高约 3.9 至 12.8 米，中位数 7.2 米。隐藏了 622 个石块实例，新增草叶、灌丛、野花共 81 个分区。大树和石柱避开门洞、祭坛和主要视线。
- 隔离副本重开场景后通过 71 项播放模式检查，覆盖缓坡、山门、双向步行和冲刺过桥、飞行、瞬移、骨骼动作、施法时机和收剑复位。实际手感和长时间帧率仍待试玩确认。
- [出生点全景](../AzurewoodArt/UnityPreview/PlayingHD.jpg) · [石桥](../AzurewoodArt/UnityPreview/Bridge.jpg) · [山门](../AzurewoodArt/UnityPreview/Gateway.jpg) · [飞行视角](../AzurewoodArt/UnityPreview/Flight.jpg)

## 当前动作与候选参数

| 操作 | 使用的动画 | 试玩设置 |
| --- | --- | --- |
| [待机](../AzurewoodArt/UnityPreview/LiveIdle.jpg) | wait.001 | 循环播放，右手持剑 |
| [行走](../AzurewoodArt/UnityPreview/LiveWalk.jpg) | walk.001 | 2.8 米/秒 |
| [加速](../AzurewoodArt/UnityPreview/LiveRun.jpg) | run.001 | 8 米/秒 |
| [跳跃、御空](../AzurewoodArt/UnityPreview/LiveLift.jpg) | 蓄力跳起来腾空飞起 | 起跳和飞行共用腾空片段，持续御空时保持空中姿势 |
| [左键投影](../AzurewoodArt/UnityPreview/LivePoint.jpg) | 右手向前一指 | 右手前伸时发射 |
| [右键蓄力](../AzurewoodArt/UnityPreview/LiveCharge.jpg)与[释放](../AzurewoodArt/UnityPreview/LiveCast.jpg) | 右手先向后蓄势，再向前猛然甩出 | 按住时蓄势，松开后在前甩阶段发射 |

动作映射、步速、镜头和植被密度均为本轮试玩候选。施法时暂时收剑，完成后恢复持剑。未添加新的战斗规则。

## 制作文件

`AzurewoodArt/JadeValley.blend` 是可编辑的美术场景。`AzurewoodArt/UnitySource/convert.py` 由 Blender 后台加载此文件后执行，双横线后传入独立输出目录，生成网格包与天空贴图。Unity 中的 `ValleyImporter.cs` 负责读取网格包。试玩版新增了回望方向的山体和东岸缓坡。引擎内的材质及光照单独制作。

新增人物和场景模型保存在工程 `Assets/JadeValley/Traveler` 和 `Assets/JadeValley/Highlands`。Blender 底稿保留原版。需要重新转换四份高精度模型时，用 Blender 5 后台运行 `AzurewoodArt/UnitySource/highlands.py`，在 `--` 后传入独立输出目录，默认转换全部四份。工程根目录的 `JadeBackups/BeforeWanderer` 和 `JadeBackups/BeforeHighlands` 分别保存两轮替换前的场景及改动过的脚本。

本轮更新前的场景、人物与脚本保存在工程根目录的 `JadeBackups/BeforeForestAndMotion`。同目录的 `AddedFiles.txt` 列出新增文件。植被由 `Editor/ValleyForest.cs` 在编辑器中分区生成，保存到 `Assets/JadeValley/Meadow.jadegeo`。

试玩时不需要执行生成菜单。若重新运行 Tools → Azurewood → Build Jade Valley Playtest，会重建场景、植被和材质，请先另存手工修改。

## 仓库与本地文件

Git 跟踪 Assets、Packages、ProjectSettings 和 .vsconfig。引擎会自动生成 Library 和解决方案。JadeBackups、UserSettings、预览副本与日志只在本地保留。单独克隆仓库后可从 Git 历史查看已提交版本。
