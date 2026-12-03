# Shift Game

## Game Off 2026 · Shifter: The Lost Kingdom

Open `ShifterTheLostKingdom` in Unity 6000.3.21f1 to play or build the seven-chapter campaign. The original jam submission and the latest bug fixes are available separately.

- [Original jam source · 0.6.3](https://github.com/kairuihe/shift-game/tree/5edc9e74356e88cec77b888bd54cd6215bd93758/ShifterTheLostKingdom)
- [Current campaign source](https://github.com/kairuihe/shift-game/tree/chapter/crown-aqueduct/ShifterTheLostKingdom)
- [Play on itch.io](https://kairui-he.itch.io/shift-the-lost-kingdom)

## 主分支项目

Unity 项目位于仓库的 `shift/` 文件夹中。

## 打开项目

1. 使用 GitHub Desktop 克隆本仓库。
2. 安装 Unity **6000.3.21f1**。
3. 在 Unity Hub 中选择 Add / 从磁盘添加项目，选择克隆目录下的 `shift` 文件夹。
4. 首次打开时，等待 Unity 恢复依赖包并生成本机缓存。

## 团队协作

- 开始工作前先 Fetch / Pull；每项功能使用独立分支，完成后通过 Pull Request 合并到 `main`。
- 提交 `Assets/`、`Packages/`、`ProjectSettings/`，并始终将资源与对应的 `.meta` 文件一起提交。
- `Library/`、`Temp/`、`Logs/`、`UserSettings/` 和本机 IDE 文件由 Git 自动忽略。
- 保持项目设置中的 **Visible Meta Files** 和 **Force Text**。
- 移动或重命名资源时在 Unity 编辑器中操作；多人修改同一场景或 Prefab 前先协调分工。
- 提交前在 Unity 中保存场景和资源；提交后点击 Push origin，队友才能获取更新。
