# 青木灵境 · 当前试玩状态

本机已将正式工程的包清单、锁文件和工程设置恢复到 `977aa5c` 的团结版配置。正式工程通过场景加载检查，人物、相机、出生点与 2,308 个渲染器均已验证。Unity 6 副本的导入问题保留在[历史纪要](2026-12-23.md)中。

使用团结引擎 1.11.3（2022.3.62t20），内置渲染管线。打开仓库内的 [UnityProject](../UnityProject) 文件夹，在 Project 窗口双击 `Assets/JadeValley/JadeValley.scene`，按播放并点击 Game 窗口。原场景 `Assets/Azurewood/Azurewood.scene` 保留用于对照。

从岩台沿草坡小路向右走可以到东岸。也可以按 F 御空，按住空格越过树冠，朝神树飞行。按住 Ctrl 降到地面会自动结束飞行。落水会回到起点。

| 操作 | 按键 |
| --- | --- |
| 奔跑、贴地飞行与御空加速 | WASD 奔跑，移动时按住任一 Shift 贴地飞行，御空时按住 Shift 加速 |
| 转向和调节距离 | 鼠标、滚轮 |
| 跳跃、飞行升降 | 空格、飞行时空格或左 Ctrl |
| 切换飞行、瞬移 | F、G |
| 投影、蓄力释放 | 按住鼠标左键、按住右键蓄力后松开 |
| 操作提示、隐藏界面 | Tab、H |
| 返回起点、释放鼠标 | R、Esc |

## 进度与范围

- 已确认方向沿用 F 飞行、G 瞬移和鼠标左右键的法宝操作。人物动作、镜头、加速度、瞬移距离、冷却和地形连接均为试玩候选参数。
- 已替换为 `临时资产/04_人物与动画/人物` 最新的 FBX 和贴图。人物有 65 根蒙皮骨骼、6 段 24 帧每秒的动画。普通移动播放奔跑，控制器驱动位移。旧待机、行走片段仅保留在源 FBX，角色预制体已解除引用。尚无敌人、伤害结算、传送阵玩法或网页构建。
- 神树、山门、石桥保留青木灵境高精度模型。378 棵普通树已换为 Grasslands 的 4 种阔叶树与 2 种白桦，保留树位、碰撞和三档细节。按用户要求增大树木、减少碎石、增加植被。新版已检查全部普通树的近景网格高度均超过 3.6 米。隐藏了 622 个石块实例，新增草叶、灌丛、野花共 81 个分区。大树和石柱避开门洞、祭坛和主要视线。
- 飞剑版在本地副本通过 87 项检查，涵盖站立呼吸、绕身轨迹、跑步和贴地过桥、飞行、瞬移、骨骼和施法。实际手感和长时间帧率仍待确认。
- [出生点全景](../AzurewoodArt/UnityPreview/PlayingHD.jpg) · [石桥](../AzurewoodArt/UnityPreview/Bridge.jpg) · [山门](../AzurewoodArt/UnityPreview/Gateway.jpg) · [飞行视角](../AzurewoodArt/UnityPreview/Flight.jpg)

## 当前动作与候选参数

| 操作 | 使用的动画 | 试玩设置 |
| --- | --- | --- |
| [待机](../AzurewoodArt/UnityPreview/LiveIdle.jpg) | 自然站姿和呼吸 | 双手放松，剑在右侧起伏、轻摆 |
| [奔跑](../AzurewoodArt/UnityPreview/LiveRun.jpg) | run.001 | 4.5 米/秒 |
| [贴地飞行](../AzurewoodArt/UnityPreview/LiveGlide.jpg) | 固定前倾，双腿后伸 | 8 米/秒，外观抬高约 16 厘米，沿用地面碰撞 |
| 跳跃 | 原蓄力跳腾空片段 | 仅用于非御空离地 |
| [御空悬停](../AzurewoodArt/UnityPreview/LiveHover.jpg) | 直立呼吸，双脚放松 | 飞剑每圈约 3.6 秒 |
| [前飞](../AzurewoodArt/UnityPreview/LiveFlight.jpg)与[加速](../AzurewoodArt/UnityPreview/LiveFastFlight.jpg) | 随速度前倾，头部抬起 | 14 或 26 米/秒，加速时飞剑拖尾 |
| [左键投影](../AzurewoodArt/UnityPreview/LivePoint.jpg) | 右手向前一指 | 右手前伸时发射 |
| [右键蓄力](../AzurewoodArt/UnityPreview/LiveCharge.jpg)与[释放](../AzurewoodArt/UnityPreview/LiveCast.jpg) | 右手先向后蓄势，再向前猛然甩出 | 按住时蓄势，松开后在前甩阶段发射 |

