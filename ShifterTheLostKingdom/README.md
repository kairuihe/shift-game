# Shifter: The Lost Kingdom

## 英雄步态（0.6.2）

五位英雄的步行与跑步参考了卡内基梅隆大学动捕库的步态数据，按各自的腿长和武器姿势编排。自由移动时，空手随对侧腿前摆；持械瞄准时，角色可以侧步或后撤，脚掌在承重的一段贴住地面。[CMU Graphics Lab Motion Capture Database](https://mocap.cs.cmu.edu/)

The data used in this project was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217.

## 五位英雄的模型（0.6.1）

Stone、Halo、Iris、Flora 和 Trace 使用各自贴图包中的网格和原始 UV。每位英雄的颜色图为 2048 × 2048，法线、金属度与光滑度共用一张 512 × 512 表面图。Unity 材质和图片位于 `Assets/Shifter/Art/HeroPaint/`。

五个可编辑的 Blender 文件位于 `ArtSource/Shifter/`。游戏加载同名 FBX，身体跟随骨架，武器单独装配，Trace 投掷时会从手里放出回旋刃。

## 七章战役（0.6.0）

标题画面可进入剧情、继续当前进度，或在「章节选择」重玩已解锁的章节。每章的序幕有独立插画、地点与人物证词，按 Enter 或点击「继续」出发。在暂停菜单中可重看序幕。教学和七章分别保存检查点。已完成旧三章的 0.5 存档可直接进入第四章。

| 章节 | 这次要解决的事 | Unity 场景 |
| --- | --- | --- |
| 一 · 断流王城 | 让主渠复流后，护送第一车清水通过征收岗，交给药房。 | `CrownAqueduct.unity` |
| 二 · 雾港钟楼 | 校准领港钟、重新放下栈桥，再回应雾中船员的呼号，把幸存者带到海图桌。 | `MistHarbor.unity` |
| 三 · 黑冠天文台 | 解开双盘、取下黑冠，前往底片工坊还原被删去的地下维修图。 | `BlackCrownObservatory.unity` |
| 四 · 烬炉矿城 | 重接矿轨和蒸汽供能，让被困的夜班矿工回到井口。 | `EmberfallMine.unity` |
| 五 · 荆棘温室 | 协助育种人传粉、调整苗床，将仅存的粮种送过征收区。 | `ThornGlasshouse.unity` |
| 六 · 潮下档案馆 | 依水位打开卷柜、越过封条，按照年代重组能指认伪造契约的证词。 | `DrownedArchive.unity` |
| 七 · 黎明王座 | 将回路接回三地，护送灯舟，取得两席签署并公开废令。 | `DawnThrone.unity` |

带元素纹章的护盾需要对应英雄击破。Iris 的冰剑、蓄力或霜束能破焰盾，Stone 的锤击能破矿盾，Halo 的光能破幽影盾。注意盾上的纹章、破裂声和碎片，然后选择追击或换形。后四章首领会换盾并呼叫援军。三种护盾与长盾兵的正面物理格挡分别判定。

正式场景位于 `Assets/Shifter/Scenes/`。七章插画在 `Assets/Shifter/Resources/Shifter/Chronicle/`，英雄 Blender 源文件在 `ArtSource/Shifter/`。在 Unity 中打开任意剧情场景并点击 Play 可从该章序幕开始。

## 教学试玩 0.2.3 · 余烬修复所

从主菜单选择「进入教学」。W 向屏幕上方前进，A 和 D 水平移动。跳过断槽，在发光印记旁按 F 解锁换形。击败近卫后，可用 Stone 推石渡渠，也可用 Flora 从右侧藤梯绕到高处。消灭射手，在北门按 F 进入五间训练室。

每间训练室要求用指定英雄完成一次有效的技能交互、用该英雄的武器命中室内守卫，并击败守卫。画面会显示当前目标，开门时会自动保存。第五间之后可以自由换形，在炉心中庭击败近卫与射手，再到北侧拱门按 F 结束教学。

| 训练室 | 英雄与武器 | 技能目标 |
| --- | --- | --- |
| 重锤压力房 | Stone · 石锤 | 在左侧铜轨旁用 E 推动配重 |
| 守灯人回廊 | Halo · 法杖光弹 | 在右侧铭碑旁用 E 照亮铭文 |
| 霜轮泵室 | Iris · 冰剑 | 瞄准近卫或右侧转动的闸轮，用 E 冻结目标 |
| 根网渡槽 | Flora · 种子藤网 | 靠近断槽边的绿芽，用 E 生长藤桥 |
| 影栅哨站 | Trace · 回旋镖 | 在蓝绿色栅栏前用 E 进入影行，向前穿过栅栏 |

### 操作

| 操作 | 按键 |
| --- | --- |
| 移动、跳跃 | WASD、空格 |
| 普攻、蓄力攻击 | 短按左键后松开，或长按左键后松开 |
| 瞄准 | 按住右键 |
| 顺序换形 | 轻按并松开 Shift |
| 指定形态 | 长按 Shift 打开五张牌，用鼠标或方向键选牌后松开 Shift，也可按 1–5 |
| 形态技能 | E |
| 拾取、进入藤梯、开启北门、结束教学 | F |
| 攀爬 | W / S，空格跳离 |
| 暂停、恢复 | Esc |

「从检查点继续」会恢复已保存的形态、生命与通行进度。死亡后可选「从检查点重试」。上一版教学的水渠检查点也能继续前往新的训练室。

### 运行发行版

- **macOS**　解压 macOS 包并打开 `Shifter.app`。程序支持 Apple 芯片和 Intel Mac。
- **Windows 64 位**　解压整个 Windows 包，在解压后的文件夹里运行 `Shifter.exe`。请将 `Shifter_Data` 和运行库保留在同一目录中。
- **Web**　将 Web 包内容放到静态 HTTP 或 HTTPS 站点，打开 `index.html`。本机试玩时，在 `index.html` 所在目录运行 `python3 -m http.server 8765 --bind 127.0.0.1`（Windows 可用 `py -3 -m http.server 8765 --bind 127.0.0.1`），然后打开 `http://127.0.0.1:8765/`。使用支持 WebGL 2 的桌面浏览器及键盘、鼠标。继续网页版检查点时，请使用同一浏览器和网址。

批量导出可调用 `ShifterGame.WorkshopBuild.MacPlayer`、`WindowsPlayer` 或 `WebPlayer`。对应输出环境变量为 `SHIFTER_APP_PATH`（`.app` 路径）、`SHIFTER_WINDOWS_PATH`（`.exe` 路径）和 `SHIFTER_WEB_PATH`（网页目录）。

### 在 Unity 中打开

在 Unity Hub 选择 **Add → Add project from disk**，选中仓库内整个 `ShifterTheLostKingdom` 目录。使用 **Unity 6000.3.21f1** 打开 `Assets/Shifter/Scenes/EmberWorkshop.unity`，然后点 **Play**。游戏使用 URP 17.3.0 和 Input System 1.20.0。

| 工程位置 | 内容 |
| --- | --- |
| `ArtSource/Shifter/` | 可编辑的 Blender 模型，含五位英雄、敌人、水利设施和教学道具 |
| `Assets/Shifter/Resources/Shifter/` | 游戏内 FBX、封面、五张插画角色牌、表面纹理、攻击笔触图集、字体和音效 |
| `Assets/Shifter/Scenes/EmberWorkshop.unity`、`Assets/Shifter/Workshop/` | 教学场景、材质和静态网格 |
| `Assets/Shifter/Art/` | 角色与道具材质、漫画描线着色器、远景铸造厂和水渠拱廊插画 |
| `Assets/Shifter/Scripts/ShifterTraining.cs`、`ShifterLevel.cs` | 五间训练室、炉心中庭、前区分路、机关与检查点 |
| `Assets/Shifter/Scripts/ShifterPlayer.cs`、`ShifterCombat.cs`、`ShifterEnemy.cs`、`ShifterInk.cs` | 输入、战斗判定、命中反馈、弹道和敌人状态 |
| `Assets/Shifter/Scripts/ShifterSession.cs`、`WorkshopUI.cs` | 镜头、存档、选牌、教学目标与菜单 |

标题、角色牌、场景插画和部分材质纹理由生成式绘画制作。角色和场景道具使用本项目的 Blender 模型；声音采用为本项目制作的合成音轨。字体授权见 `Assets/StreamingAssets/Licenses/`。
