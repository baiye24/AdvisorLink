感谢 [雨落丶星尘（YuuLuo）](https://space.bilibili.com/52652082) 开发的 [SpireAdvisor](https://github.com/YuuLuo/spire-advisor) 和 [SpireNet](https://github.com/YuuLuo/spirenet)，也感谢 [黑糖小小姐（Ink Spark）](https://space.bilibili.com/392781262) 开发的 [Ink Spark's Fight Helper](https://steamcommunity.com/sharedfiles/filedetails/?id=3833912666)。

**B 站视频** · [SpireAdvisor 介绍与安装指南](https://www.bilibili.com/video/BV1a9kxznECc/) · [Ink Spark 战斗求解器介绍](https://www.bilibili.com/video/BV1gr4t6AEqr/)

# AdvisorLink v1.2.1 · 局内切换 SL / NoSL

## v1.2.1 更新日志

**战斗中按 F1，或点击战斗面板上的模式按钮，就能切换打法。** 按钮左边是当前模式，右边写着切换后的模式。例如看到 `NoSL · 切到 SL [F1]`，说明当前只用 SpireAdvisor。按 F2 可以找回隐藏的战斗面板。

| 当前模式 | 战斗中出牌、选牌 | 战斗外的卡牌奖励、地图、商店和事件 |
| --- | --- | --- |
| **SL** | 优先使用 Ink Spark 搜索。搜索无法给出建议或触发安全保护时，由 SpireAdvisor 接手 | SpireAdvisor |
| **NoSL** | 只用 SpireAdvisor，停用 Ink Spark 搜索、托管和联动额外提供的铁甲战士出牌重排 | SpireAdvisor |

- **首次安装**时，如果保留 Ink Spark 0.1.46 的默认设置，战斗会使用 **SL**。从旧版升级会沿用原有提示开关。原来开启（`hint=1`）进入 SL，关闭（`hint=0`）进入 NoSL。切换后会记住选择。
- **切换时**清除旧推荐，忽略尚未返回的旧结果，按当前局面重新判断。单人切回 SL 后，如需 Ink 托管，请在战斗面板里重新开启。
- **SL / NoSL 只决定建议来源**，不会自动存档、读档或禁止手动读档。两种模式都需要安装两个原作和模型。联机只提示本机玩家，联机会有更多复杂情况，如果出现错误可以反馈。

## 从旧版升级

先退出游戏，按原来的安装方式更新。已有依赖版本匹配时，保留原作、配置和模型即可。

- **Steam 订阅用户**保留[原订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3861726807)，等 Steam 下载完成后再启动，无需另装 ZIP。
- **手动安装用户**将旧的 `mods\AdvisorLink` 移到 `mods` 外备份，解压 [AdvisorLink-1.2.1.zip](https://github.com/baiye24/AdvisorLink/releases/download/v1.2.1/AdvisorLink-1.2.1.zip)，把新的 `AdvisorLink` 文件夹放进 `mods`。
- **从手动改用工坊**时先把本地旧联动移出 `mods`，再订阅。请勿同时加载两份联动。

## 安装

适配 Windows 版《杀戮尖塔 2》v0.115.0。首次安装请按以下顺序操作。

1. 退出游戏。如果装过旧合并版，将其整个目录移到 `mods` 外，保留设置和模型。
2. 从 [SpireAdvisor v1.9.0 正式发布页](https://github.com/YuuLuo/spire-advisor/releases/tag/v1.9.0) 下载 SpireAdvisor-v1.9.0-STS2-v0.115.0.zip。把压缩包内 mod 目录下的 SpireAdvisor 整个文件夹复制到游戏 mods 目录。不要同时启用工坊旧版。
3. 在 [Steam 工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3833912666) 订阅 Ink Spark's Fight Helper，适配版本为 0.1.46。已有相同版本的本地原版时只启用一份。
4. 从 [SpireNet Releases](https://github.com/YuuLuo/spirenet/releases) 下载适配的六角色权重。将解压后的 .pt 文件直接放入 `%LOCALAPPDATA%\SpireAdvisor\models`。已安装同一套权重可直接复用。原版 SpireAdvisor 首次运行可能需要联网准备 Python 环境。
5. 在 [Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3861726807) 订阅 AdvisorLink，或下载 [AdvisorLink-1.2.1.zip](https://github.com/baiye24/AdvisorLink/releases/download/v1.2.1/AdvisorLink-1.2.1.zip) 手动安装，二选一。手动安装后确认游戏目录下有 `mods\AdvisorLink\AdvisorLink.dll` 和 `mods\AdvisorLink\AdvisorLink.json`。GitHub 的 Source code 压缩包不含 DLL。
6. 在游戏模组列表启用 SpireAdvisor、XiaoSpireHint 和 AdvisorLink，联动放在两个原作之后。按 F11 把角色模型设为自动。
7. 游戏日志出现 `[AdvisorLink] Ready / v1.2.1` 表示联动初始化成功。如果出现 `Integration disabled`，请核对原作版本与文件，联机时请先停用自动操作。

## 快捷键

| 默认按键 | 功能 |
| --- | --- |
| **F1** | 切换 SL / NoSL，也可点击战斗面板上的模式按钮 |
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

AdvisorLink v1.2.1 for Windows (STS2 v0.115.0) requires SpireAdvisor v1.9.0, Ink Spark's Fight Helper v0.1.46 and SpireNet weights. Use either the Workshop subscription or the release ZIP. Press F1 or click the combat panel to switch between SL (Ink Spark first) and NoSL (SpireAdvisor only). Fresh installs start in SL with Ink's default settings. Upgrades keep your previous hint setting. F2 toggles the combat panel, F3 stops the current long search, F8 toggles the advisor and F11 opens its settings. Neither mode reloads saves. Co-op advice is local only.
