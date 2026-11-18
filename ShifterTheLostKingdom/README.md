# Shifter: The Lost Kingdom

## 试玩「余烬修复所」

在 Unity Hub 中选择 **Add → Add project from disk**，打开仓库内的整个 `ShifterTheLostKingdom` 文件夹。使用 Unity **6000.3.21f1**，打开 `Assets/Shifter/Scenes/EmberWorkshop.unity`，点击 **Play → 进入教学**。项目使用 URP 17.3.0 和 Input System 1.20.0。独立版可以离线运行。

先跳过断槽，在发光印记旁按 F。击败近卫后，可以用 Stone 把石块推进水渠，再从对岸的台阶进攻；也可以让 Flora 在右侧维修台前长出藤梯，从上方接近射手。北门是本次教学的终点。

| 操作 | 按键 |
| --- | --- |
| 相对镜头移动、跳跃 | WASD、空格 |
| 普攻、蓄力攻击 | 短按左键后松开，或长按左键后松开 |
| 瞄准 | 按住右键 |
| 顺序换形 | 轻按并松开 Shift |
| 选择形态 | 长按 Shift 打开五张牌，点击卡牌、按 1–5，或用方向键选中后松开 Shift |
| 形态技能 | E |
| 拾取、进梯、离开关卡 | F |
| 攀爬 | W / S，空格跳离 |
| 暂停、恢复 | Esc |

### 五种形态

| 形态 | 武器 | 教学中可以尝试的技能 |
| --- | --- | --- |
| Stone | 石锤 | 把金色导轨上的方石推入缺口，从石面走到对岸 |
| Halo | 悬环法杖 | 照亮检修间的隐藏地纹，换形后光球仍会跟随 |
| Iris | 冰剑 | 冻住近卫，或对准检修间的闸轮使其暂停 |
| Flora | 竹筐与藤蔓投射器 | 抛网攻击，或在水渠右侧的绿芽旁生长藤梯 |
| Trace | 回旋镖 | 横移改变回程飞镖路径，或用影行穿过标记的栅栏 |

### 工程入口

| 路径（相对于 Unity 工程目录） | 内容 |
| --- | --- |
| `Assets/Shifter/Scenes/EmberWorkshop.unity` | 主菜单和可编辑的教学场景 |
| `Assets/Shifter/Prefabs/Apprentice.prefab` | 共享移动根、碰撞体、五形态移动与战斗参数 |
| `Assets/Shifter/Scripts/ShifterPlayer.cs` | 输入、移动、换形、瞄准、招式与技能冷却 |
| `Assets/Shifter/Scripts/ShifterCombat.cs`、`ShifterEnemy.cs` | 攻击判定、投射物、状态效果和敌人预警 |
| `Assets/Shifter/Scripts/ShifterLevel.cs` | 教学流程、石桥、攀爬、检修间和检查点标志 |
| `Assets/Shifter/Scripts/ShifterWorkshopArchitecture.cs`、`ShifterMasonry.cs` | 场景几何生成与机关外观 |
| `Assets/Shifter/Scripts/ShifterSession.cs`、`WorkshopUI.cs`、`WorkshopAudio.cs` | 菜单、镜头、存档、角色牌、声音 |
| `ArtSource/Shifter/` | 12 个可编辑 Blender 源文件，包括 5 种形态、2 名敌人和 5 件机关装饰 |
| `Assets/Shifter/Resources/Shifter/` | 游戏使用的 FBX、角色头像、标题插画、字体和声音 |
| `Assets/Shifter/Art/Materials/`、`Assets/Shifter/Workshop/` | 角色色板、关卡材质及已烘焙的静态网格 |

到达关键节点会自动保存到本机。「从检查点继续」恢复已保存的形态、生命与道路，死亡后「从检查点重试」会恢复生命。音效与音乐采用本次生成的合成音轨，标题使用生成式插画，角色牌使用本次 Blender 模型渲染的头像。字体授权位于 `Assets/StreamingAssets/Licenses/`。
