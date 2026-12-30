**特别感谢 [Torch1230](https://github.com/Torch1230) 和所有贡献者开发 [CombatSolver 战斗路线求解器](https://github.com/Torch1230/CombatSolver)。** [Steam 创意工坊原作](https://steamcommunity.com/sharedfiles/filedetails/?id=3790899961)

感谢 ydxfkbg1630 提供 [SpireAutopilot](https://github.com/ydxfkbg1630/SpireAutopilot) 安卓轻量版。本包使用其中 0.5.42 版随附的 CombatSolver 1.0.10 内核。感谢 hotwords123 开发 [Random Foreseer](https://github.com/hotwords123/StS2.RandomForeseer)，CombatSolver 的模拟核心使用并修改了该项目的部分代码。

感谢[雨落丶星尘（YuuLuo）](https://space.bilibili.com/52652082/)开发 [SpireAdvisor](https://github.com/YuuLuo/spire-advisor) 和 [SpireNet](https://github.com/YuuLuo/spirenet)，感谢 [OnnxLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3818966822)、[SpireAdvisorONNX](https://steamcommunity.com/sharedfiles/filedetails/?id=3857261684) 和安卓移植作者。

## 转载与许可

本次由 baiye24 基于开源项目重新移植并转载，属于 AdvisorLink 社区版。感谢 Snowline 和此前安卓移植者提供的设计参考。两个前置使用兼容的模组 ID，运行库加载、触控条和离线推理由本项目重新实现，未转载旧版前置 DLL。版本号独立于工坊原作。

- YuuLuo 的 [SpireAdvisor 1.9.0](https://github.com/YuuLuo/spire-advisor/tree/e4e55d5c72b6e3ef425ffd2249d6d971ad799e6a) 和 [SpireNet](https://github.com/YuuLuo/spirenet/tree/192d5c650e8156481db515c67fc5fa182e6c7a13) 采用 MIT 许可。保留原作者声明，改动包括顾问界面、编码器及本地推理。
- 六份标准模型来自 [SpireNet v2.2](https://github.com/YuuLuo/spirenet/releases/tag/v2.2)，故障机器人恐惧模型来自 [SpireAdvisor v1.7.0](https://github.com/YuuLuo/spire-advisor/releases/tag/v1.7.0)。原权重 SHA-256 与上游附件一致，本次转换为 ONNX 供手机使用，训练成果归原作者。
- [Microsoft ONNX Runtime 1.32.0](https://www.nuget.org/packages/Microsoft.ML.OnnxRuntime/1.32.0) 与 [System.Numerics.Tensors 9.0.0](https://www.nuget.org/packages/System.Numerics.Tensors/9.0.0) 采用 MIT 许可。运行库、第三方依赖及 CombatSolver 的许可和声明分别随对应包分发。
