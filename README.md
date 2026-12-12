# 金陵绳结 · Jinling Knot

从 Godot 迁移到 Unity 的绳结节奏小游戏，以秦淮水岸为场景，通过续弯、穿织与轻点完成绳结。现有十一个可直接选择的关卡，每关单独记录最佳成绩。

## 运行

1. 使用 Unity Hub 添加此目录，安装 Unity **2022.3.62f2c1**（项目记录的编辑器版本）。
2. 等待资源导入，打开 `Assets/JinlingKnot/Scenes/JinlingKnot.unity`。
3. 点击 Play，在主菜单选择开始织结，在绳结谱左侧选择关名，确认结形后点击「开始织结」。左下角可切换自动演示。

编辑器会将 Play 的启动场景固定为游戏场景，即使当前打开 Untitled 也能运行。通过 **金陵绳结 → Play 启动 → 主菜单（默认）或第一至十一关** 设置本机 Play 入口；发布版仍从主菜单进入。 Play 中重新编译脚本时会自动退出运行，避免运行时路线与网格缓存因重载失效；编译结束后再次点击 Play 即可。

Windows 构建：选择 **金陵绳结 → 构建 Windows 64 位预览**，输出 `Builds/Windows/JinlingKnot.exe`；该菜单使用正式游戏场景与非开发构建。

macOS 构建：安装对应 Build Support，在编辑器菜单选择 **金陵绳结 → 构建 macOS 预览**。输出为 `Builds/JinlingKnot.app`。仓库不包含预编译游戏包和 Unity 缓存。

## 操作

| 输入 | 操作 |
| --- | --- |
| 左键 / Enter | 续弯、轻点 |
| ↑ / ↓ | 选择穿线方向 |
| 右键 | 自动选择正确穿线方向 |
| Esc | 暂停 / 继续 |
| R | 局内重开 |
| 自动演示开关 / D | 原地切换自动播放，保留当前进度 |

主菜单的自动演示开关位于「开始织结」旁，选关页在左下角，游玩时在右下角，暂停时在按键说明下方。暂停时可先试开关，恢复前关闭仍保留手动成绩资格。自动演示一旦接管，本局就不再写入最佳成绩。

## 当前功能

- 主菜单、设置、绳结谱选关、HUD、暂停、失败重试与结算。
- 按钮悬停与按压反馈；关卡进入和重试黑场转场，随后 3、2、1 倒计时。
- 完成状态与最佳成绩本地保存，自动演示不计入成绩。
- 水面使用屏幕渐变、分段平面倒影、烘焙岸线和船体涟漪。
- 绳头星芒、拖尾、命中光圈、穿线弧光，以及绳网格增量更新。

## 十一关织谱

所有路线共享秦淮水岸场景。选关页显示当前结形、行进时长、续弯数、穿织数和已保存的最佳成绩。预览只加载选中的绳路，不播放伴奏或修改成绩。结算时可直接进入下一关、再织一次或返回选关。最后一关可直接返回主菜单。

| 顺序 | 关名 | 行进时间 | 续弯 | 穿织总数 | 必做操作 | 可选轻点 |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 01 | 秦淮初织 | 33.75 秒 | 13 | 13 | 22 | 28 |
| 02 | 单线回环 | 60 秒 | 17 | 8 | 25 | 28 |
| 03 | 双环映月 | 31.43 秒 | 7 | 3 | 10 | 11 |
| 04 | 海棠花窗 | 32 秒 | 3 | 8 | 11 | 11 |
| 05 | 燕剪春风 | 35 秒 | 5 | 13 | 18 | 11 |
| 06 | 六朝流光 | 41.54 秒 | 6 | 24 | 19 | 14 |
| 07 | 云锦回纹 | 36.43 秒 | 4 | 17 | 21 | 13 |
| 08 | 金陵团花 | 52 秒 | 7 | 32 | 39 | 15 |
| 09 | 金陵蝶影 | 62.22 秒 | 12 | 34 | 46 | 14 |
| 10 | 团锦结 | 40 秒 | 15 | 6 | 21 | 7 |
| 11 | 盘长结 | 51.43 秒 | 13 | 18 | 31 | 17 |

第一关有 4 处自动穿织，第六关有 11 处自动穿织。表中行进时间不含倒计时、收结和结算。第一次玩可以先试第三关，学会在双环的三个交点上穿和下穿，再挑战第八关金陵团花和最后三关。

