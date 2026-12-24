感谢 [雨落丶星尘（YuuLuo）](https://space.bilibili.com/52652082) 开发的 [SpireAdvisor](https://github.com/YuuLuo/spire-advisor) 和 [SpireNet](https://github.com/YuuLuo/spirenet)，也感谢 [黑糖小小姐（Ink Spark）](https://space.bilibili.com/392781262) 开发的 [Ink Spark's Fight Helper](https://steamcommunity.com/sharedfiles/filedetails/?id=3833912666)。

**B 站视频** · [SpireAdvisor 介绍与安装指南](https://www.bilibili.com/video/BV1a9kxznECc/) · [Ink Spark 战斗求解器介绍](https://www.bilibili.com/video/BV1gr4t6AEqr/)

# AdvisorLink v1.2.0 · 双求解器联动

**联机只需自己安装，队友无需安装。** 只有想看建议的玩家需要安装 AdvisorLink、SpireAdvisor、Ink Spark 战斗助手和模型权重。

下载 **AdvisorLink-1.2.0.zip**，把其中的 `AdvisorLink` 文件夹放进游戏 `mods` 目录（或直接订阅 [Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3861726807)）。旧联动版请先移出 `mods`。自动生成的 Source code 压缩包只供开发使用。

## v1.2.0 更新亮点

- **600 局 A10 实测验证**：同种子配对测试中，整体胜率由纯网络 **93.00%（558/600）** 提升至首次全量联动 **99.17%（595/600，+6.17 pp，42 局负转胜、0 局双负）**，静默猎手、故障机器人、愚者三个角色达成 **100/100**；对全部 5 例胜转负应用 v1.2.0 修复与实机自适应 Boss 宽度后，定向重测 **5/5 全部通关**。
- **纯提示模式补齐选牌语义（`select.kind`）**：修复回合初手牌消耗弹窗（如烘焙手套、暴政）在纯提示模式下缺少 `exhaust` / `discard` / `upgrade` 语义导致的异常推荐。
- **新增 `THE_GAMBIT`（孤注一掷）非致死安全护栏**：本回合不会致死且敌方总剩余生命值较高时自动拦截高风险即死牌并当步回退给 SpireAdvisor，处于本回合必死局面时自动放行。
- **面板交互优化**：战斗面板默认停靠右上角，支持拖动并持久化保存位置，展开区域自动向屏幕内侧避让。
- **Boss 战斗自适应宽度**：普通战与精英战 512，前两幕 Boss 2048，最终 Boss 4096（末幕双 Boss 仅第二场使用 4096）。

适配 Windows 游戏 v0.115.0。请另装 [SpireAdvisor v1.9.0](https://github.com/YuuLuo/spire-advisor/releases/tag/v1.9.0)、[Ink Spark's Fight Helper 0.1.46](https://steamcommunity.com/sharedfiles/filedetails/?id=3833912666) 和 [六角色权重](https://github.com/YuuLuo/spirenet/releases)。详见[安装及按键说明](https://github.com/baiye24/AdvisorLink#安装)。
