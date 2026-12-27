# AdvisorLink Mobile ONNX · 安卓版 v1.3.0

感谢[雨落丶星尘（YuuLuo）](https://space.bilibili.com/52652082/)开发 [SpireAdvisor](https://github.com/YuuLuo/spire-advisor) 和 [SpireNet](https://github.com/YuuLuo/spirenet)，感谢 [OnnxLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3818966822)、[SpireAdvisorONNX](https://steamcommunity.com/sharedfiles/filedetails/?id=3857261684) 和安卓移植作者。本分支只提供 AdvisorLink 的适配代码。

**[下载安卓适配包](https://github.com/baiye24/AdvisorLink/releases/download/android-v1.3.0/AdvisorLinkMobileONNX-v1.3.0.zip)** · [安装与升级](INSTALL.md) · [更新日志](CHANGELOG.md) · [电脑版](https://github.com/baiye24/AdvisorLink/tree/main)

面向 ARM64 安卓手机、[紫晶启动器 v2.0.5](https://github.com/ModinMobileSTS/SlayTheAmethystModded/releases/tag/v2.0.5) 和《杀戮尖塔 2》v0.115.0。使用手机 CPU 本地推理，无需 Termux、Python、电脑或单独的推理服务。

> [!IMPORTANT]
> 玩家需先自行安装 `OnnxLib-v0.1.1-android-arm64.zip` 和 `SpireAdvisorONNX-v0.4.2-android-touchbar-v3.zip`。同为 0.4.2 的其他构建可能无法接入。本包只有适配层 DLL 和清单，不含这两个前置、模型或 Ink Spark 战斗求解器。

## 手机安装

**把下载好的 AdvisorLink 适配包和 OnnxLib、SpireAdvisorONNX 这两个 ZIP 放在手机的同一个文件夹里即可，无需解压。**

在紫晶中切换到《杀戮尖塔 2》，点「模组 → 导入模组」，再选「导入模组」。打开刚才的文件夹，按 **OnnxLib → SpireAdvisorONNX → AdvisorLinkMobileONNX** 的顺序逐个导入并启用，然后启动游戏。已装好指定版本的两个前置时，只需导入适配包。

[查看分步安装说明](INSTALL.md) · 在触控条的「设置 → AI偏好」中看到「先古与问号事件预测」，即可确认适配层已加载。

## 使用方式

| 场景 | 安卓适配后的操作 |
| --- | --- |
| 单人 | 沿用原顾问的推荐、高亮、触控条、辅助一步和自动爬塔。标准模式支持六角色，恐惧模式限故障机器人。 |
| 多人 | 按本地玩家的角色、手牌、牌组和可选操作给建议。显示「联机只读」后，由本人出牌、选牌、投票和结束回合。 |
| 先古与问号事件 | 到「设置 → AI偏好」打开「先古与问号事件预测」。默认关闭，开启后仍通过原面板显示建议。 |

**验证边界**　已在 Windows 测试环境核对七个 ONNX 模型和 21 个输入样本，并回放 5 个事件场景。尚未在安卓真机验证触控、原生库加载、完整爬塔或真实网络联机。无法保证队友不安装时所有房间都允许加入。

## 从源码构建

使用能编译 .NET 9 的 SDK。将 `GameDataDir` 指向含 `sts2.dll`、`GodotSharp.dll`、`0Harmony.dll` 的 v0.115.0 游戏数据目录，将 `AdvisorDir` 指向解压后含目标版本 `SpireAdvisorONNX.dll` 的目录。仅编译本分支即可。

```powershell
dotnet build AdvisorLinkMobileONNX.csproj -c Release "-p:GameDataDir=D:\Games\Slay the Spire 2\data_sts2_windows_x86_64" "-p:AdvisorDir=D:\Mods\SpireAdvisorONNX"
```

从 `bin/Release/net9.0/` 取同名 DLL 和 JSON，放进 `AdvisorLinkMobileONNX/` 文件夹后压缩。不要将前置或游戏文件打进 ZIP。源码面向特定的触控版构建，升级前置后应核对接口和多人只读保护。
