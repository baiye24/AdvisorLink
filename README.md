# AdvisorLink 安卓版 v1.4.0 安装与升级

**特别感谢 [Torch1230](https://github.com/Torch1230) 和所有贡献者开发 [CombatSolver 战斗路线求解器](https://github.com/Torch1230/CombatSolver)。** [Steam 创意工坊原作](https://steamcommunity.com/sharedfiles/filedetails/?id=3790899961)

感谢 ydxfkbg1630 提供 [SpireAutopilot](https://github.com/ydxfkbg1630/SpireAutopilot) 安卓轻量版。本包使用其中 0.5.42 版随附的 CombatSolver 1.0.10 内核。感谢 hotwords123 开发 [Random Foreseer](https://github.com/hotwords123/StS2.RandomForeseer)，CombatSolver 的模拟核心使用并修改了该项目的部分代码。

感谢[雨落丶星尘（YuuLuo）](https://space.bilibili.com/52652082/)开发 [SpireAdvisor](https://github.com/YuuLuo/spire-advisor) 和 [SpireNet](https://github.com/YuuLuo/spirenet)，感谢 [OnnxLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3818966822)、[SpireAdvisorONNX](https://steamcommunity.com/sharedfiles/filedetails/?id=3857261684) 和安卓移植作者。

## 下载并按顺序导入

适用于 Android ARM64、[紫晶 v2.0.5](https://github.com/ModinMobileSTS/SlayTheAmethystModded/releases/tag/v2.0.5) 和《杀戮尖塔 2》v0.115.0。三个 ZIP 都要下载，保留压缩格式。无需另找旧版前置、电脑、Termux 或 .pt 文件。

1. [OnnxLib-v1.0.0-android-arm64.zip](https://github.com/baiye24/AdvisorLink/releases/download/android-v1.4.0/OnnxLib-v1.0.0-android-arm64.zip) — 安卓推理运行库
2. [SpireAdvisorONNX-v1.0.0-android-touchbar.zip](https://github.com/baiye24/AdvisorLink/releases/download/android-v1.4.0/SpireAdvisorONNX-v1.0.0-android-touchbar.zip) — 顾问、触控条、词表及七份模型，约 560 MB
3. [AdvisorLinkMobileONNX-v1.4.0.zip](https://github.com/baiye24/AdvisorLink/releases/download/android-v1.4.0/AdvisorLinkMobileONNX-v1.4.0.zip) — 联机只读适配、事件预测与 CombatSolver

1. 完全退出游戏。升级前先备份旧包和设置，在紫晶移除旧的同名三项模组。旧适配包会校验旧顾问构建，不能混装。停用原版 SpireAdvisor、桌面版 AdvisorLink、独立 CombatSolver 和 SpireAutopilot 主模组，避免重复操作。
2. 打开紫晶 → 杀戮尖塔 2 → 模组 → 导入模组 → 导入模组，选择第一个 ZIP，等待导入完成。重复两次，按上面顺序导入后两个 ZIP。跳过 GitHub 自动生成的 Source code。
3. 确认 OnnxLib → SpireAdvisorONNX → AdvisorLinkMobileONNX 均已启用，按此顺序加载。重启游戏，打开触控条的「设置 → AI 偏好」，应能看到「战斗求解（CombatSolver）」和「先古与问号事件预测」。两项默认关闭。若缺少开关，在游戏日志查找 [AdvisorLinkMobileONNX] Ready 1.4.0 或 Disabled 后的原因。
4. 首次进入对局或切换角色时等待加载。建议保持模型自动匹配。标准模式含铁甲战士、静默猎手、故障机器人、亡灵契约师、储君和愚者，恐惧模式仅配故障机器人。如无法加载，检查第二包内 models 的七个 .onnx 文件和 vocab 文件夹是否完整。

## 操作与验证范围

拖动触控条可移动，收起后点「展开」。面板、详情、高亮控制显示。「辅助」执行一步，「自动」持续操作，点「暂停」停止。收起触控条不会停止自动操作。联机时确认显示「联机只读」，仅自行操作。如没有只读标记，请停用顾问并核对三个版本。

Windows 无窗口环境已验证 v0.115.0 适配补丁加载。六个角色共 58 个对局帧，另将故障机器人 10 帧用于恐惧模型，C# 本地推理与原始模型的首选动作 68/68 一致。该对照不代表胜率或恐惧模式实战。上游词表基于 v0.114.0，新内容可能识别不全。尚未在安卓真机验证加载、触控、跨设备联机或完整通关。

## 转载与许可

本次由 baiye24 基于开源项目重新移植并转载，属于 AdvisorLink 社区版。感谢 Snowline 和此前安卓移植者提供的设计参考。两个前置使用兼容的模组 ID，运行库加载、触控条和离线推理由本项目重新实现，未转载旧版前置 DLL。版本号独立于工坊原作。

- YuuLuo 的 [SpireAdvisor 1.9.0](https://github.com/YuuLuo/spire-advisor/tree/e4e55d5c72b6e3ef425ffd2249d6d971ad799e6a) 和 [SpireNet](https://github.com/YuuLuo/spirenet/tree/192d5c650e8156481db515c67fc5fa182e6c7a13) 采用 MIT 许可。保留原作者声明，改动包括顾问界面、编码器及本地推理。
- 六份标准模型来自 [SpireNet v2.2](https://github.com/YuuLuo/spirenet/releases/tag/v2.2)，故障机器人恐惧模型来自 [SpireAdvisor v1.7.0](https://github.com/YuuLuo/spire-advisor/releases/tag/v1.7.0)。原权重 SHA-256 与上游附件一致，本次转换为 ONNX 供手机使用，训练成果归原作者。
- [Microsoft ONNX Runtime 1.32.0](https://www.nuget.org/packages/Microsoft.ML.OnnxRuntime/1.32.0) 与 [System.Numerics.Tensors 9.0.0](https://www.nuget.org/packages/System.Numerics.Tensors/9.0.0) 采用 MIT 许可。运行库、第三方依赖及 CombatSolver 的许可和声明分别随对应包分发。

[更新日志](CHANGELOG.md) · [前置构建](ports/BUILD.md)

## 从源码构建适配层


使用能编译 .NET 9 的 SDK。将 `GameDataDir` 指向含 `sts2.dll`、`GodotSharp.dll`、`0Harmony.dll` 的 v0.115.0 游戏数据目录，将 `AdvisorDir` 指向解压后含目标版本 `SpireAdvisorONNX.dll` 的目录。将 `CombatSolverDir` 指向从 SpireAutopilot-0.5.42-Android-Workshop.zip 解压的 SpireAutopilot 目录，保留内核 DLL、许可证及来源说明。

```powershell
dotnet build AdvisorLinkMobileONNX.csproj -c Release "-p:GameDataDir=D:\Games\Slay the Spire 2\data_sts2_windows_x86_64" "-p:AdvisorDir=D:\Mods\SpireAdvisorONNX" "-p:CombatSolverDir=D:\Mods\SpireAutopilot"
```

从 `bin/Release/net9.0/` 取同名 DLL、JSON、`CombatSolver.LICENSE` 和 `CombatSolver.NOTICE.md`，放进 `AdvisorLinkMobileONNX/` 文件夹后压缩。不要将前置或游戏文件打进 ZIP。源码面向特定的触控版构建，升级前置后应核对接口和多人只读保护。
