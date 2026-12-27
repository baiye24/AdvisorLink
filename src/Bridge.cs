using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.GameActions;
using SpireAdvisor.Advisor;
using SpireAdvisor.Decisions;
using SpireAdvisor.Game;
using SpireHost.Driver;

[assembly: AssemblyTitle("AdvisorLink Mobile ONNX")]
[assembly: AssemblyCompany("baiye24")]
[assembly: AssemblyVersion("1.3.1.0")]
[assembly: AssemblyFileVersion("1.3.1.0")]
namespace AdvisorLink;

[ModInitializer("Init")]
public static partial class Bridge
{
    const string PatchId="baiye24.advisorlink.mobile.onnx";
    static Harmony h;
    public static void Initialize()=>Init();
    public static void Init()
    {
        try
        {
            Install();
            Console.WriteLine("[AdvisorLinkMobileONNX] Ready 1.3.1 / SpireAdvisorONNX 0.4.2 / multiplayer advice only");
        }
        catch(Exception ex)
        {
            Console.WriteLine("[AdvisorLinkMobileONNX] Disabled: "+ex);
        }
    }

    public static void Install()
    {
        if (h!=null) return;
        if(typeof(Scanner).Assembly.ManifestModule.ModuleVersionId!=new Guid("7b1d53aa-99e5-4c88-944d-ca2836015218"))
            throw new NotSupportedException("Required SpireAdvisorONNX 0.4.2 android-touchbar-v3. No patches installed.");
        h=new Harmony(PatchId);
        try
        {
            InstallSafety();
            InstallInference();
            InstallEvents();
            InstallCombatSearch();
            Hook(typeof(RunContext),"SeatScreen",nameof(UnknownScreen));
            Hook(typeof(RunContext),"SeatStatusBits",nameof(UnknownStatus));
            Hook(typeof(Labels),"Target",nameof(TeammateTarget));
            Hook(typeof(Labels),"Of",post:nameof(PotionLabel));
            Hook(typeof(SelectionCapture),"Top",post:nameof(LocalPrompt));
            Hook(typeof(InputLog),"PreEnqueue",nameof(LocalInput));
            Hook(typeof(InputLog),"PrePurchase",trans:nameof(Players));
            Hook(typeof(InputLog),"PreReward",trans:nameof(Players));
            foreach(var m in new[]{"CurrentRunCharacterId","CurrentRunGameModeEnum","ContextLine","IsInSoloRun"})
                Hook(typeof(AdvisorLoop),m,trans:nameof(Players));
            Hook(typeof(AdvisorLoop),"UpdateStatus",trans:nameof(StatusLabels));
            Hook(typeof(AdvisorLoop),"UpdateMismatchWarning",trans:nameof(StatusLabels));
            Hook(typeof(Decision),"Seal",nameof(FinalizeSeat));
            Hook(typeof(FrameSource),"Encode",nameof(SetLocalView));
            Hook(typeof(CombatDecision),"Enumerate",trans:nameof(Slots));
            Hook(typeof(Scanner),"BuildDecision",post:nameof(CheckOwner),trans:nameof(Slots));
            // Activate the multiplayer path only after its read-only guards are installed.
            Hook(typeof(Scanner),"Scan",trans:nameof(Players));
        }
        catch
        {
            h.UnpatchAll(PatchId);
            h=null;
            throw;
        }
    }
    static void Hook(Type t,string name,string pre=null,string post=null,string trans=null)
    {
        var method=AccessTools.Method(t,name)??throw new MissingMethodException(t.FullName,name);
        HarmonyMethod P(string s)=>s==null?null:new HarmonyMethod(AccessTools.Method(typeof(Bridge),s)??throw new MissingMethodException(s));
        h.Patch(method,P(pre),P(post),P(trans));
    }
    static bool Network(INetGameService service)=>service?.Type is NetGameType.Host or NetGameType.Client;
    static bool Coop()
    {
        var rm=RunManager.Instance;
        var run=rm?.DebugOnlyGetState();
        return run!=null && (run.Players.Count>1 || Network(rm.NetService));
    }
    static bool CanAssist(Decision d)
    {
        var rm=RunManager.Instance;
        var run=rm?.DebugOnlyGetState();
        return run!=null && run.Players.Count==1 && !Network(rm.NetService) && ReferenceEquals(run,d?.Episode?.Run);
    }
    // Never guess host if the local peer has not been identified yet.
    static int FindSeat(IReadOnlyList<Player> roster)
    {
        if(roster==null || roster.Count<1 || roster.Count>4) return -1;
        if(roster.Count==1 && !Network(RunManager.Instance?.NetService)) return 0;
        for(int i=0;i<roster.Count;i++)
            if(roster[i]!=null && LocalContext.IsMe(roster[i])) return i;
        return -1;
    }
    static bool TryLocate(RunState run,out int seat)=>(seat=FindSeat(run?.Players))>=0;
    static int LocalCount(IReadOnlyList<Player> roster)=>FindSeat(roster)<0?0:1;
    static int LocalIndex(IReadOnlyList<Player> roster)
    {
        int index=FindSeat(roster);
        if(index<0)throw new InvalidOperationException("No local player");
        return index;
    }
    static Player LocalPlayer(IReadOnlyList<Player> roster,int ignored)=>roster[LocalIndex(roster)];
    static int Here()=>LocalIndex(RunManager.Instance?.DebugOnlyGetState()?.Players);
    static bool LocalInput(GameAction __0)=>!Coop() || (__0!=null && __0.OwnerId==LocalContext.NetId);
    static bool UnknownScreen(ref DecisionKind __result){__result=default;return false;}
    static bool UnknownStatus(ref int __result){__result=0;return false;}
    static int TargetPeer(Decision d,LegalAction action)
    {
        var players=d?.Episode?.Run?.Players;
        if(players==null || players.Count<=1 || action.Target.IsNone || action.Target.Object==null)return -1;
        for(int i=0;i<players.Count;i++)
            if(i!=d.ActingSeat && ReferenceEquals(players[i].Creature,action.Target.Object))return i;
        return -1;
    }
    static bool TeammateTarget(Decision __0,LegalAction __1,ref string __result)
    {
        int peer=TargetPeer(__0,__1);
        if(peer<0)return true;
        __result=(Labels.Chinese?" -> 队友 P":" -> teammate P")+(peer+1);
        return false;
    }
    static void PotionLabel(Decision __0,int __1,ref string __result)
    {
        if(Labels.Chinese && __result?.StartsWith("喝下 ",StringComparison.Ordinal)==true &&
           TargetPeer(__0,__0.Actions[__1])>=0)__result="使用 "+__result.Substring(3);
    }
    static void LocalPrompt(List<SelectionPrompt> ____open,ref SelectionPrompt __result)
    {
        if(Coop()) __result=____open.LastOrDefault(p=>p.IsOpen && p.Player!=null && LocalContext.IsMe(p.Player));
    }
    static bool LocalOwner(Decision decision,Player me)=>decision?.Context switch
    {
        RewardContext r => ReferenceEquals(r.Set?.Player,me),
        CardRewardContext r => ReferenceEquals(r.Reward?.Player,me),
        EventContext e => ReferenceEquals(e.Event?.Owner,me),
        BundleContext b => ReferenceEquals(b.Player,me),
        _ => true
    };
    static void CheckOwner(RunState __1,Player __2,ScanResult __3,Decision ____d,ref bool __result)
    {
        if(!__result || !Coop())return;
        if(!TryLocate(__1,out int pos) || !ReferenceEquals(__1.Players[pos],__2) || !LocalOwner(____d,__2))
        {
            __3.Note="waiting for local player";
            __result=false;
        }
    }
    static void FinalizeSeat(Decision __instance)
    {
        var roster=__instance.Episode?.Run?.Players;
        if(roster==null || roster.Count<=1)return;
        int seat=LocalIndex(roster);
        __instance.ActingSeat=seat;
        for(int i=0;i<__instance.Actions.Count;i++)
        {
            var a=__instance.Actions[i];
            a.Seat=seat;
            __instance.Actions[i]=a;
        }
    }
    static void SetLocalView(FrameSource __instance,Decision __0)
    {
        bool multi=__0?.Episode?.Run?.Players.Count>1 || Coop();
        if(multi && (!TryLocate(__0?.Episode?.Run,out int seat) || seat!=__0.ActingSeat))
            throw new InvalidOperationException("Stale local seat");
        var o=__instance.Encoder.Options;
        o.ViewMode=multi?1:0;
        o.ViewSeat=multi?__0.ActingSeat:-1;
    }
    static MethodInfo Own(string name)=>AccessTools.Method(typeof(Bridge),name)??throw new MissingMethodException(name);

