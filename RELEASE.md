感谢 [雨落丶星尘（YuuLuo）](https://space.bilibili.com/52652082) 开发的 [SpireAdvisor](https://github.com/YuuLuo/spire-advisor) 和 [SpireNet](https://github.com/YuuLuo/spirenet)，也感谢 [黑糖小小姐（Ink Spark）](https://space.bilibili.com/392781262) 开发的 [Ink Spark's Fight Helper](https://steamcommunity.com/sharedfiles/filedetails/?id=3833912666)。SpireAdvisor是很棒的求解器，不过实测下来存在部分局内犯糖的问题。黑糖小小姐也是我很喜欢的up，看了她的作品之后，刚好感觉能解决AI局内犯糖的问题，于是想开发一下把两者优点结合的 AdvisorLink mod。再次感谢两位的佳作！

**B 站视频** · [SpireAdvisor 介绍与安装指南](https://www.bilibili.com/video/BV1a9kxznECc/) · [Ink Spark 战斗求解器介绍](https://www.bilibili.com/video/BV1gr4t6AEqr/)

# AdvisorLink v1.1.0 · 双求解器联动

**联机只需自己安装，队友无需安装。** 只有想看建议的玩家需要安装 AdvisorLink、SpireAdvisor、Ink Spark 战斗助手和模型权重。当前适配的游戏版本允许双方的这三个 Mod 安装情况不同。联机会有更多复杂情况，如果出现错误可以反馈。

下载 **AdvisorLink-1.1.0.zip**，把其中的 AdvisorLink 文件夹放进游戏 mods 目录。旧联动版请先移出 mods。自动生成的 Source code 压缩包只供开发使用。

- 战斗优先显示 Ink Spark 建议，地图、奖励、商店和事件使用 SpireAdvisor。
- 普通战和精英战搜索宽度为 512，前两幕 Boss 为 2048，最终 Boss 为 4096。末幕双 Boss 仅第二场使用 4096。
- 单人可使用自动操作，联机仅提示本人。

适配 Windows 游戏 v0.115.0。请另装 [SpireAdvisor v1.9.0](https://github.com/YuuLuo/spire-advisor/releases/tag/v1.9.0)、[Ink Spark’s Fight Helper 0.1.46](https://steamcommunity.com/sharedfiles/filedetails/?id=3833912666) 和 [六角色权重](https://github.com/YuuLuo/spirenet/releases)。详见[安装及按键说明](https://github.com/baiye24/AdvisorLink#安装)。