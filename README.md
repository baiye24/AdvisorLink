# AdvisorLink Mobile ONNX · 安卓版 v1.3.1

**特别感谢 [Torch1230](https://github.com/Torch1230) 和所有贡献者开发 [CombatSolver 战斗路线求解器](https://github.com/Torch1230/CombatSolver)。** [Steam 创意工坊原作](https://steamcommunity.com/sharedfiles/filedetails/?id=3790899961)

感谢 ydxfkbg1630 提供 [SpireAutopilot](https://github.com/ydxfkbg1630/SpireAutopilot) 安卓轻量版。本包使用其中 0.5.42 版随附的 CombatSolver 1.0.10 内核。感谢 hotwords123 开发 [Random Foreseer](https://github.com/hotwords123/StS2.RandomForeseer)，CombatSolver 的模拟核心使用并修改了该项目的部分代码。

感谢[雨落丶星尘（YuuLuo）](https://space.bilibili.com/52652082/)开发 [SpireAdvisor](https://github.com/YuuLuo/spire-advisor) 和 [SpireNet](https://github.com/YuuLuo/spirenet)，感谢 [OnnxLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3818966822)、[SpireAdvisorONNX](https://steamcommunity.com/sharedfiles/filedetails/?id=3857261684) 和安卓移植作者。

适配包和本分支均保留 CombatSolver 的 [MIT 许可证](third_party/CombatSolver/CombatSolver.LICENSE) 和 [上游来源说明](third_party/CombatSolver/CombatSolver.NOTICE.md)。

**[下载安卓版 v1.3.1](https://github.com/baiye24/AdvisorLink/releases/download/android-v1.3.1/AdvisorLinkMobileONNX-v1.3.1.zip)** · [安装与升级](INSTALL.md) · [更新日志](CHANGELOG.md) · [电脑版](https://github.com/baiye24/AdvisorLink/tree/main)

面向 ARM64 安卓手机、[紫晶启动器 v2.0.5](https://github.com/ModinMobileSTS/SlayTheAmethystModded/releases/tag/v2.0.5) 和《杀戮尖塔 2》v0.115.0。使用手机 CPU 本地推理，无需 Termux、Python、电脑或单独的推理服务。

> [!IMPORTANT]
> 玩家需先自行安装 `OnnxLib-v0.1.1-android-arm64.zip` 和 `SpireAdvisorONNX-v0.4.2-android-touchbar-v3.zip`。同为 0.4.2 的其他构建可能无法接入。本包已内置 CombatSolver，不含这两个前置、模型或 Ink Spark。请停用独立 CombatSolver 和 SpireAutopilot，避免同时接管。

## 手机安装

**把下载好的 AdvisorLink 适配包和 OnnxLib、SpireAdvisorONNX 这两个 ZIP 放在手机的同一个文件夹里即可，无需解压。**

在紫晶中切换到《杀戮尖塔 2》，点「模组 → 导入模组」，再选「导入模组」。打开刚才的文件夹，按 **OnnxLib → SpireAdvisorONNX → AdvisorLinkMobileONNX** 的顺序逐个导入并启用，然后启动游戏。已装好指定版本的两个前置时，只需导入适配包。

[查看分步安装说明](INSTALL.md) · 在触控条的「设置 → AI偏好」中看到「战斗求解（CombatSolver）」，即可确认适配层已加载。

## 战斗求解怎么用

- 打开「设置 → AI偏好 → 战斗求解（CombatSolver）」。默认关闭，关闭时和原来一样由 ONNX 推荐。无需 API 密钥、独立服务或第四个模组。
- 开启后，每次从当前局面向后推演多回合，核对第一步的牌、目标或药水，再把可用的建议排到原面板首位。面板出现「求解首选」表示本次采用了求解结果。百分比仍来自顾问，不代表求解成功率。遇到不支持的内容、没有可用方案或动作不匹配时，保留 ONNX 建议。
- 单人可沿用辅助一步和自动爬塔。联机只给自己建议，不代打、不预测队友接下来的行动。队友改变局面后，按更新后的建议操作。奖励选牌、路线、商店和战斗中的额外选牌仍由原顾问负责。
- 若求解时手机明显发热或等待较久，关闭「战斗求解」即可继续使用原顾问。先古与问号事件预测有独立开关。

## 使用方式

| 场景 | 安卓适配后的操作 |
| --- | --- |
| 单人 | 沿用原顾问的推荐、高亮、触控条、辅助一步和自动爬塔。标准模式支持六角色，恐惧模式限故障机器人。 |
| 多人 | 按本地玩家的角色、手牌、牌组和可选操作给建议。显示「联机只读」后，由本人出牌、选牌、投票和结束回合。 |
| 先古与问号事件 | 到「设置 → AI偏好」打开「先古与问号事件预测」。默认关闭，开启后仍通过原面板显示建议。 |

**验证范围**　在 Windows 脱机游戏环境中，用真实战斗状态和 CombatSolver 验证了战士 A10 单人首回合，以及虚拟双人局中二号位战士的建议。测试使用模拟的 ONNX 回复。安卓真机、触控、跨设备联机和完整爬塔尚未实测，暂无手机性能或胜率数据。

## 从源码构建

使用能编译 .NET 9 的 SDK。将 `GameDataDir` 指向含 `sts2.dll`、`GodotSharp.dll`、`0Harmony.dll` 的 v0.115.0 游戏数据目录，将 `AdvisorDir` 指向解压后含目标版本 `SpireAdvisorONNX.dll` 的目录。将 `CombatSolverDir` 指向从 SpireAutopilot-0.5.42-Android-Workshop.zip 解压的 SpireAutopilot 目录，保留内核 DLL、许可证及来源说明。

```powershell
dotnet build AdvisorLinkMobileONNX.csproj -c Release "-p:GameDataDir=D:\Games\Slay the Spire 2\data_sts2_windows_x86_64" "-p:AdvisorDir=D:\Mods\SpireAdvisorONNX" "-p:CombatSolverDir=D:\Mods\SpireAutopilot"
```

从 `bin/Release/net9.0/` 取同名 DLL、JSON、`CombatSolver.LICENSE` 和 `CombatSolver.NOTICE.md`，放进 `AdvisorLinkMobileONNX/` 文件夹后压缩。不要将前置或游戏文件打进 ZIP。源码面向特定的触控版构建，升级前置后应核对接口和多人只读保护。
