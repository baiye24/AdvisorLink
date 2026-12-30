# 更新日志

## Android v1.4.0

- 同页提供三个配套 ZIP，更新安装顺序、下载链接、来源、转载与许可说明。
- 新增 ARM64 运行库、可拖动和收起的触控条、七份本地 ONNX 模型。
- 适配新的推理接口，保留联机只读、事件预测和内置战斗求解。旧版三个包需成套升级。

# AdvisorLink Mobile ONNX 更新日志

## 安卓版 v1.3.1

**特别感谢 [Torch1230](https://github.com/Torch1230) 和所有贡献者开发 [CombatSolver 战斗路线求解器](https://github.com/Torch1230/CombatSolver)。** [Steam 创意工坊原作](https://steamcommunity.com/sharedfiles/filedetails/?id=3790899961)

感谢 ydxfkbg1630 提供 [SpireAutopilot](https://github.com/ydxfkbg1630/SpireAutopilot) 安卓轻量版。本包使用其中 0.5.42 版随附的 CombatSolver 1.0.10 内核。感谢 hotwords123 开发 [Random Foreseer](https://github.com/hotwords123/StS2.RandomForeseer)，CombatSolver 的模拟核心使用并修改了该项目的部分代码。

感谢[雨落丶星尘（YuuLuo）](https://space.bilibili.com/52652082/)开发 [SpireAdvisor](https://github.com/YuuLuo/spire-advisor) 和 [SpireNet](https://github.com/YuuLuo/spirenet)，感谢 [OnnxLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3818966822)、[SpireAdvisorONNX](https://steamcommunity.com/sharedfiles/filedetails/?id=3857261684) 和安卓移植作者。

### 本次更新

- 新增「设置 → AI偏好 → 战斗求解（CombatSolver）」，默认关闭。开启后在手机本地推演多个回合，把当前能执行的第一步放到原建议面板首位。单人可继续使用辅助一步和自动爬塔。
- 面板显示「求解首选」时，首项来自求解器，百分比仍来自 ONNX 顾问。如果无法求解、只找到失败路线或第一步与当前合法动作不符，继续使用 ONNX 建议。
- 联机只为本机玩家提供建议，禁用顾问自动操作。计算卡牌升级收益时按本机座位读取牌组。求解器不预测队友接下来的行动。
- 调整出牌偏好或切换求解开关后，顾问会刷新当前建议。奖励选牌、路线、商店和战斗中的额外选牌继续由 ONNX 顾问负责。事件预测开关独立保留。

### 升级与验证

已安装 v1.3.0 和指定前置的玩家，只需在紫晶导入 [AdvisorLinkMobileONNX-v1.3.1.zip](https://github.com/baiye24/AdvisorLink/releases/download/android-v1.3.1/AdvisorLinkMobileONNX-v1.3.1.zip)，确认启用后重启游戏。请停用独立 CombatSolver 和 SpireAutopilot 主模组，避免重复接管。电脑版无需更新。

在 Windows 脱机游戏环境中，用真实战斗状态和 CombatSolver 验证了战士 A10 单人首回合，以及虚拟双人局中二号位战士的建议。测试使用模拟的 ONNX 回复。安卓真机、触控、跨设备联机和完整爬塔尚未实测，暂无手机性能或胜率数据。

## 安卓版 v1.3.0

本次为安卓独立发布，使用 android 分支和 android-v1.3.0 标签。电脑版仍从 main 分支获取，手机与电脑安装包不能互换。

### 安装与推理

- 由玩家另装的 OnnxLib 0.1.1 Android ARM64 和 SpireAdvisorONNX 0.4.2 android-touchbar-v3 提供推理引擎、模型及触控条。与早期 Termux 测试版相比，无需运行独立推理服务。
- 保留单人顾问、高亮、辅助一步、自动爬塔及 AI 偏好。支持六角色标准模式和故障机器人恐惧模式。
- 适配包只含 DLL 与清单。遇到不匹配的顾问构建时停止接入，并在游戏日志记录原因。

### 联机只读

- 使用本地座位选择角色模型、手牌、奖励和候选动作。无法确认本地身份时暂停建议。
- 禁用联机自动爬塔和单步辅助，覆盖触控、设置、快捷键和手柄入口。切回单人后恢复原有操作。
- 修正非房主选牌和商店偏好中重复牌的计数。对队友用牌或使用药水时标明队友座位。

### 事件预测

- 在「设置 → AI偏好」增加「先古与问号事件预测」，默认关闭。开启后，单人和联机均可在原面板看到结合预测结果的建议。
- 无法预测时沿用普通建议，不自动读档。战斗仍由 ONNX 神经网络提供建议，不含 Ink Spark。

### 已验证与待验证

Windows 测试环境中，七份模型均成功加载，21 个输入样本全部返回建议。测试覆盖 1～4 人构造战斗输入、事件样本和模型切换。另回放 5 个单人及双人事件场景，开关预测会改变模型输入，未发现玩家状态或随机数状态变化。

尚未完成安卓真机、实际触屏、完整爬塔或真实网络联机验证。以上结果不能用于推断手机性能或胜率。