第一、二关保留原始资源、收紧缓存和成绩键。第二关来自《中国结_单线图案_5.1.blend》的连续曲线，背景音乐在行进中循环，收结后淡出。可在 Blender 后台打开源文件后用 `Tools/export_level2.py` 重新生成路线，再运行 `python Tools/bake_level2_pull.py` 烘焙收紧动画。

第三至八关为原创几何纹样。每关使用单独的拨弦伴奏，速度从 84 增至 120 BPM。谱面以八分音符为单位分配操作时刻，单调三次插值控制绳头速度。收结用两套对应的节点做 5 秒平滑插值，保留每个交点的上下顺序。

### 在浏览器里看走线、听伴奏

在工程根目录使用 Python 3 和 NumPy 运行 `python Tools/preview_levels.py`，用浏览器打开 `Builds/秦淮六曲.html`。任点一曲开始播放，拖动时间轴查看续弯、穿织与收结。此页直接读取打包时的路线和伴奏，显示俯视投影，不运行 Unity、判分或写入存档。

### 金陵三结（第九至十一关）

运行 `python Tools/preview_butterfly.py`，用浏览器打开 `Builds/蝶影试样/金陵三结.html`。生成需要 Python 3、NumPy 和支持 libvorbis 的 FFmpeg。各结也单独导出内嵌伴奏的 HTML、走线 JSON 和 OGG。游戏里从绳结谱底部第 09 至 11 关进入，各关独立保存手动最佳成绩。

选择金陵蝶影、团锦结或盘长结，点击「重看收紧」可直接跳到收尾。网页用固定视角展示 5 秒收紧，游戏镜头在前 1.6 秒转向俯视并固定，方便观察结心合拢、外耳回收和尾绳抽长。`pullDelays` 按路径采样点记录收紧延迟，旧谱保留原有插值。三款均按游戏节奏改编，传统编法仍待核对。

### 调整新关卡

1. 在 `Tools/compose_levels.py` 调整曲线、节拍或音型，运行 `python Tools/compose_levels.py` 重建第 3 至 8 关的 JSON。
2. 运行 `python Tools/score_levels.py` 生成六首 Ogg 伴奏。此步骤需要带 libvorbis 的 FFmpeg。
3. 第 9 至 11 关在 `Tools/preview_butterfly.py` 调整，运行 `python Tools/preview_butterfly.py --install` 同步生成网页、Unity 走线和伴奏。
4. 运行 `python Tools/check_levels.py` 检查第 3 至 11 关的节拍间隔、时间和路程的双向映射、交点净空与方向、收结轨迹、音乐时长及资源 GUID。再生成试听页检查改动。

## URP 平涂试样

使用 Unity 2022.3.62f2c1 和 URP 14.0.12，保持 Gamma 色彩空间。Graphics 指向 `Assets/JinlingKnot/Rendering/JinlingPipeline.asset`，六档 Quality 继承它。使用 Forward、4× MSAA 和 SRP Batcher，关闭 HDR、相机颜色复制和深度纹理。请从工程根目录打开，首次导入需等待包解析。

- 调绳子请改 `Assets/JinlingKnot/Resources/JinlingSilk.mat`，下一次 Play 会克隆该材质。横向增宽默认 1.4，只影响水平方向。渐变由屏幕位置决定，暗色由下穿轨迹决定。走线时在上层到达后显色，收紧时跟随两段绳路的交点。
- 建筑底色来自 `Generated/Materials`，重建场景时由 `ProjectSetup.ArtColor` 生成。绳、城、水使用 `PrintSurface.hlsl` 的固定屏幕像素颗粒。HUD 保持独立。
- `Generated/Materials/water.mat` 控制倒影浓度，设为 0 停止反射相机提交。运行时反射目标为半宽、最多 960 像素，排除水面层 4 和绳线特效层 30。相机不额外执行全屏纸纹 Pass。

## 秦淮水岸界面

游戏场景通过 `KnotUI` 创建主菜单、设置、选关、起拍、游玩 HUD、暂停、重试和结算。菜单底图使用 `Resources/QinhuaiRiver.png`，丝线和图标由 uGUI 顶点生成。游玩时保留 3D 跟随镜头，屏幕边缘以渐变衬托文字。中央节奏圈随线头位置收缩，底部动作提示在可输入时变为金色。必做动作与可选轻点的判定窗口重叠时，优先显示必做动作。

