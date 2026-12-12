# 金陵绳结 · Jinling Knot

从 Godot 迁移到 Unity 的绳结节奏小游戏，以秦淮水岸为场景，通过续弯、穿织与轻点完成绳结。目前是持续迭代中的可玩原型，已接入第一关和第二关。

## 运行

1. 使用 Unity Hub 添加此目录，安装 Unity **2022.3.62f2c1**（项目记录的编辑器版本）。
2. 等待资源导入，打开 `Assets/JinlingKnot/Scenes/JinlingKnot.unity`。
3. 点击 Play；在主菜单选择开始织结或观织演示。

编辑器会将 Play 的启动场景固定为游戏场景，即使当前打开 Untitled 也能运行。通过 **金陵绳结 → Play 启动 → 主菜单（默认）/第一关/第二关** 设置本机 Play 入口；发布版仍从主菜单进入。 Play 中重新编译脚本时会自动退出运行，避免运行时路线与网格缓存因重载失效；编译结束后再次点击 Play 即可。

Windows 构建：选择 **金陵绳结 → 构建 Windows 64 位预览**，输出 `Builds/Windows/JinlingKnot.exe`；该菜单使用正式游戏场景与非开发构建。

macOS 构建：安装对应 Build Support，在编辑器菜单选择 **金陵绳结 → 构建 macOS 预览**。输出为 `Builds/JinlingKnot.app`。仓库不包含预编译游戏包和 Unity 缓存。

## 操作

| 输入 | 操作 |
| --- | --- |
| 左键 / Enter | 续弯、轻点 |
| ↑ / ↓ | 选择穿线方向 |
| 右键 | 自动选择正确穿线方向 |
| Esc | 暂停 / 继续 |
| R | 重开 |
| 双箭头图标 / D | 原地切换自动播放，保留当前进度 |

## 当前功能

- 主菜单、设置、绳形剪影网格选关、HUD、暂停、失败重试与结算。
- 按钮悬停与按压反馈；关卡进入和重试黑场转场，随后 3、2、1 倒计时。
- 完成状态与最佳成绩本地保存，自动演示不计入成绩。
- 水面使用屏幕渐变、分段平面倒影、烘焙岸线和船体涟漪。
- 绳头星芒、拖尾、命中光圈、穿线弧光，以及绳网格增量更新。

第一个和第二个绳形已接入真实关卡，其余格子是占位。第二关“单线回环”来自《中国结_单线图案_5.1.blend》的连续曲线，包含 17 次续弯、8 次穿织和 28 次轻点，沿用第一关的操作和独立成绩记录。第二关为 60 秒匀速路径，背景音乐循环播放；完成后播放 5 秒独立收紧缓存，逐段约束绳长并保留上下穿关系。`Tools/export_level2.py` 可在 Blender 后台打开源文件后重新生成路线，再运行 `python Tools/bake_level2_pull.py` 烘焙收紧动画（需要 NumPy）。建筑仍使用迁移的原始网格；建筑造型与绳材质还在迭代。

## URP 平涂试样

使用 Unity 2022.3.62f2c1 和 URP 14.0.12，保持 Gamma 色彩空间。Graphics 指向 `Assets/JinlingKnot/Rendering/JinlingPipeline.asset`，六档 Quality 继承它。使用 Forward、4× MSAA 和 SRP Batcher，关闭 HDR、相机颜色复制和深度纹理。请从工程根目录打开，首次导入需等待包解析。

- 调绳子请改 `Assets/JinlingKnot/Resources/JinlingSilk.mat`，下一次 Play 会克隆该材质。横向增宽默认 1.4，只影响水平方向。渐变由屏幕位置决定，暗色由下穿轨迹决定。走线时在上层到达后显色，收紧时跟随两段绳路的交点。
- 建筑底色来自 `Generated/Materials`，重建场景时由 `ProjectSetup.ArtColor` 生成。绳、城、水使用 `PrintSurface.hlsl` 的固定屏幕像素颗粒。HUD 保持独立。
- `Generated/Materials/water.mat` 控制倒影浓度，设为 0 停止反射相机提交。运行时反射目标为半宽、最多 960 像素，排除水面层 4 和绳线特效层 30。相机不额外执行全屏纸纹 Pass。

## 界面试样

下载 [金陵绳结界面试样](Design/金陵绳结-界面试样.html) 后用浏览器打开，按数字键 1 到 8 查看主菜单、选关、游玩、暂停、成结、重试、设置和起拍。试样使用前两关的演示数据，独立于 Unity 内的实际界面和存档。

## 目录

- `Assets/JinlingKnot`：玩法、场景、Shader、迁移资源与编辑器构建工具。
- `Assets/JinlingKnotUI`：UI 图片、字体、预制件和交互脚本。
- `Packages` / `ProjectSettings`：Unity 依赖与工程配置。
- `Tools/bake_shore_distance.py`：静态岸线距离烘焙工具，修改城市几何后运行 `python3 Tools/bake_shore_distance.py`。
- `SourceManifest.json`：原 Godot 迁移输入的内容哈希；运行项目不依赖原 Godot 工程。

## 验证

在项目根目录运行 `python Tools/check_urp.py` 检查管线、材质和 Shader 入口。Windows 可追加 `--data "<Unity 安装目录>/Editor/Data" --fxc "<Windows SDK 路径>/fxc.exe"`，用对应版本的 URP 头文件离线编译 D3D11 顶点和片元程序。该检查不会启动 Unity。首次实机验证应检查两关的交点、收紧与重开、倒影朝向、HUD 和材质是否正常，再测试构建。

迁移 URP 前，本地 macOS / Apple M4 已完成构建及无窗口流程验证：36 项玩法检查、UI 流程、选关与按钮事件、转场、倒计时顺序及计时冻结。自动演示完成得分 5000，包含 13 次续弯、13 次穿织、28 次轻点。这是本地验证记录，尚未配置 CI。

## 字体许可

Noto Sans CJK 的 SIL Open Font License 随字体保留在 `Assets/JinlingKnot/Resources/OFL.txt` 与 `Assets/JinlingKnotUI/Fonts/OFL.txt`。

自动播放图标在主菜单、选关页和游戏内均固定于右下角；金色图案和圆点表示开启，悬停可看状态。单手鼠标操作：左键续弯/轻点，右键按节拍自动判断上下穿。任何途中使用过自动播放的本局均不写入最佳成绩，关闭后可继续手动练习。
