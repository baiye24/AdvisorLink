# 安卓版 v1.3.0 安装与升级

适用目标为安卓 ARM64、[紫晶 v2.0.5](https://github.com/ModinMobileSTS/SlayTheAmethystModded/releases/tag/v2.0.5) 和《杀戮尖塔 2》v0.115.0。手机本地运行 ONNX 模型，无需启动 Termux、连接电脑或另下 .pt 权重。联机仍需正常连接游戏网络。

## 下载到手机

**把三个 ZIP 放在手机的「内部存储 → Download（下载）」里即可。** 这个位置方便查找，紫晶也可以从其他能访问的文件夹导入。保留三个独立的 ZIP，无需解压、合并或手动复制到游戏目录。

1. 自行准备 OnnxLib-v0.1.1-android-arm64.zip，提供安卓推理运行库。
2. 自行准备 SpireAdvisorONNX-v0.4.2-android-touchbar-v3.zip，提供顾问、触控条和七份模型。
3. 下载 [AdvisorLinkMobileONNX-v1.3.0.zip](https://github.com/baiye24/AdvisorLink/releases/download/android-v1.3.0/AdvisorLinkMobileONNX-v1.3.0.zip)。在 GitHub 发布页手动下载时，展开 Assets（附件），选这个文件，跳过 Source code、安装说明和更新日志。

**已经安装前两个指定版本的玩家，只需下载并导入第 3 个包。** 本页仅提供适配包。请核对前置的完整文件名，尤其是 android-touchbar-v3。电脑版和其他 0.4.2 构建可能不兼容。

如果从聊天软件或网盘收到文件，请先保存到手机本地。找不到 ZIP 时，打开手机「文件管理」，搜索文件名，把它复制到「内部存储 → Download」。从电脑传到手机也可以放在这里。

## 在紫晶中逐个导入

1. 完全退出游戏，打开紫晶，切换到《杀戮尖塔 2》。若之前在手机上启用了旧版 AdvisorLink Mobile 1.2.7、桌面版 AdvisorLink、原版 SpireAdvisor 或其他会自动操作的顾问，请先停用。保留 SpireAdvisorONNX。
2. 点「模组 → 导入模组」。弹出「选择导入方式」后，再点「导入模组」。这里选 ZIP 文件，跳过「导入文件夹」。
3. 在系统文件选择器里点「下载」。如果只看到「最近使用」，打开左上角菜单，选「下载」或「内部存储 → Download」。点第 1 个 ZIP，等紫晶完成导入。
4. 重复第 2、3 步，依次选第 2 个和第 3 个 ZIP。若已装齐前置，第 3 步直接点 AdvisorLinkMobileONNX-v1.3.0.zip 即可。
5. 返回「模组」列表，确认 **OnnxLib → SpireAdvisorONNX → AdvisorLinkMobileONNX** 三项均已启用，按此顺序加载。然后从紫晶重新启动游戏。
6. 在游戏悬浮触控条打开「设置 → AI偏好」，能看到「先古与问号事件预测」就说明适配层已加载。这个开关默认关闭，可按需开启。首次加载模型或切换角色时请稍候。

安装可全程手动完成。如果 AI 助手无法操作手机，可以把卡住那一步的界面截图发给它，请它指出下一步点哪里。

## 从旧版迁移

- 之前用 Termux 测试版的玩家可先停止旧服务，在紫晶停用旧模组，再按上述步骤安装。无需清除存档或删除旧权重。
- 之后仅更新适配包时，若两个前置版本仍匹配，直接导入新版适配 ZIP 并重启即可。要回退时，停用 AdvisorLinkMobileONNX 即可恢复前置顾问的原有行为。
- 本次发布只面向安卓。电脑玩家继续使用[电脑版](https://github.com/baiye24/AdvisorLink/tree/main)及其原有依赖。

## 单人、联机和事件

- 单人标准模式支持六个原版角色和 A10。恐惧模式仅支持故障机器人。触控条的「辅助一步」和「自动」会操作游戏，收起触控条或隐藏面板不会关闭自动操作。
- 联机时请先确认触控条显示「联机只读」或「Advice only」。建议只针对本地玩家，目标为队友时会标明队友座位。自动爬塔和单步辅助会被禁用，操作由本人完成。未识别到自己时会暂停建议。退出联机后可恢复单人操作。
- 事件预测默认关闭。开启后，顾问会把可预测结果纳入当前选项的推荐。无法预测时沿用普通建议，推荐也可能与开启前相同。不会自动读档。战斗继续用 ONNX 模型，没有 Ink Spark 多回合搜索。
- 联机只读限制只管本顾问。房间能否允许仅自己安装取决于游戏和启动器的模组一致性检查，尚未实测。

## 常见问题

**缺少 OnnxLib。** 确认使用 ARM64 版。若 ZIP 有多层目录且导入后未识别，找到直接包含 OnnxLib.json、OnnxLib.dll 和 runtimes 的那一层，以 OnnxLib 文件夹重新压缩导入。保留 runtimes/android-arm64/native/libonnxruntime.so。

**模型无法加载。** 检查第二个包里的 models/ 和 vocab/ 是否完整。模型应为七份 .onnx 文件，不能用 .pt 文件代替。

**触控条存在，却没有事件开关或仍提示不支持多人。** 确认适配模组已启用，第二个包是指定的 android-touchbar-v3 构建。重启后在游戏日志搜索 [AdvisorLinkMobileONNX]。Ready 1.3.0 表示已加载，Disabled 后面会给出原因。遇到版本不匹配时，恢复兼容构建或等待匹配的适配包。联机未显示只读标记时，请先手动关闭自动与辅助，排查版本及其他代操作模组。

## 验证范围与致谢

在 Windows 独立测试目录中，使用两个外部包的托管 DLL、Windows 版 ONNX Runtime 和七份模型，21 个输入样本均返回建议。另在游戏逻辑测试环境回放 5 个先古及问号场景。安卓真机、实际触屏、完整爬塔和真实网络联机尚未验证。上游使用 v0.114.0 词表兼容 v0.115.0，新增内容可能识别不全。

感谢[雨落丶星尘（YuuLuo）](https://space.bilibili.com/52652082/)开发 [SpireAdvisor](https://github.com/YuuLuo/spire-advisor) 和 [SpireNet](https://github.com/YuuLuo/spirenet)，感谢 [OnnxLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3818966822)、[SpireAdvisorONNX](https://steamcommunity.com/sharedfiles/filedetails/?id=3857261684) 和安卓移植作者。以上是原项目链接，安装时请使用安卓专用包。