    // Rewrite only the original solo checks and index-zero lookups. Leave the
    // actual roster untouched, including the multi-row public state encoder.
    static IEnumerable<CodeInstruction> Players(IEnumerable<CodeInstruction> instructions,MethodBase original)
    {
        var list=instructions.ToList();
        int checks=0,lookups=0;
        for(int i=0;i<list.Count-1;i++)
        {
            if(list[i].operand is not MethodInfo prop || prop.Name!="get_Players" || prop.DeclaringType!=typeof(RunState))continue;
            if(list[i+1].operand is MethodInfo count && count.Name=="get_Count")
            {
                list[i+1].opcode=OpCodes.Call;
                list[i+1].operand=Own(nameof(LocalCount));
                checks++;
            }
            else if(i+2<list.Count && list[i+1].opcode==OpCodes.Ldc_I4_0 &&
                list[i+2].operand is MethodInfo index && index.Name=="get_Item")
            {
                list[i+2].opcode=OpCodes.Call;
                list[i+2].operand=Own(nameof(LocalPlayer));
                lookups++;
            }
        }
        var expected=original.Name switch
        {
            "CurrentRunCharacterId"=>(1,2),
            "CurrentRunGameModeEnum" or "IsInSoloRun"=>(1,0),
            "ContextLine"=>(0,1),
            _=>(1,1)
        };
        if((checks,lookups)!=expected)throw new InvalidProgramException($"{original.Name}: found {checks}/{lookups} player accesses");
        return list;
    }
    static IEnumerable<CodeInstruction> Slots(IEnumerable<CodeInstruction> instructions,MethodBase original)
    {
        var list=instructions.ToList();
        int hits=0;
        for(int i=2;i<list.Count;i++)
        {
            if(list[i].operand is not MethodBase called)continue;
            int offset=called.DeclaringType==typeof(CardSelectBuilder) && (called.IsConstructor || called.Name=="Build")?1:
                called.DeclaringType==typeof(CombatContext) && called.Name=="SeatSlot"?2:0;
            if(offset==0)continue;
            var c=list[i-offset];
            if(c.opcode!=OpCodes.Ldc_I4_0)throw new InvalidProgramException(original.Name+" seat");
            c.opcode=OpCodes.Call;
            c.operand=Own(nameof(Here));
            hits++;
        }
        if(hits!=(original.Name=="BuildDecision"?2:1))throw new InvalidProgramException(original.Name+" slot count="+hits);
        return list;
    }
    static IEnumerable<CodeInstruction> StatusLabels(IEnumerable<CodeInstruction> instructions)
    {
        foreach(var ins in instructions)
        {
            if(ins.opcode==OpCodes.Ldstr)ins.operand=(string)ins.operand switch {
                "等待单人对局"=>"等待对局",
                "Waiting for a solo run"=>"Waiting for a run",
                "多人对局：暂不支持"=>"联机中，等待识别本地玩家",
                "multiplayer run: not supported"=>"Waiting for local player",
                "仅支持单人标准模式或故障机器人单人恐惧模式"=>"支持标准模式及故障机器人恐惧模式",
                "Solo Standard or solo Defect Dread only"=>"Standard or Defect Dread only",
                var t=>t
            };
            yield return ins;
        }
    }
}
