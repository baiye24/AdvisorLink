# SpireAdvisor 1.9.0 双版本入口

Windows 玩家请参阅 [安装说明](安装说明.txt)。顾问单包配合工坊订阅或手动安装的 AdvisorLink 1.2.11 使用。合包已包含相同的联动文件。

游戏通过唯一的 SpireAdvisor.json 加载根目录的 SpireAdvisor.dll。这个入口的程序集名为 SpireAdvisor.Selector。它按游戏程序集标识选择一个分支，校验文件后在相同的加载上下文中初始化原名为 SpireAdvisor 的顾问。公测版保留根目录，正式版从 Stable 子目录查找自己的服务、词表和配置。升级游戏或顾问时，需同步核对 Selector.cs、../../loader/Entry.cs 和打包脚本中的版本标识及输入包摘要。

## 从源码打包

安装支持 net9.0 的 .NET SDK 和 Python 3.9 以上版本。准备本机 Windows v0.111.1 游戏目录、[原版顾问 v1.9.0](https://github.com/YuuLuo/spire-advisor/releases/tag/v1.9.0) 和 [AdvisorLink v1.2.10](https://github.com/baiye24/AdvisorLink/releases/tag/v1.2.10) 的正式版顾问 ZIP，并根据[主项目说明](../../README.md)构建联动。在本目录下运行以下 PowerShell 命令，将游戏目录改为本机路径。

~~~powershell
$env:STS2_GAME_DIR = 'D:\Games\Slay the Spire 2'
dotnet build UniversalAdvisor.csproj -c Release
python -X utf8 package.py --beta SpireAdvisor-v1.9.0-STS2-v0.115.0.zip --stable SpireAdvisor-1.9.0-Stable-0.111.1.zip --link ../../bin/Release/net9.0 --out dist
~~~

打包只读取两份指定的顾问原包、编译好的入口和联动目录中的三份发布文件。顾问沿用 YuuLuo 的 MIT 许可，保留原始顾问 DLL，公测版评分表沿用正式版的 .dat 文件名以避开游戏的模组清单扫描。服务启动日志分别标明所属分支。
