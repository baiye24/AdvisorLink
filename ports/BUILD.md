# 前置构建

本目录保留两个前置的 C# 源码、编码器、模型转换脚本及上游许可。请从合法安装的游戏中获取 v0.115.0 引用，自行准备 .NET 9、Clang 与 LLD。游戏程序集不随包分发。

1. 在 ports 目录执行 `dotnet build OnnxLib -c Release -p:GameDataDir=游戏程序集目录`。在输出目录加入 Microsoft.ML.OnnxRuntime.Managed 1.32.0 的 net8.0 托管 DLL、System.Numerics.Tensors 9.0.0 及 Microsoft.ML.OnnxRuntime 1.32.0 的 onnxruntime.aar 中 jni/arm64-v8a/libonnxruntime.so。保留第三方声明与 OnnxLib.json。
2. 执行 `dotnet build SpireAdvisorONNX -c Release -p:GameDataDir=游戏程序集目录 -p:PublicizedGame=公开化的sts2.dll路径 -p:OnnxDir=上一步输出目录`。顾问与上游一样需要公开化游戏引用。进入 SpireAdvisorONNX 目录，使用下列命令编译编码器。

```sh
clang --target=aarch64-linux-android26 -ffreestanding -nostdlib -fuse-ld=lld -fno-stack-protector -fvisibility=hidden -O2 -shared codec.c -Wl,-z,defs,-z,max-page-size=16384,-soname,libadvisorcodec.so -fPIC -o libadvisorcodec.so
```

3. Runtime.cs 校验两个 .so 的 SHA-256。若重编后的摘要发生变化，请核对来源，更新常量并重新构建 OnnxLib。
4. 使用发布包的 models 和 vocab，或从 NOTICE.md 所列的 SpireAdvisor 版本复制 vocab，按其 server 环境准备 PyTorch、ONNX 与 ONNX Runtime，将 server 路径加入 PYTHONPATH。把七份原始 EMA 权重放入 weights，分别执行 `python export.py 0` 到 `python export.py 6`，每次一个独立进程。已有文件会复用。可在 frames/模型名 下提供对应的 OBS 二进制帧（.bin）做数值对照。
5. 顾问目录放置 SpireAdvisorONNX.dll、同名 JSON、libadvisorcodec.so、models、vocab，保留作者与许可声明。每个 ZIP 只含一个同名模组目录。适配包另按根目录 README 构建。