- 布局和样式在 `QinhuaiMenu.cs`、`QinhuaiHud.cs`、`QinhuaiLayout.cs`、`QinhuaiWash.cs` 中调整。
- `QinhuaiPanels.cs` 和 `QinhuaiBackdrop.cs` 负责暂停、重试和结算。暂停和重试时取一帧游戏画面，在 GPU 上缩小并叠加青蓝遮罩，退出时释放。批处理模式跳过画面捕获。旧 UIReview 场景、弹窗预制体和拆件工具保留作旧稿参考。
- 收紧结束后展示 2 秒完整绳结，再显示结算。结算和绳结谱共用 `KnotSilhouette.cs`，按最终绳路的实际交点和高度绘制穿插，密集交点处局部收细。
- 验收时请打开 `Assets/JinlingKnot/Scenes/JinlingKnot.unity`，检查音量、静音和全屏、选关起拍、左右键提示、演示接管和暂停恢复。可用 `--knot-capture` 检查字体、底图、HUD 点击区域、节拍和结算按钮跳转。

### 局内 HUD 低保真

下载 [局内 HUD 对照试样](Design/金陵绳结-局内HUD低保真.html)，在浏览器里离线打开。按 A 看线头旁的操作提示，按 B 看固定在下方的提示。点击「播放节拍」可对照第一关的连续八拍，点击「换个镜头」可检查另一幅场景中的遮挡。按左右方向键切换到暂停、重试和结算等状态。

试样使用两张游戏静帧，无声模拟界面，分数仅作排版示例。两个方案均未接入游戏，不会读取或修改存档。

### 早期界面试样

下载 [金陵绳结界面试样](Design/金陵绳结-界面试样.html) 后用浏览器打开，按数字键 1 到 8 查看主菜单、选关、游玩、暂停、成结、重试、设置和起拍。试样使用前两关的演示数据，独立于 Unity 内的实际界面和存档。

## 目录

- `Assets/JinlingKnot`：玩法、场景、Shader、迁移资源与编辑器构建工具。
- `Assets/JinlingKnotUI`：UI 图片、字体、预制件和交互脚本。
- `Packages` / `ProjectSettings`：Unity 依赖与工程配置。
- `Tools/bake_shore_distance.py`：静态岸线距离烘焙工具，修改城市几何后运行 `python3 Tools/bake_shore_distance.py`。
- `SourceManifest.json`：原 Godot 迁移输入的内容哈希；运行项目不依赖原 Godot 工程。

## 验证

在项目根目录运行 `python Tools/check_urp.py` 检查管线、材质和 Shader 入口。Windows 可追加 `--data "<Unity 安装目录>/Editor/Data" --fxc "<Windows SDK 路径>/fxc.exe"`，用对应版本的 URP 头文件离线编译 D3D11 顶点和片元程序。该检查不会启动 Unity。用 Windows 预览版执行 `JinlingKnot.exe --knot-capture <输出目录>` 可运行十一关自动演示与精准手动输入模拟、切关和存档键检查，验证选关点击区域，沿结算页从第八关进入最后三关并截图，最后回到第一关。仍需在实机上核对音画同步、交点、收紧与重开、倒影朝向、HUD 和材质。

迁移 URP 前，本地 macOS / Apple M4 已完成构建及无窗口流程验证：36 项玩法检查、UI 流程、选关与按钮事件、转场、倒计时顺序及计时冻结。自动演示完成得分 5000，包含 13 次续弯、13 次穿织、28 次轻点。这是本地验证记录，尚未配置 CI。

## 字体许可

Noto Sans CJK 的 SIL Open Font License 随字体保留在 `Assets/JinlingKnot/Resources/OFL.txt` 与 `Assets/JinlingKnotUI/Fonts/OFL.txt`。

标题、关名和动作使用 Noto Serif SC 的字重 550 静态子集 Qinhuai Serif，保留原字库版权及 OFL 许可。增加关名或宋体用字后，安装 fonttools，运行 `python Tools/subset_display_font.py "<NotoSerifSC-VF.ttf 文件路径>"` 重新生成字体。
