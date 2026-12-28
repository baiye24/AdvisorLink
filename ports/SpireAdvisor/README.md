# SpireAdvisor 1.9.0 · Windows v0.111.1 非官方适配

原作者为 YuuLuo，沿用 [MIT 许可](LICENSE)。这里仅保留相对[上游 e4e55d5](https://github.com/YuuLuo/spire-advisor/tree/e4e55d5c72b6e3ef425ffd2249d6d971ad799e6a) 修改或增加的源码。玩家可直接使用 [Release](https://github.com/baiye24/AdvisorLink/releases/tag/v1.2.10) 中的配套二进制包。

开发时将本目录下的 mod 和 server 覆盖到对应提交。按照上游 mod/refs 说明，使用自己安装的 v0.111.1 生成公开化引用并构建 mod/SpireAdvisor.csproj。将 SpireAdvisor.dll 与 mod/SpireAdvisor.json、server、vocab 和 LICENSE 放在同一目录。发布包中两份 removal-ratings.json 的后缀改为 .dat，避免游戏将评分表当作模组清单，适配版推理服务兼容两种文件名。

适配范围包括五角色标准模式、地图、商店、事件与战斗接口、顾问设置、推理环境和 StableLink 集成。保留原有模型输入格式和词表版本，未知条目使用未知值。重新编译修改过的顾问或游戏时请同步检查 loader/Entry.cs、src/Bridge.cs 和 mod/src/Entry.cs 中的程序集标识。
