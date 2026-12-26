感谢 [雨落丶星尘（YuuLuo）](https://space.bilibili.com/52652082) 开发的 [SpireAdvisor](https://github.com/YuuLuo/spire-advisor) 和 [SpireNet](https://github.com/YuuLuo/spirenet)，也感谢 [黑糖小小姐（Ink Spark）](https://space.bilibili.com/392781262) 开发的 [Ink Spark's Fight Helper](https://steamcommunity.com/sharedfiles/filedetails/?id=3833912666)。

**B 站视频** · [SpireAdvisor 介绍与安装指南](https://www.bilibili.com/video/BV1a9kxznECc/) · [Ink Spark 战斗求解器介绍](https://www.bilibili.com/video/BV1gr4t6AEqr/)

## AI 辅助安装提示词

可以复制下面整段文字，发给能操作你电脑的 AI 助手。

```text
请帮我在 Windows 上安装或升级《杀戮尖塔 2》的 AdvisorLink v1.2.5。
先阅读 https://github.com/baiye24/AdvisorLink 的安装说明，检查游戏目录、已装版本和模型。游戏运行中请等我退出，保留存档、设置和权重。
1. 已订阅 AdvisorLink 就让 Steam 更新。手动安装请从 GitHub v1.2.5 Release 下载 AdvisorLink-1.2.5.zip，备份旧版到 mods 外，只保留一份联动。
2. 检查 SpireAdvisor v1.9.0，缺少时从 https://github.com/YuuLuo/spire-advisor/releases/tag/v1.9.0 安装压缩包内的 mod/SpireAdvisor。
3. 检查 Ink Spark's Fight Helper 0.1.46，缺少时引导我订阅 https://steamcommunity.com/sharedfiles/filedetails/?id=3833912666 。
4. 从 https://github.com/YuuLuo/spirenet/releases 补齐六角色权重，将 .pt 文件直接放入 %LOCALAPPDATA%\SpireAdvisor\models。
事件预测已内置，无需安装 Event Outcome Preview 或 RandomForeseer。
完成后列出安装路径和待办，说明怎样启用三个 Mod、用 F11 选择自动模型、用 F1 切换 SL / NoSL，以及怎样在日志中确认 [AdvisorLink] Ready / v1.2.5。
```

# AdvisorLink v1.2.5 · 内置先古和问号事件预测

## v1.2.5 更新日志

**SL 模式现在会在先古和问号事件中，结合本局能预测到的奖励给出建议。** 无需额外安装 Event Outcome Preview 或 RandomForeseer（随机数预测）。

- **SL 模式下**，AdvisorLink 复制本局的随机状态，推算卡牌、遗物、药水及部分升级、变牌和附魔结果，再交给 SpireAdvisor 评估各个选项。**NoSL 模式**沿用原顾问的判断。
- **推荐列表、百分比和高亮的显示样式不变，分值和首选可能改变**，不增加预览弹窗。百分比表示模型对该选项的推荐权重，不能据此推算通关概率。
- **单人和联机都能使用**，联机只提示你本人。共享事件按相应选项生效后的结果评估，不预测队友投票，也不代你投票。
- **无法预测时沿用原顾问信息**。本版不预测水晶球小游戏的隐藏格子或后续战斗胜负。高亮标出模型根据当前局面最推荐的选项。

单人 A10 实机对照（铁甲战士，种子 `EVENTSL004`）中，测试程序在不保存的对局里依次打开涅奥和玩偶室，在每页切换模式。涅奥仍推荐卷轴箱，权重从 64.7% 升至 71.1%。玩偶室从 NoSL 推荐失去 5 点生命、二选一（95.5%），改为 SL 推荐失去 15 点生命、三选一（50.4%）。此时二选一的权重为 48.6%，两种选择很接近。这些数字只描述这个局面的模型判断。

## v1.2.3 更新日志

**修复收起设置或切换到 NoSL 后，战斗面板仍占用大片屏幕的问题。**

- **SL 模式**下，展开设置时面板会变大，收起后宽度和高度都会恢复紧凑。
- **切换到 NoSL** 时，即使设置仍展开，面板也会缩到只容纳标题和模式按钮的大小。
- 保留已保存的面板位置。此次更新只调整界面布局，快捷键和战斗建议逻辑不变。

## v1.2.2 更新日志

**修复单人和联机战斗中，反复切换 SL / NoSL 可能误提示「结束回合」的问题。**

- **局面没变时**，切回 SL 会复用相同请求的结果。例如 Ink Spark 原本建议「痛击」，你还没出牌就切到 NoSL 再切回来，仍会看到「痛击」。
- **局面变化后**，联动会重新判断。例如你出了牌、使用了药水，或队友击败了当前目标。联机仍只给本机玩家提示。
- 本次修复保留合理的「结束回合」建议。切换模式不会替你出牌或结束回合。

## SL / NoSL 怎么选

**按 F1 切换 SL / NoSL，战斗中也可点击面板上的模式按钮。** 按钮左边是当前模式，右边写着切换后的模式。例如看到 `NoSL · 切到 SL [F1]`，说明当前只用 SpireAdvisor。按 F2 可以找回隐藏的战斗面板。

| 当前模式 | 战斗中出牌、选牌 | 先古和问号事件 | 卡牌奖励、地图、商店 |
| --- | --- | --- | --- |
| **SL** | 优先由 Ink Spark 搜索。搜索无结果或触发安全保护时由 SpireAdvisor 接手 | SpireAdvisor 结合内置预测给出建议 | SpireAdvisor |
| **NoSL** | 只用 SpireAdvisor，停用 Ink Spark 搜索、托管和联动提供的铁甲战士出牌重排 | SpireAdvisor 原版建议 | SpireAdvisor |

- **首次安装**时，如果保留 Ink Spark 0.1.46 的默认设置，战斗会使用 **SL**。从旧版升级会沿用原有提示开关。原来开启（`hint=1`）进入 SL，关闭（`hint=0`）进入 NoSL。切换后会记住选择。
- **单人模式**下，切到 NoSL 会关闭 Ink 托管。切回 SL 后，如需托管，请在战斗面板里重新开启。
- **切换模式不会自动存档或读档**，也不影响手动读档。两种模式都需要安装两个原作和模型。联机只提示本机玩家，联机会有更多复杂情况，如果出现错误可以反馈。

## 从旧版升级

退出游戏后，只需将 AdvisorLink 更新到 v1.2.5。已有依赖版本匹配时，保留原作、配置和模型即可。

- **Steam 订阅用户**保留[原订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3861726807)，等 Steam 下载完成后再启动，无需另装 ZIP。
- **手动安装用户**将旧的 `mods\AdvisorLink` 移到 `mods` 外备份，解压 [AdvisorLink-1.2.5.zip](https://github.com/baiye24/AdvisorLink/releases/download/v1.2.5/AdvisorLink-1.2.5.zip)，把新的 `AdvisorLink` 文件夹放进 `mods`。
- **从手动改用工坊**时先把本地旧联动移出 `mods`，再订阅。请勿同时加载两份联动。

## 安装

适配 Windows 版《杀戮尖塔 2》v0.115.0。首次安装请按以下顺序操作。**事件预测已内置，装好联动、两个原作和模型权重即可使用。**

1. 退出游戏。如果装过旧合并版，将其整个目录移到 `mods` 外，保留设置和模型。
2. 从 [SpireAdvisor v1.9.0 正式发布页](https://github.com/YuuLuo/spire-advisor/releases/tag/v1.9.0) 下载 SpireAdvisor-v1.9.0-STS2-v0.115.0.zip。把压缩包内 mod 目录下的 SpireAdvisor 整个文件夹复制到游戏 mods 目录。不要同时启用工坊旧版。
3. 在 [Steam 工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3833912666) 订阅 Ink Spark's Fight Helper，适配版本为 0.1.46。已有相同版本的本地原版时只启用一份。
4. 从 [SpireNet Releases](https://github.com/YuuLuo/spirenet/releases) 下载适配的六角色权重。将解压后的 .pt 文件直接放入 `%LOCALAPPDATA%\SpireAdvisor\models`。已安装同一套权重可直接复用。原版 SpireAdvisor 首次运行可能需要联网准备 Python 环境。
5. 在 [Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3861726807) 订阅 AdvisorLink，或下载 [AdvisorLink-1.2.5.zip](https://github.com/baiye24/AdvisorLink/releases/download/v1.2.5/AdvisorLink-1.2.5.zip) 手动安装，二选一。手动安装后确认游戏目录下有 `mods\AdvisorLink\AdvisorLink.dll` 和 `mods\AdvisorLink\AdvisorLink.json`。GitHub 的 Source code 压缩包不含 DLL。
6. 在游戏模组列表启用 SpireAdvisor、XiaoSpireHint 和 AdvisorLink，联动放在两个原作之后。按 F11 把角色模型设为自动。
7. 游戏日志出现 `[AdvisorLink] Ready / v1.2.5` 表示联动初始化成功。如果出现 `Integration disabled`，请核对原作版本与文件，联机时请先停用自动操作。
8. 想使用事件预测时，请在进入事件前切到 SL。顾问仍在原位置显示建议，无需单独开启预览窗口。

## 快捷键

| 默认按键 | 功能 |
| --- | --- |
| **F1** | 切换 SL / NoSL，同时控制事件预测。战斗中也可点击面板上的模式按钮 |
| **F2** | 显示或隐藏战斗面板，不改变模式 |
| **F3** | 在 SL 模式提前结束本次长搜索，保留 SL 模式 |
| **F6** | 切换顾问推荐高亮 |
| **F7** | 切换顾问详情 |
| **F8** | 显示或隐藏 SpireAdvisor 顾问面板 |
| **F9** | 单人辅助操作，需在顾问设置中启用 |
| **F10** | 单人切换 SpireAdvisor 自动操作 |
| **F11** | 打开 SpireAdvisor 设置，选择自动模型 |

F6 至 F11 以你的顾问键位设置为准。NoSL 只关闭 Ink 的托管，若想完全手动出牌，请同时检查顾问的自动操作设置。联机时不代打、不代选、不投票。

[完整安装说明](https://github.com/baiye24/AdvisorLink#安装) · [反馈问题](https://github.com/baiye24/AdvisorLink/issues)

## English

In SL mode, AdvisorLink uses a copy of the current random state to forecast rewards for supported Ancient and question-mark event choices. SpireAdvisor evaluates the options and shows its recommendations in the usual list with the usual percentage labels and highlighting. NoSL uses the original event advice. No extra prediction mod is required. The Crystal Sphere minigame is outside the scope of this release. Co-op advice is local only and never casts a vote.

AdvisorLink v1.2.5 for Windows (STS2 v0.115.0) requires SpireAdvisor v1.9.0, Ink Spark's Fight Helper v0.1.46 and SpireNet weights. Install AdvisorLink through the Workshop or extract `AdvisorLink-1.2.5.zip` into the game's `mods` folder. Keep only one copy. Press F1 to switch between SL and NoSL. In combat, you can also click the mode button. SL prioritizes Ink Spark for combat. NoSL uses SpireAdvisor alone. Fresh installs start in SL with Ink's default settings. Upgrades keep your previous hint setting. F2 toggles the combat panel, F3 stops the current long search, F8 toggles the advisor and F11 opens its settings. Neither mode reloads saves.
