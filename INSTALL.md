# 安卓版 v1.3.1 安装与升级

**特别感谢 [Torch1230](https://github.com/Torch1230) 和所有贡献者开发 [CombatSolver 战斗路线求解器](https://github.com/Torch1230/CombatSolver)。** [Steam 创意工坊原作](https://steamcommunity.com/sharedfiles/filedetails/?id=3790899961)

感谢 ydxfkbg1630 提供 [SpireAutopilot](https://github.com/ydxfkbg1630/SpireAutopilot) 安卓轻量版。本包使用其中 0.5.42 版随附的 CombatSolver 1.0.10 内核。感谢 hotwords123 开发 [Random Foreseer](https://github.com/hotwords123/StS2.RandomForeseer)，CombatSolver 的模拟核心使用并修改了该项目的部分代码。

感谢[雨落丶星尘（YuuLuo）](https://space.bilibili.com/52652082/)开发 [SpireAdvisor](https://github.com/YuuLuo/spire-advisor) 和 [SpireNet](https://github.com/YuuLuo/spirenet)，感谢 [OnnxLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3818966822)、[SpireAdvisorONNX](https://steamcommunity.com/sharedfiles/filedetails/?id=3857261684) 和安卓移植作者。

## 升级到 v1.3.1

**已安装 v1.3.0 且两个前置版本匹配的玩家，只需在紫晶导入 [AdvisorLinkMobileONNX-v1.3.1.zip](https://github.com/baiye24/AdvisorLink/releases/download/android-v1.3.1/AdvisorLinkMobileONNX-v1.3.1.zip)，确认启用后重启游戏。** 请先停用独立 CombatSolver 和 SpireAutopilot 主模组，避免重复接管。无需额外安装求解器。

在游戏悬浮触控条打开「设置 → AI偏好 → 战斗求解（CombatSolver）」。这个开关默认关闭，开启后才会使用多回合搜索。

## 首次安装

适用目标为安卓 ARM64、[紫晶 v2.0.5](https://github.com/ModinMobileSTS/SlayTheAmethystModded/releases/tag/v2.0.5) 和《杀戮尖塔 2》v0.115.0。手机本地运行 ONNX 模型，无需启动 Termux、连接电脑或另下 .pt 权重。联机仍需正常连接游戏网络。

**把下载好的 AdvisorLink 适配包和 OnnxLib、SpireAdvisorONNX 这两个 ZIP 放在手机的同一个文件夹里即可，无需解压。**

1. 自行准备 OnnxLib-v0.1.1-android-arm64.zip，提供安卓推理运行库。
2. 自行准备 SpireAdvisorONNX-v0.4.2-android-touchbar-v3.zip，提供顾问、触控条和七份模型。
3. 下载 [AdvisorLinkMobileONNX-v1.3.1.zip](https://github.com/baiye24/AdvisorLink/releases/download/android-v1.3.1/AdvisorLinkMobileONNX-v1.3.1.zip)，内含战斗求解器。在 GitHub 发布页展开 Assets（附件），选择这个 ZIP，跳过 Source code。

请核对前置的完整文件名，尤其是 android-touchbar-v3。电脑版和其他 0.4.2 构建可能不兼容。

## 在紫晶中逐个导入

1. 完全退出游戏，打开紫晶，切换到《杀戮尖塔 2》。若之前在手机上启用了旧版 AdvisorLink Mobile 1.2.7、桌面版 AdvisorLink、原版 SpireAdvisor 或其他会自动操作的顾问，请先停用。保留 SpireAdvisorONNX。
2. 点「模组 → 导入模组」。弹出「选择导入方式」后，再点「导入模组」。这里选 ZIP 文件，跳过「导入文件夹」。
3. 在文件选择器中打开刚才的文件夹，点第 1 个 ZIP，等紫晶完成导入。
4. 重复第 2、3 步，依次选第 2 个和第 3 个 ZIP。若已装齐前置，第 3 步直接点 AdvisorLinkMobileONNX-v1.3.1.zip 即可。
5. 返回「模组」列表，确认 **OnnxLib → SpireAdvisorONNX → AdvisorLinkMobileONNX** 三项均已启用，按此顺序加载。然后从紫晶重新启动游戏。
6. 在悬浮触控条打开「设置 → AI偏好」。看到「战斗求解（CombatSolver）」就说明新版适配层已加载。首次加载模型或切换角色时请稍候。

安装可全程手动完成。如果 AI 助手无法操作手机，可以把卡住那一步的界面截图发给它，请它指出下一步点哪里。

## 战斗求解怎么用

- 打开「设置 → AI偏好 → 战斗求解（CombatSolver）」。默认关闭，关闭时和原来一样由 ONNX 推荐。无需 API 密钥、独立服务或第四个模组。
- 开启后，每次从当前局面向后推演多回合，核对第一步的牌、目标或药水，再把可用的建议排到原面板首位。面板出现「求解首选」表示本次采用了求解结果。百分比仍来自顾问，不代表求解成功率。遇到不支持的内容、没有可用方案或动作不匹配时，保留 ONNX 建议。
- 单人可沿用辅助一步和自动爬塔。联机只给自己建议，不代打、不预测队友接下来的行动。队友改变局面后，按更新后的建议操作。奖励选牌、路线、商店和战斗中的额外选牌仍由原顾问负责。
- 若求解时手机明显发热或等待较久，关闭「战斗求解」即可继续使用原顾问。先古与问号事件预测有独立开关。

## 其他版本与回退

- 之前用 Termux 测试版的玩家可先停止旧服务，在紫晶停用旧模组，再按上述步骤安装。无需清除存档或删除旧权重。
- 之后仅更新适配包时，若两个前置版本仍匹配，直接导入新版适配 ZIP 并重启即可。要回退时，停用 AdvisorLinkMobileONNX 即可恢复前置顾问的原有行为。
- 本次更新只面向安卓。电脑玩家继续使用[电脑版](https://github.com/baiye24/AdvisorLink/tree/main)及其原有依赖。

## 单人、联机和事件

- 单人标准模式支持六个原版角色和 A10。恐惧模式仅支持故障机器人。触控条的「辅助一步」和「自动」会操作游戏，收起触控条或隐藏面板不会关闭自动操作。
- 联机时请先确认触控条显示「联机只读」或「Advice only」。建议只针对本地玩家，目标为队友时会标明队友座位。自动爬塔和单步辅助会被禁用，操作由本人完成。未识别到自己时会暂停建议。退出联机后可恢复单人操作。
- 事件预测默认关闭。开启后，顾问会把可预测结果纳入当前选项的推荐。无法预测时沿用普通建议，推荐也可能与开启前相同。不会自动读档。战斗求解使用内置的 CombatSolver，不含 Ink Spark。
- 联机只读限制只管本顾问。房间能否允许仅自己安装取决于游戏和启动器的模组一致性检查，尚未实测。

## 常见问题

**缺少 OnnxLib。** 确认使用 ARM64 版。若 ZIP 有多层目录且导入后未识别，找到直接包含 OnnxLib.json、OnnxLib.dll 和 runtimes 的那一层，以 OnnxLib 文件夹重新压缩导入。保留 runtimes/android-arm64/native/libonnxruntime.so。

**模型无法加载。** 检查第二个包里的 models/ 和 vocab/ 是否完整。模型应为七份 .onnx 文件，不能用 .pt 文件代替。

**触控条存在，却没有战斗求解开关或仍提示不支持多人。** 确认适配模组已启用，第二个包是指定的 android-touchbar-v3 构建。重启后在游戏日志搜索 [AdvisorLinkMobileONNX]。Ready 1.3.1 表示已加载，Disabled 后面会给出原因。遇到版本不匹配时，恢复兼容构建或等待匹配的适配包。联机未显示只读标记时，请先手动关闭自动与辅助，排查版本及其他代操作模组。

## 验证范围

在 Windows 脱机游戏环境中，用真实战斗状态和 CombatSolver 验证了战士 A10 单人首回合，以及虚拟双人局中二号位战士的建议。测试使用模拟的 ONNX 回复。安卓真机、触控、跨设备联机和完整爬塔尚未实测，暂无手机性能或胜率数据。上游使用 v0.114.0 词表兼容 v0.115.0，新增内容可能识别不全。
