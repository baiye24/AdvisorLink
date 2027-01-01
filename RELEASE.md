感谢 [雨落丶星尘（YuuLuo）](https://space.bilibili.com/52652082) 开发的 [SpireAdvisor](https://github.com/YuuLuo/spire-advisor) 和 [SpireNet](https://github.com/YuuLuo/spirenet)，也感谢 [黑糖小小姐（Ink Spark）](https://space.bilibili.com/392781262) 开发的 [Ink Spark's Fight Helper](https://steamcommunity.com/sharedfiles/filedetails/?id=3833912666)。

**B 站视频** · [SpireAdvisor 介绍与安装指南](https://www.bilibili.com/video/BV1a9kxznECc/) · [Ink Spark 战斗求解器介绍](https://www.bilibili.com/video/BV1gr4t6AEqr/)

# AdvisorLink v1.2.16 · 减少机器人全息取牌时的重复等待

单人 SL 自动战斗时，打出全息后可直接开始选牌，取牌后仍按设定速度出下一张牌。保留原有选牌搜索和局面校验。

已有通用顾问的玩家只需更新 AdvisorLink，原有设置和模型可继续使用。

**正式版 v0.111.1 和公测版 v0.115.0 可以共用一套联动和顾问。** 装好通用包后，退出游戏，在 Steam 切换分支，等更新完成再启动。联动和顾问会自动选择对应版本，无需更换前置。可在游戏目录的 `release_info.json` 中核对 `version`。

| 你的安装方式 | 本次需要的文件 | 包内内容 |
| --- | --- | --- |
| 已订阅 [AdvisorLink](https://steamcommunity.com/sharedfiles/filedetails/?id=3861726807) | 保留订阅，等 Steam 更新。首次改用通用顾问时另下 [SpireAdvisor-1.9.0-Universal-Windows.zip](https://github.com/baiye24/AdvisorLink/releases/download/v1.2.16/SpireAdvisor-1.9.0-Universal-Windows.zip) | 仅顾问，联动由工坊提供 |
| 手动安装，尚无通用顾问 | [AdvisorLink-1.2.16-Universal-Windows.zip](https://github.com/baiye24/AdvisorLink/releases/download/v1.2.16/AdvisorLink-1.2.16-Universal-Windows.zip) | 联动和顾问 |
| 手动安装，已有通用顾问 | [AdvisorLink-1.2.16.zip](https://github.com/baiye24/AdvisorLink/releases/download/v1.2.16/AdvisorLink-1.2.16.zip) | 仅联动 |

三种方式都需另装 [Ink Spark's Fight Helper 0.1.46](https://steamcommunity.com/sharedfiles/filedetails/?id=3833912666) 和 [SpireNet 标准模式权重](https://github.com/YuuLuo/spirenet/releases)。已有匹配的 Ink 和权重可以复用。GitHub 的 Source code 压缩包不含编译好的 DLL。

**为什么订阅后还要下载顾问？** 通用顾问是基于 SpireAdvisor 1.9.0 的非官方适配包，需启动本地 Python 推理服务。[Mega Crit 的工坊规则](https://megacrit.com/sts2-mod-rules/)限制模组启动外部程序及运行 Python、PowerShell 脚本。因此原工坊条目只提供通用联动，顾问通过 GitHub 单独分发。

[项目主页](https://github.com/baiye24/AdvisorLink) · [v1.2.16 下载页](https://github.com/baiye24/AdvisorLink/releases/tag/v1.2.16) · [反馈问题](https://github.com/baiye24/AdvisorLink/issues)

## v1.2.16 更新日志

单人 SL 自动战斗时，打出全息后可直接开始选牌，取牌后仍按设定速度出下一张牌。保留原有选牌搜索和局面校验。

## v1.2.15 更新日志

多人联机换房时清空旧提示，忽略上一房间迟到的建议。进入新房间后立即重新扫描，切换求解器时同步清理面板。

联机扫描中途出错时，允许再次处理相同画面。推理服务明确返回普通错误后，同一画面最多自动重试一次。旧战斗中已取消的搜索不再阻挡新战斗使用本人的有效顾问建议。单人模式沿用原有逻辑。

正式版与公测版共通过 30 项状态检查，覆盖换房、旧回包、接管与释放、异常恢复和单人分支隔离。新房间会立即请求扫描，建议返回时间仍受本地推理服务和联机同步影响。

## v1.2.14 更新日志

遇到「真理石板」时，顾问首次建议砸碎石板，恢复 20 点生命。如果已经开始解读，顾问会建议放弃，避免继续损失生命上限。

SL 和 NoSL 均适用。单人自动爬塔按同一规则执行，联机事件仍由玩家手动选择。若安全选项不可用，自动操作会暂停，等待手动选择。

正式版 v0.111.1 和公测版 v0.115.0 共通过 24 项决策测试，覆盖初始页面、解读后页面、选项换位及安全选项缺失等情况。尚未在游戏内实际触发该事件验证。

## v1.2.13 更新日志

联机拿到静默猎手的「刀刃交响曲」或故障机器人的「休眠」后，Ink Spark 0.1.46 会拒绝包含这些牌的战斗请求，后续战斗也会反复报错。本次更新修复了这两张牌和休眠生效后的报错。

兼容处理只修改交给求解器的战斗副本，实际出牌仍使用原牌。搜索时用 BLADE_OF_INK 和 CHILL 近似估算本人的收益，可能高估虚弱效果或算错冰霜球数量，未模拟队友收益。

公测版 v0.115.0 游戏内回放了 17 个请求，覆盖各牌堆、升级牌、选牌、梦魇复制和休眠状态，均返回有效指令。尚未验证真人联机整局。

## v1.2.12 更新日志

修复超过四人时顾问无法正常读取战斗状态的问题。顾问按本人视角读取手牌、药水和战斗记录，保留场上的队友与敌人。自动出牌和结束回合仍按真实玩家身份执行。四人及以下沿用原有逻辑。

**五人实测**　在 Windows 本机用测试扩容插件和 ENet 连接五个独立客户端，关闭 Steam。公测版 SL 与正式版 NoSL 均由第五位玩家按 F10，首战第一回合分别按 Advisor 建议打出 2 张和 3 张牌并结束回合。五端记录一致，其余四人保持手动。尚未验证跨机器 Steam 联机、六人以上或整局通关。

## v1.2.11 更新日志

**联机每局默认只给建议。** 进入联机对局后按 **F10**，或点击顾问齿轮 →「自动操作与打法」→「本人自动战斗」，关闭设置后开始。再次按 F10 或关闭同一开关即可恢复手动。单人仍用这个开关启停「自动爬塔」。

| 联机时 | 开启「本人自动战斗」后 |
| --- | --- |
| 本人的战斗 | 可以出牌、用药、结束本人回合。SL 优先采用 Ink Spark 建议，NoSL 使用 SpireAdvisor |
| 无法确认操作归属的选择 | 等你手动处理。不会操作队友，也不会启用 Ink 的单人接管 |
| 地图、事件、投票、奖励、商店等战斗外界面 | 只提供建议，由你手动操作。结算后不会自动开新局 |

**v1.2.11 双人实测**　Windows 本机通过游戏的 ENet 连接两个独立客户端，关闭 Steam 接入。正式版 NoSL 和公测版 SL 均由客机开启自动战斗，主机保持手动。首战第一回合双方记录的出牌顺序与结束回合状态一致，只有客机角色出牌并结束回合。先古事件和地图均等待手选，正式版还确认了事件奖励等待手选。未验证跨机器 Steam 联机、整局通关或所有角色与战斗选牌。

只有想使用这些功能的玩家需要安装，队友无需安装。SL 可能读取本人牌序，无法预测队友操作。联机会有更多复杂情况，如果出现错误可以反馈。

## 安装

1. 退出游戏。把要替换的旧 Mod 文件夹移到 `mods` 外备份，保留设置、模型和存档。停用重复副本，包括已订阅的旧版顾问。每个 Mod 只启用一份。
2. 按上表解压到游戏的 `mods`。确认 `mods\SpireAdvisor\SpireAdvisor.json` 存在，保留完整的 `SpireAdvisor` 目录和其中的 `Stable` 子目录。**手动安装联动**时再放入整个 `AdvisorLink` 文件夹，保留 `AdvisorLink.dll`（含正式版）、`AdvisorLink.Beta.dll` 和 `AdvisorLink.json`。已订阅联动时无需再放本地联动。
3. 安装 Ink Spark 0.1.46。将标准模式的 `.pt` 文件直接放入 `%LOCALAPPDATA%\SpireAdvisor\models` 供两版共用，旧顾问目录中的模型也可移回 `mods\SpireAdvisor\models`。首次启动可能需要联网准备 Python 环境。
4. 启用 SpireAdvisor、XiaoSpireHint 和 AdvisorLink，联动最后加载。重启游戏，点击顾问齿轮或按 **F11** 选择「自动按角色匹配」，确认服务已连接并加载当前角色模型。进入事件前切到 SL 即可使用内置预测。
5. 在游戏用户目录的 `logs\godot.log`（默认 `%APPDATA%\SlayTheSpire2\logs\godot.log`）查找 `[SpireAdvisor] Selected` 和 `[AdvisorLink] Ready / v1.2.16`。两行应同为 `Stable 0.111.1` 或同为 `Beta 0.115.0`。Ready 表示联动已初始化。出现 `Integration disabled` 时检查游戏版本、重复副本和目录是否完整。

## 从旧版升级

- **此前按分支安装顾问**时，请按上表换成通用顾问一次。已有通用顾问的玩家只需更新联动。从手动安装改用工坊时，把本地 `mods\AdvisorLink` 移出 `mods`。
- **公测版设置**保存在 `mods\SpireAdvisor\SpireAdvisor.config.json`。从旧手动版复制同名文件到这里。从工坊版顾问迁移且本地没有该配置时，可从 `%LOCALAPPDATA%\SpireAdvisor\` 复制，保留已有设置。
- **正式版设置**独立保存。旧顾问目录中的 `SpireAdvisor.config.json` 可复制到 `mods\SpireAdvisor\Stable\`。原先保存在 `%LOCALAPPDATA%\SpireAdvisorStable` 的设置可留在原处。
- **存档**请分支内续玩。若同时保留两套游戏，请分开游戏目录、游戏用户目录和本地 Ink 配置。Steam 云存档和工坊订阅仍可能共享，联动不会隔离存档。

## AI 辅助安装提示词

可以复制下面整段文字，发给能操作你电脑的 AI 助手。

```text
请帮我在 Windows 上安装或升级《杀戮尖塔 2》的 AdvisorLink v1.2.16。
先读 https://github.com/baiye24/AdvisorLink/releases/tag/v1.2.16 ，检查游戏目录 release_info.json 的 version 是否为正式版 v0.111.1 或公测版 v0.115.0，核对已装 Mod 和模型。等游戏退出，备份旧版到 mods 外，保留设置、权重和存档，不跨分支续玩。
1. 已订阅 https://steamcommunity.com/sharedfiles/filedetails/?id=3861726807 就保留订阅，等 Steam 更新联动，缺通用顾问时从本次 Release 安装 SpireAdvisor-1.9.0-Universal-Windows.zip。
2. 手动安装用 AdvisorLink-1.2.16-Universal-Windows.zip，已含联动和通用顾问。已有通用顾问只更新联动，用 AdvisorLink-1.2.16.zip。把各 Mod 完整目录放到 mods，保留联动两个 DLL、JSON 及顾问的 Stable 子目录。每个 Mod 只启用一份。
3. 按顾问目录的安装说明.txt 分开迁移两版配置，保留已有设置。检查 Ink Spark's Fight Helper 0.1.46（https://steamcommunity.com/sharedfiles/filedetails/?id=3833912666），从 https://github.com/YuuLuo/spirenet/releases 补齐标准模式权重，将 .pt 直接放入 %LOCALAPPDATA%\SpireAdvisor\models。事件预测已内置，无需安装 Event Outcome Preview 或 RandomForeseer。
4. 说明怎样启用三个 Mod、让联动最后加载、用顾问齿轮设置自动匹配模型和切换 SL / NoSL，以及怎样用鼠标或 F10 启停单人自动爬塔和联机本人自动战斗。联机每局默认关闭，战斗外全部手选。
完成后列出安装路径和待办，说明如何在 godot.log 核对 [SpireAdvisor] Selected 与 [AdvisorLink] Ready / v1.2.16 的分支一致，以及如何确认服务和模型。未运行的步骤请明确标注。
```

## v1.2.10 更新日志

联动自动识别正式版 v0.111.1 和公测版 v0.115.0，沿用同一个工坊条目。战斗面板默认用 F4，可通过 `key_panel` 自定义。

**v1.2.10 实机验证**　Windows 正式版和公测版使用相同的联动 DLL，在独立的铁甲战士 A10 测试局中分别加载 Stable 和 Beta。两局均从设置开启 SL 自动爬塔，完成涅奥选择、地图选路和 Ink 首次自动出牌。使用本地游戏进程，关闭存档与 Steam 接入，未测试全程通关或联机。

**既有实测范围**　此前的 v1.2.9 正式版独立包在铁甲战士单人 A10 中，SL 和 NoSL 均打到第 4 层第二场战斗。记录仅覆盖开局流程，不能据此推断 v1.2.10 通关率或联机表现。正式版复用现有标准权重，未针对旧版重新训练。

## v1.2.9 更新日志

**按 F4 显示或隐藏战斗面板，F2 留给游戏反馈。** 修复手动修改 `key_panel` 后，游戏保存设置时把按键改回 F2 的问题。F1 切换打法、F3 停止搜索的操作不变。

## v1.2.8 更新日志

**第三幕第二个首领战，找到能赢的路线后可以直接开打。** SL 搜索超过 3 秒且 Ink Spark 已找到能赢的路线时，战斗面板会显示预计掉血。

- **单人接管中**，点击「直接开打」或按 **F3** 就会提前结束搜索，采用当前结果。不操作就继续搜索，算完照常出牌，无需确认。
- **手动或联机时**，可点击「查看当前建议」或按 **F3** 查看搜索结果。联机推演只代表本机视角，队友的行动可能改变结果。
- 此版本未调整其他战斗、NoSL 和事件预测。

已用游戏和前置模组的程序集模拟核对提示条件，尚未在实际的第三幕双首领战中验证。

## v1.2.7 更新日志

**修复了首回合可能一直空手、看不到选牌窗口的问题。** 例如，携带「工具箱」时，游戏要先让你选一张无色牌，再抽起始手牌。旧版可能在这一步隐藏选牌窗口，求解器持续忙碌时，游戏就会一直等下去。

- **单人 SL 自动爬塔**会保留开局选牌窗口，由 SpireAdvisor 完成选择。看到「等待开局结算」时无需切换模式。发牌和开局效果结算完毕、游戏允许出牌后，Ink Spark 会自动接管战斗。
- **单独开启 Ink 接管**时，遇到开局三选一，Ink 会等窗口可以点击后再选。停止接管或切回顾问时，联动会清理未完成的选牌请求。
- **NoSL** 继续由 SpireAdvisor 决策。原快捷键和鼠标入口不变。

升级时请保留原配置与权重。[查看升级步骤](https://github.com/baiye24/AdvisorLink#从旧版升级)

**实测范围**　铁甲战士单人 A10，种子 `EVENTSL004`，测试对局加入「工具箱」。模拟求解器在隐藏选牌时持续忙碌，旧版出现空手等待。新版在相同条件下连续两场都完成了选牌、抽牌和出牌。NoSL 自动爬塔和单独使用 Ink 接管也已验证。本次未测试整局通关或多人联机。

**如果首回合仍卡住**，请在重启游戏前，按 Win + R 打开 `%APPDATA%\SlayTheSpire2\logs`，保留 `godot.log`。若已重启，请找出问题时段的带日期日志。[反馈时](https://github.com/baiye24/AdvisorLink/issues)请附截图、角色、SL 或 NoSL 模式，以及是否开启自动爬塔或战斗接管。

## v1.2.6 更新日志

**只用鼠标就能启停单人自动爬塔。** 点击右上角顾问面板的齿轮，在设置顶部的「自动操作与打法」中选择 **SL · 求解器联动** 或 **NoSL · 纯顾问**，开启「自动爬塔」，然后点击「关闭」开始。

| 你的选择 | 战斗由谁操作 | 事件、卡牌奖励、路线和商店 |
| --- | --- | --- |
| **SL + 自动爬塔** | 自动启用 Ink Spark 接管，无需每场战斗单独打开 | SpireAdvisor 处理，先古和问号事件会参考内置预测 |
| **NoSL + 自动爬塔** | SpireAdvisor 出牌，Ink Spark 不参与 | SpireAdvisor 按原有方式处理 |
| **关闭自动爬塔** | 同时停止自动接管，恢复手动出牌 | 继续显示建议，由你操作 |

- 单人 SL 下的「Ink 接管节奏」可选**慢速、正常、快速或极速**。节奏只影响 Ink Spark，顾问的操作延迟仍在原设置中调整。若 Ink Spark 无解或不可用，顾问会继续打完这场战斗，下一场再尝试使用 Ink Spark。
- 战斗中点击面板上的**「爬塔设置」**可暂停自动操作，改好设置后关闭窗口即可继续。想立刻恢复手动，点击**「停止自动爬塔」**。若已打出的牌正在等待选牌，Ink Spark 可能会用默认选项完成这次结算。
- 若只想让 Ink Spark 负责战斗，保持自动爬塔关闭，在单人 SL 战斗面板单独开启「接管」。
- 原快捷键全部保留。**F1** 切换 SL / NoSL，**F10** 启停单人自动爬塔，**F11** 打开顾问设置。联机每局可按 F10 单独开启本人自动战斗。

如遇需要你确认的特殊界面，请手动处理。单人想连续开新局，还需另行启用「结算后自动开新局」。

**实测范围**　铁甲战士单人 A10，种子 `EVENTSL004`。测试程序在游戏里用鼠标事件操作面板，两种模式都自动完成了涅奥事件、选路、首战和战后领奖，回到地图后成功停止。SL 首战由 Ink Spark 自动出牌，NoSL 全程由 SpireAdvisor 操作。本次未测试整局通关或多人联机。

## v1.2.5 更新日志

**SL 模式现在会在先古和问号事件中，结合本局能预测到的奖励给出建议。** 无需额外安装 Event Outcome Preview 或 RandomForeseer（随机数预测）。

- **SL 模式下**，AdvisorLink 复制本局的随机状态，推算卡牌、遗物、药水及部分升级、变牌和附魔结果，再交给 SpireAdvisor 评估各个选项。**NoSL 模式**沿用原顾问的判断。
- **推荐列表、百分比和高亮的显示样式不变，分值和首选可能改变**，不增加预览弹窗。百分比表示模型对该选项的推荐权重，不能据此推算通关概率。
- **单人和联机都能使用事件预测**，联机时事件始终由你手选。共享事件按相应选项生效后的结果评估，不预测队友投票，也不代你投票。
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
- **局面变化后**，联动会重新判断。例如你出了牌、使用了药水，或队友击败了当前目标。联机时，建议面向本机玩家。
- 本次修复保留合理的「结束回合」建议。切换模式不会替你出牌或结束回合。

## SL / NoSL 怎么选

**点击顾问齿轮选择 SL / NoSL，也可按 F1 切换。** 战斗面板的模式按钮左边是当前模式，右边写着切换后的模式。例如看到 `NoSL · 切到 SL [F1]`，说明当前只用 SpireAdvisor。按面板快捷键（默认 F4）可以找回隐藏的战斗面板。

| 当前模式 | 战斗中出牌、选牌 | 先古和问号事件 | 卡牌奖励、地图、商店 |
| --- | --- | --- | --- |
| **SL** | 优先由 Ink Spark 搜索。搜索无结果或触发安全保护时由 SpireAdvisor 接手 | SpireAdvisor 结合内置预测给出建议 | SpireAdvisor |
| **NoSL** | 只用 SpireAdvisor，停用 Ink Spark 搜索、托管和联动提供的铁甲战士出牌重排 | SpireAdvisor 原版建议 | SpireAdvisor |

- **首次安装**时，如果保留 Ink Spark 0.1.46 的默认设置，战斗会使用 **SL**。从旧版升级会沿用原有提示开关。原来开启（`hint=1`）进入 SL，关闭（`hint=0`）进入 NoSL。切换后会记住选择。
- **单人自动爬塔中**，切到 NoSL 会停止 Ink 接管，由顾问继续操作。切回 SL 后，战斗会重新启用 Ink 接管。只想自己操作时，关闭自动爬塔并保持战斗接管关闭。
- **切换模式不会自动存档或读档**，也不影响手动读档。两种模式都需要通用顾问、Ink Spark 和模型。

## 快捷键

| 默认按键 | 功能 |
| --- | --- |
| **F1** | 切换 SL / NoSL，同时控制事件预测。战斗中也可点击面板上的模式按钮 |
| **F3** | 在 SL 模式提前结束本次长搜索，保留 SL 模式 |
| **F4** | 显示或隐藏战斗面板，不改变模式，可修改 `key_panel` |
| **F6** | 切换顾问推荐高亮 |
| **F7** | 切换顾问详情 |
| **F8** | 显示或隐藏 SpireAdvisor 顾问面板 |
| **F9** | 单人辅助操作，需在顾问设置中启用 |
| **F10** | 单人启停自动爬塔。联机启停本局本人自动战斗，战斗外保持手动 |
| **F11** | 打开或关闭顾问设置，可选模型、打法及自动操作。Ink 接管节奏仅限单人 |

**更换战斗面板快捷键**　打开与 `XiaoSpireHint.dll` 同目录的 `settings.txt`，把 `key_panel` 那一行改成单个键名，例如 `key_panel=Home`。保存后约两秒生效，重新启动游戏也会保留。本地安装通常在 `mods\XiaoSpireHint`，工坊订阅通常在 `steamapps\workshop\content\2868840\3833912666`。

旧版的 F2、Ink Spark 原版的 F10 和空值都会改用 F4，以免同时打开游戏反馈或启停自动爬塔。自定义时请避开其他功能已用的键。

F6 至 F11 以你的顾问键位设置为准。切换 SL / NoSL 会保留本局的自动操作开关状态。若要恢复手动操作，请按 F10 关闭自动操作。

[完整安装说明](https://github.com/baiye24/AdvisorLink#安装) · [反馈问题](https://github.com/baiye24/AdvisorLink/issues)

## English

**Five or more players** · Use a separate lobby expansion mod. Press F10 to toggle combat automation for your own character. Tested with five local ENet clients on stable (NoSL) and beta (SL). All five clients agreed on the fifth player’s cards and end of turn in the opening round. Larger groups and cross-machine Steam sessions remain untested.

**AdvisorLink v1.2.16 and the universal SpireAdvisor 1.9.0 package support Windows stable v0.111.1 and beta v0.115.0.** After installation, close the game, change branches in Steam, wait for the update, then restart. Both mods select the matching build automatically. Keep saves on their original branch.

- **Workshop users** can keep the [existing subscription](https://steamcommunity.com/sharedfiles/filedetails/?id=3861726807). Install the [universal advisor](https://github.com/baiye24/AdvisorLink/releases/download/v1.2.16/SpireAdvisor-1.9.0-Universal-Windows.zip) once from GitHub. It starts a local Python service, which [Mega Crit’s Workshop rules](https://megacrit.com/sts2-mod-rules/) restrict.
- **Manual installation** uses the [bundle with both mods](https://github.com/baiye24/AdvisorLink/releases/download/v1.2.16/AdvisorLink-1.2.16-Universal-Windows.zip). If you already have the universal advisor, use the [AdvisorLink-only ZIP](https://github.com/baiye24/AdvisorLink/releases/download/v1.2.16/AdvisorLink-1.2.16.zip).
- Back up old folders outside `mods`. Copy each complete folder into `mods` and keep one enabled copy per mod. Preserve the advisor’s `Stable` subfolder. Restore `SpireAdvisor.config.json` to `mods\SpireAdvisor` for beta or `mods\SpireAdvisor\Stable` for stable. Existing stable settings in `%LOCALAPPDATA%\SpireAdvisorStable` can stay there.
- Install [Ink Spark 0.1.46](https://steamcommunity.com/sharedfiles/filedetails/?id=3833912666) and [standard SpireNet weights](https://github.com/YuuLuo/spirenet/releases) separately. Put the `.pt` files in `%LOCALAPPDATA%\SpireAdvisor\models`. Load AdvisorLink last. In `godot.log`, check that `[SpireAdvisor] Selected` and `[AdvisorLink] Ready / v1.2.16` show the same branch. Check the connection and character model in the advisor panel.

**Co-op starts with advice only each run.** Press **F10** or use **Advisor settings → Automation & Strategy → Auto-battle for me** to enable or disable combat automation for your own character. It can play your cards, use your potions and end your turn. SL prioritizes Ink Spark suggestions. NoSL uses SpireAdvisor. Handle prompts manually when the game cannot confirm whose choice it is. Routes, events, votes, rewards, shops and all other out-of-combat decisions stay manual. Co-op never controls teammates, activates Ink’s solo pilot or starts a new run automatically.

**v1.2.9 moves the combat panel to F4.** Edit `key_panel` in the `settings.txt` next to `XiaoSpireHint.dll`, for example `key_panel=Home`. Your choice survives saving and restarting. F2 and F10 map to F4 to avoid conflicts with game feedback and Auto-Play.

**v1.2.8 adds a prompt for the second boss in Act 3.** When an SL search lasts over three seconds and Ink Spark finds a winning line, the combat panel shows the estimated HP loss. During solo takeover, click **Play now** or press **F3** to use the current result. Ignore the prompt to keep searching. During manual play or co-op, use **Show advice** to inspect the result.

**v1.2.7 fixes a first-turn stall.** When an effect such as Toolbox requires a choice before the opening draw, solo SL Auto-Play lets SpireAdvisor handle the visible choice. Ink Spark takes over once you can play cards.

For solo play, click the gear on the advisor panel. Under **Automation & Strategy**, choose **SL · Ink Spark** or **NoSL · Advisor**, enable **Auto-Play**, then close settings. In solo SL, Ink Spark takes over combat at the selected pace and SpireAdvisor handles the rest. In solo NoSL, SpireAdvisor handles all decisions. Open settings to pause or turn off Auto-Play to stop combat takeover. F1, F10 and F11 still switch the mode, toggle Auto-Play and open settings, respectively.

In SL mode, AdvisorLink uses a copy of the current random state to forecast rewards for supported Ancient and question-mark event choices. SpireAdvisor evaluates the options and shows its recommendations in the usual list with the usual percentage labels and highlighting. NoSL uses the original event advice. No extra prediction mod is required. The Crystal Sphere minigame is outside the scope of this release. Co-op advice is local only and never casts a vote.

Fresh installs start in SL with Ink's default settings. Upgrades keep your previous hint setting. F4 toggles the combat panel by default, F3 stops the current long search, F8 toggles the advisor and F11 opens its settings. Neither mode reloads saves.
