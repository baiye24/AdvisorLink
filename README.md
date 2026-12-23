感谢 [雨落丶星尘（YuuLuo）](https://space.bilibili.com/52652082) 开发的 [SpireAdvisor](https://github.com/YuuLuo/spire-advisor) 和 [SpireNet](https://github.com/YuuLuo/spirenet)，也感谢 [黑糖小小姐（Ink Spark）](https://space.bilibili.com/392781262) 开发的 [Ink Spark's Fight Helper](https://steamcommunity.com/sharedfiles/filedetails/?id=3833912666)。SpireAdvisor是很棒的求解器，不过实测下来存在部分局内犯糖的问题。黑糖小小姐也是我很喜欢的up，看了她的作品之后，刚好感觉能解决AI局内犯糖的问题，于是想开发一下把两者优点结合的 AdvisorLink mod。再次感谢两位的佳作！

**B 站视频** · [SpireAdvisor 介绍与安装指南](https://www.bilibili.com/video/BV1a9kxznECc/) · [Ink Spark 战斗求解器介绍](https://www.bilibili.com/video/BV1gr4t6AEqr/)

![AdvisorLink](banner.png)

## AI 辅助安装提示词

可以复制下面整段文字，发给能操作你电脑的 AI 助手让它帮你一键完成。

```text
请帮我在 Windows 上安装《杀戮尖塔 2》的 AdvisorLink v1.1.0。
先阅读 https://github.com/baiye24/AdvisorLink 的安装说明，
自动定位 Steam 游戏目录，核对游戏版本、已装 Mod 和已有权重。
如果游戏正在运行，请等我自行退出。保留存档和配置，备份冲突的旧版。

1. 从上述仓库的 v1.1.0 Release 下载 AdvisorLink-1.1.0.zip。
   如果已通过工坊安装同版，就复用它，不要重复安装。
2. 从 https://github.com/YuuLuo/spire-advisor/releases/tag/v1.9.0
   安装 SpireAdvisor，使用压缩包里的 mod/SpireAdvisor 文件夹。
3. 检查 Ink Spark's Fight Helper 0.1.46。若缺少，请引导我订阅
   https://steamcommunity.com/sharedfiles/filedetails/?id=3833912666
4. 从 https://github.com/YuuLuo/spirenet/releases 补齐六角色权重，
   将 .pt 文件直接放入 %LOCALAPPDATA%\SpireAdvisor\models。

完成后列出安装路径和仍需我操作的步骤，告诉我如何启用三个 Mod、
用 F11 选择自动模型，以及怎样在日志中确认出现 [AdvisorLink] Ready。
如果你无法操作我的电脑，请按上述顺序一步步指导我。
```

# AdvisorLink 1.1.0 独立联动版

适用于 Windows 版《杀戮尖塔 2》v0.115.0。需要分别安装以下两个原作和模型权重。玩家请下载 Release 中的安装包，源码压缩包不含 DLL。

[项目主页](https://github.com/baiye24/AdvisorLink) · [下载玩家安装包](https://github.com/baiye24/AdvisorLink/releases/latest) · [反馈问题](https://github.com/baiye24/AdvisorLink/issues)

AdvisorLink 协调两个独立安装的 Mod。战斗中优先显示 Ink Spark 的出牌和选牌建议，地图、奖励、商店与事件由 SpireAdvisor 提供建议。单人保留自动操作，联机只给自己提示。

**联机只需自己安装，队友无需安装。** 只有想看建议的玩家需要安装 AdvisorLink、SpireAdvisor、Ink Spark 战斗助手和模型权重。当前适配的游戏版本允许双方的这三个 Mod 安装情况不同。联机会有更多复杂情况，如果出现错误可以反馈。

## 安装

1. 退出游戏。升级前先将旧联动 Mod 整个移出 mods，重新启用 AdvisorLink。若以前安装过合并版，先将其整个目录移到 mods 外，保留个人配置和模型。不要在合并版上覆盖安装。
2. 从 [SpireAdvisor v1.9.0 正式发布页](https://github.com/YuuLuo/spire-advisor/releases/tag/v1.9.0) 下载 SpireAdvisor-v1.9.0-STS2-v0.115.0.zip。把压缩包内 mod 目录下的 SpireAdvisor 整个文件夹复制到游戏 mods 目录。不要同时启用工坊旧版。
3. 在 [Steam 工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3833912666) 订阅 Ink Spark’s Fight Helper，适配版本为 0.1.46。已有相同版本的本地原版时只启用一份。
4. 从 [SpireNet Releases](https://github.com/YuuLuo/spirenet/releases) 下载适配的六角色权重。将解压后的 .pt 文件直接放入 `%LOCALAPPDATA%\SpireAdvisor\models`。已安装同一套权重可直接复用。原版 SpireAdvisor 首次运行可能需要联网准备 Python 环境。
5. 下载 Release 中的 AdvisorLink-1.1.0.zip，将解压后的 AdvisorLink 文件夹放入游戏 mods 目录，确认文件位于 `mods\AdvisorLink\AdvisorLink.dll` 和 `mods\AdvisorLink\AdvisorLink.json`。在游戏的模组列表启用 SpireAdvisor、XiaoSpireHint 和 AdvisorLink。若手动排序，把 AdvisorLink 放在另外两个之后。
6. 在 F11 中将角色模型设为自动。成功加载后，游戏日志中出现 `[AdvisorLink] Ready`。若显示 `Integration disabled`，当前原版文件与适配版本不匹配，请勿依赖联动或联机限制。

## 战斗搜索宽度

普通怪和精英使用 512，普通 Boss 使用 2048，最后一幕的最终 Boss 使用 4096。末幕双 Boss 时第一场使用 2048，第二场使用 4096。出牌与战斗中的选牌提示沿用同一宽度。离开 Boss 战后恢复 512。

此策略对单人和多人本机提示均生效。F2 打开战斗面板后，设置中的宽度显示 Auto。不会把 Boss 宽度写回个人配置。4096 可能延长等待时间，按 F3 可提前结束长搜索。尚未验证整体胜率提升。

## 使用

- F1 切换 Ink 战斗提示，F2 开关战斗面板，F3 提前停止长搜索。F6 至 F11 留给顾问。原版 Ink 的自动操作和速度快捷键在联动时停用，单人仍可从 F2 面板操作。
- Ink 正在搜索或显示推荐时，顾问让出提示。战斗无法给出建议时由顾问接手。商店、地图、奖励和事件保留顾问逻辑。战士在顾问接手时会对部分手牌进行回合内的斩杀与防御搜索。
- 联机时只提示本机玩家，不代打、不代选、不投票。Ink 使用本机角色和实际敌人状态进行单人视角推演，可读取本人的实际牌序。不会推演队友的后续操作，不完整支持队友目标牌、多人专属联动和自定义角色。队友改变局面后需等待重新计算。
- 本版通过运行时补丁协调原版模块，两位原作者更新二进制文件后可能需要重新适配。
- 退出游戏后将 AdvisorLink 移出 mods 可解除联动，恢复两个原版各自的行为。原版不提供这里的多人适配。

AdvisorLink 是非官方联动组件，未打包两位作者的模组、求解核心和权重。


## 从源码构建

需要 .NET 9 SDK 和上述两个原版 Mod。将示例路径换成你的游戏与工坊安装目录。在仓库根目录运行以下 PowerShell 命令。

```powershell
dotnet build AdvisorLink.csproj -c Release -p:GameDir="D:\SteamLibrary\steamapps\common\Slay the Spire 2" -p:InkDir="D:\SteamLibrary\steamapps\workshop\content\2868840\3833912666"
```

InkDir 指向含 XiaoSpireHint.dll 的文件夹。本地安装在游戏 mods/XiaoSpireHint 时可省略该参数。将 bin/Release/net9.0 中的 AdvisorLink.dll 和 AdvisorLink.json 复制到 mods/AdvisorLink。仓库不含原作 DLL、模型或游戏文件。联动按两个依赖的具体程序集版本标识检查兼容性，即使版本号相同，重新编译的 DLL 也可能不匹配。

## English

AdvisorLink is an unofficial integration for SpireAdvisor v1.9.0 and Ink Spark’s Fight Helper v0.1.46 on Windows. Install both original mods and the SpireNet weights separately. Ink takes priority during combat. SpireAdvisor handles route, reward, event and shop advice. Only players who want local advice need the three mods and model weights. Teammates can play without them. Live co-op compatibility has not been verified.
