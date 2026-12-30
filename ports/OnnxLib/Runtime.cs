// Copyright (c) 2026 baiye24. MIT.
using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using MegaCrit.Sts2.Core.Modding;
namespace AdvisorLink.Android;
[ModInitializer("Init")]
public static class Runtime
{
    public static void Initialize()=>Init();
    public static void Init(){
        var asm=typeof(Runtime).Assembly;
        var ctx=System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(asm)!;
        foreach(var name in new[]{"System.Numerics.Tensors","Microsoft.ML.OnnxRuntime"}){
            if(!System.Linq.Enumerable.Any(ctx.Assemblies,a=>a.GetName().Name==name))
                ctx.LoadFromAssemblyPath(Path.Combine(Path.GetDirectoryName(asm.Location)!,name+".dll"));
        }
        Console.WriteLine("[OnnxLib] AdvisorLink Android ARM64 1.0.0");
    }
    static readonly object Gate=new();
    static IntPtr runtime, codec;
    static bool registered;
    public static IntPtr Bind(Assembly managed,string folder)
    {
        lock(Gate){
            bool windows=OperatingSystem.IsWindows();
            if(!windows && RuntimeInformation.ProcessArchitecture!=Architecture.Arm64)
                throw new PlatformNotSupportedException("Android arm64 required.");
            if(runtime==IntPtr.Zero)
                runtime=Load(Path.Combine(Path.GetDirectoryName(typeof(Runtime).Assembly.Location)!,windows?"onnxruntime.dll":"libonnxruntime.so"),"E19F4DE4DB144F316B5DD49B1EE9547132941AFE2D9278A15ECDF4D68DCC640D");
            if(!registered){
                NativeLibrary.SetDllImportResolver(managed,(name,_,_)=>name is "onnxruntime" or "libonnxruntime.so" or "onnxruntime.dll"?runtime:IntPtr.Zero);
                registered=true;
            }
            if(codec==IntPtr.Zero)codec=Load(Path.Combine(folder,windows?"codec.dll":"libadvisorcodec.so"),"C35F59D343508B246183B8FCCE6C27D891CE5CF0C58D0F19C8C3CDB3562BE043");
            return NativeLibrary.GetExport(codec,"encode");
        }
    }
    [DllImport("libc.so",SetLastError=true)]static extern int memfd_create(string name,uint flags);
    [DllImport("libdl.so")]static extern IntPtr android_dlopen_ext(string name,int flags,ref Dlext info);
    [DllImport("libdl.so")]static extern IntPtr dlerror();
    [StructLayout(LayoutKind.Sequential)]
    struct Dlext {public ulong flags;public IntPtr address; public nuint size; public int relro,fd; public long offset; public IntPtr ns;}
    static IntPtr Load(string path,string hash)
    {
        if(OperatingSystem.IsWindows())return NativeLibrary.Load(path);
        using var file=File.OpenRead(path);
        if(Convert.ToHexString(SHA256.HashData(file))!=hash)throw new InvalidDataException(Path.GetFileName(path)+" checksum");
        if(NativeLibrary.TryLoad(path,out var handle))return handle;
        int fd=memfd_create(Path.GetFileName(path),1);
        if(fd<0)throw new IOException("Cannot stage Android native library "+Marshal.GetLastPInvokeError());
        using var tmp=new FileStream(new Microsoft.Win32.SafeHandles.SafeFileHandle((IntPtr)fd,true),FileAccess.Write);
        file.Position=0;file.CopyTo(tmp);tmp.Flush();
        var info=new Dlext{flags=16,fd=fd,relro=-1};
        handle=android_dlopen_ext(Path.GetFileName(path),2,ref info);
        if(handle==IntPtr.Zero)throw new DllNotFoundException(Marshal.PtrToStringUTF8(dlerror()));
        return handle;
    }
}
