// Copyright (c) 2026 baiye24. MIT.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Runtime.InteropServices;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using System.Diagnostics;
using Runtime=AdvisorLink.Android.Runtime;
namespace SpireAdvisor.Net;
public sealed class Request {
    public JsonObject Header=new();
    public byte[] Frame {get;set;}=Array.Empty<byte>();
    public long Serial;
}
public sealed class AdvisorClient:IDisposable {
    readonly object gate=new();
    readonly Queue<Request> control=new();
    readonly Queue<(long,JsonObject)> reports=new();
    Request? pending;
    (long,JsonObject?) answer;
    bool stop;
    public bool Connected=>true;
    public int Port=>0;
    public int ConnectGeneration=>1;
    public string Status=>"Android ONNX";
    public JsonObject Hello=>new(){["ok"]=true,["model"]=new JsonObject{["tokenizer"]=new JsonObject{["reset_flags"]=134216475}}};
    public void WakeReconnect(){}
    public void SetPort(int n){}
    public AdvisorClient(string host,int port){new Thread(Work){IsBackground=true,Name="AdvisorLink.ONNX"}.Start();}
    public void Post(Request r){lock(gate){pending=r;Monitor.Pulse(gate);}}
    public void PostControl(Request r){lock(gate){control.Enqueue(r);Monitor.Pulse(gate);}}
    public JsonObject? TakeReply(out long serial){lock(gate){serial=answer.Item1;var result=answer.Item2;answer=default;return result;}}
    public JsonObject? TakeControlReply(out long serial){lock(gate){if(controlEmpty()){serial=-1;return null;}var r=reports.Dequeue();serial=r.Item1;return r.Item2;}}
    bool controlEmpty()=>reports.Count==0;
    public void Dispose(){lock(gate){stop=true;Monitor.Pulse(gate);}}
    void Work(){
        using var engine=new MobileEngine();
        while(true){
            Request r;bool ctl;
            lock(gate){
                while(!stop && control.Count==0 && pending==null)Monitor.Wait(gate);
                if(stop)return;
                ctl=control.Count>0;
                if(ctl)r=control.Dequeue();else{r=pending!;pending=null;}
            }
            JsonObject result;
            try{result=engine.Handle(r);}
            catch(Exception e){Console.WriteLine("[AdvisorLink.ONNX] "+e);result=new(){["ok"]=false,["error"]=e.GetBaseException().Message,["op"]=r.Header["op"]?.ToString()};}
            lock(gate){if(ctl)reports.Enqueue((r.Serial,result));else answer=(r.Serial,result);}
        }
    }
}
public sealed class MobileEngine:IDisposable {
    static readonly Dictionary<int,string> ids=new(){{2,"DEFECT"},{4,"FOOL"},{5,"IRONCLAD"},{6,"NECROBINDER"},{8,"REGENT"},{10,"SILENT"}};
    static readonly string[] names=ids.Values.Append("DEFECT_DREAD").ToArray();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    unsafe delegate int Encode(byte* frame,long words,int* counts,byte* types,short* raw,short* rel,short* edges,short* cond);
    Encode? encode;
    string current="",selection="auto";
    InferenceSession? session;
    public void Dispose(){session?.Dispose();session=null;}
    static string Hero(string n)=>n.Split('_')[0];
    JsonObject Meta(string n)=>new(){["name"]=n,["file"]=n+".onnx",["id"]=n,["character"]=Hero(n),["is_dread"]=n.EndsWith("_DREAD"),["tokenizer"]=new JsonObject{["reset_flags"]=134216475}};
    static int Align(int n,int step=64)=>Math.Max(step,(n+step-1)/step*step);
    static readonly int[] buckets={20,28,40,64,80,96,128,160,192,224,256,320,384};
    static NamedOnnxValue Input<T>(string name,T[] data,params int[] shape)=>NamedOnnxValue.CreateFromTensor(name,new DenseTensor<T>(data,shape));
    public unsafe JsonObject Handle(Request r){
        string? op=r.Header["op"]?.ToString();
        var reply=new JsonObject{["ok"]=true,["op"]=op};
        if(op=="select_model"){
            string sel=Path.GetFileNameWithoutExtension(r.Header["model"]?.ToString()??"auto").ToUpperInvariant();
            selection=names.Contains(sel)?sel:"auto";
        }
        reply["selection_mode"]=selection=="auto"?"auto":"manual";
        reply["selected_model"]=selection;
        if(op!="infer"){
            var list=new JsonArray();
            foreach(string item in names){var obj=Meta(item);obj["active"]=item==current;list.Add(obj);}
            reply["available_models"]=list;
            if(current!="")reply["model"]=Meta(current);
            return reply;
        }
        var watch=Stopwatch.StartNew();
        byte[] frame=r.Frame;
        if(frame.Length<768||frame.Length%4!=0)throw new InvalidDataException("OBS size");
        int players=BitConverter.ToInt32(frame,18*4),seat=BitConverter.ToInt32(frame,21*4);
        if(players<1||players>4||(uint)seat>=players||frame.Length<(160+32*players)*4)throw new InvalidDataException("OBS seat");
        string ch=ids[BitConverter.ToInt32(frame,4*(161+seat*32))];
        bool dread=string.Equals(r.Header["game_mode"]?.ToString(),"Dread",StringComparison.OrdinalIgnoreCase);
        if(dread&&ch!="DEFECT")throw new NotSupportedException("Dread requires DEFECT");
        string name=selection=="auto"?ch+(dread?"_DREAD":""):selection;
        string dir=Path.GetDirectoryName(typeof(MobileEngine).Assembly.Location)!;
        encode??=Marshal.GetDelegateForFunctionPointer<Encode>(Runtime.Bind(typeof(InferenceSession).Assembly,dir));
        int* sizes=stackalloc int[5];
        int t,k,v,a,e,m;
        byte[] ty;short[] raw,rel,edges,cond=new short[6];
        fixed(byte* f=frame){
            int rc=encode(f,frame.Length/4,sizes,null,null,null,null,null);
            if(rc!=0)throw new InvalidDataException("OBS layout "+rc);
            t=sizes[0];k=sizes[1];v=sizes[2];a=sizes[3];e=sizes[4];m=t+k+v+a;
            ty=new byte[m];raw=new short[m*32];rel=new short[m*3];edges=new short[Math.Max(1,3*e)];
            fixed(byte* pt=ty)fixed(short* pr=raw,pl=rel,pe=edges,pc=cond)
                if(encode(f,frame.Length/4,sizes,pt,pr,pl,pe,pc)!=0)throw new InvalidDataException("OBS data");
        }
        if(current!=name||session==null){
            Dispose();current="";
            using var options=new SessionOptions{IntraOpNumThreads=2,InterOpNumThreads=1,EnableMemoryPattern=false,EnableCpuMemArena=false,GraphOptimizationLevel=GraphOptimizationLevel.ORT_ENABLE_BASIC};
            session=new InferenceSession(Path.Combine(dir,"models",name+".onnx"),options);
            current=name;Console.WriteLine("[AdvisorLink.ONNX] loaded "+name);
        }
        int T=buckets.FirstOrDefault(b=>b>=t,Align(t)),K=Align(k),V=Align(v),A=Align(a,8),E=Align(e),N=T+K+V+A;
        var dest=new long[m];
        for(int i=0;i<m;i++)dest[i]=i<t?i:i<t+k?T+i-t:i<t+k+v?T+K+i-t-k:T+K+V+i-t-k-v;
        var links=Array.ConvertAll(rel,x=>x<0?(long)N:dest[x]);
        var ed=new long[E*3];
        for(int i=0;i<E;i++){
            ed[3*i]=i<e?dest[edges[3*i]]:N;
            ed[3*i+1]=i<e?dest[edges[3*i+1]]:N;
            ed[3*i+2]=i<e?edges[3*i+2]:0;
        }
        static bool[] Mask(int n,int real){var b=new bool[n];Array.Fill(b,true,0,real);return b;}
        var feed=new List<NamedOnnxValue>{
            Input("types",Array.ConvertAll(ty,x=>(long)x),m),Input("raw",Array.ConvertAll(raw,x=>(int)x),m,32),
            Input("rel",links,m,3),Input("dest",dest,m),Input("edges",ed,E,3),
            Input("tok_mask",Mask(T,t),1,T),Input("act_mask",Mask(A,a),1,A),
            Input("kid_mask",Mask(K,k),K),Input("var_mask",Mask(V,v),V),
            Input("cond",Array.ConvertAll(cond,x=>(long)x),1,6),Input("history",new int[197],1,197)
        };
        feed.RemoveAll(x=>!session.InputMetadata.ContainsKey(x.Name));
        using var res=session.Run(feed);
        var logits=res.First(z=>z.Name=="logits").AsTensor<float>().Take(a).Select(x=>(double)x).ToArray();
        double win=res.First(z=>z.Name=="win").AsTensor<float>().First();
        double max=logits.Max();
        if(!double.IsFinite(win)||!double.IsFinite(max)||logits.Any(double.IsNaN))throw new InvalidDataException("nonfinite output");
        var actions=new JsonArray();
        double sum=logits.Sum(x=>Math.Exp(x-max));
        foreach(int i in Enumerable.Range(0,a).OrderByDescending(i=>logits[i])){
            var banned=!double.IsFinite(logits[i]);
            actions.Add(new JsonObject{["row"]=i,["prob"]=Math.Exp(logits[i]-max)/sum,["delta_logit"]=banned?-1000:logits[i]-max,["banned"]=banned});
        }
        reply["model"]=Meta(name);reply["frame_character"]=ch;reply["actions"]=actions;
        reply["pwin"]=1/(1+Math.Exp(-win));reply["infer_ms"]=watch.Elapsed.TotalMilliseconds;
        reply["reset_flags"]=134216475;
        return reply;
    }
}