[15 秒动作演示](../AzurewoodArt/UnityPreview/SwordMotion.mp4) 使用引擎内跟拍镜头。飞剑独立于手部，施法时保留。移速、姿态角度和环绕半径为候选参数。未添加新的战斗规则。改动前的预制体和脚本备份在 UnityProject/JadeBackups/BeforeFlyingSword。

## 制作文件

`AzurewoodArt/JadeValley.blend` 是可编辑的美术场景。`AzurewoodArt/UnitySource/convert.py` 由 Blender 后台加载此文件后执行，双横线后传入独立输出目录，生成网格包与天空贴图。Unity 中的 `ValleyImporter.cs` 负责读取网格包。试玩版新增了回望方向的山体和东岸缓坡。引擎内的材质及光照单独制作。

新增人物和场景模型保存在工程 `Assets/JadeValley/Traveler` 和 `Assets/JadeValley/Highlands`。Blender 底稿保留原版。需要重新转换四份高精度模型时，用 Blender 5 后台运行 `AzurewoodArt/UnitySource/highlands.py`，在 `--` 后传入独立输出目录，默认转换全部四份。工程根目录的 `JadeBackups/BeforeWanderer` 和 `JadeBackups/BeforeHighlands` 分别保存两轮替换前的场景及改动过的脚本。

本轮更新前的场景、人物与脚本保存在工程根目录的 `JadeBackups/BeforeForestAndMotion`。同目录的 `AddedFiles.txt` 列出新增文件。植被由 `Editor/ValleyForest.cs` 在编辑器中分区生成，保存到 `Assets/JadeValley/Meadow.jadegeo`。

试玩时不需要执行生成菜单。若重新运行 Tools → Azurewood → Build Jade Valley Playtest，会重建场景、植被和材质，请先另存手工修改。

## 仓库与本地文件

Git 跟踪 Assets、Packages、ProjectSettings 和 .vsconfig。引擎会自动生成 Library 和解决方案。JadeBackups、UserSettings、预览副本与日志只在本地保留。单独克隆仓库后可从 Git 历史查看已提交版本。

## Grasslands 本地植被版

本轮沿用人物、神树、天空、光照和镜头。新增 173 丛灌木。场景生成器在 ValleyForest 之后调用 CanopySetup，使用 Grove 中的模型和本地着色器，保留原版生成数据。叶片明暗、风动和树冠宽度为候选参数。替换前文件保存在 UnityProject/JadeBackups/BeforeGrasslands。

| 机位 | 替换前 | 替换后 |
| --- | --- | --- |
| 出生点 | [原版](../AzurewoodArt/UnityPreview/BeforeGrasslands/ValleyHD.jpg) | [植被版](../AzurewoodArt/UnityPreview/BeforeStrata/ValleyHD.jpg) |
| 石桥 | [原版](../AzurewoodArt/UnityPreview/BeforeGrasslands/Bridge.jpg) | [植被版](../AzurewoodArt/UnityPreview/BeforeStrata/Bridge.jpg) |
| 御空 | [原版](../AzurewoodArt/UnityPreview/BeforeGrasslands/Flight.jpg) | [植被版](../AzurewoodArt/UnityPreview/BeforeStrata/Flight.jpg) |

## Grasslands 山体与地面

已按用户要求重点优化山体和地面。具体山形、苔色、岩层密度为候选效果，待美术确认。场景生成器在 CanopySetup 后调用 StrataSetup。Strata 目录含 2 种山体、3 种悬崖和 5 种岩石模型。10 处远山仅做背景，24 处岩壁和 11 处块石带碰撞。石台使用世界坐标投影，步道按原有顶点色混合草泥与碎石纹理。未散布小石子。

本机测试副本通过 75 项试玩检查，包含步道、往返过桥、飞行、落水回位及人物动作。正式工程改动前文件保存在 UnityProject/JadeBackups/BeforeStrata。目标设备性能尚未测量。

| 机位 | 调整前 | 当前效果 |
| --- | --- | --- |
| 试玩 | [植被版](../AzurewoodArt/UnityPreview/BeforeStrata/PlayingHD.jpg) | [山岩版](../AzurewoodArt/UnityPreview/PlayingHD.jpg) |
| 石桥 | [植被版](../AzurewoodArt/UnityPreview/BeforeStrata/Bridge.jpg) | [山岩版](../AzurewoodArt/UnityPreview/Bridge.jpg) |
| 御空 | [植被版](../AzurewoodArt/UnityPreview/BeforeStrata/Flight.jpg) | [山岩版](../AzurewoodArt/UnityPreview/Flight.jpg) |
