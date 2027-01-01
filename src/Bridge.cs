using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
#if !STABLE
using System.Reflection.Emit;
#endif
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using SpireAdvisor.Advisor;
using SpireAdvisor.Decisions;
using SpireAdvisor.Game;
using SpireAdvisor.Net;
using SpireAdvisor.Ui;
using SpireHost.Driver;
using X=XiaoSpireHint;
[assembly: AssemblyTitle("AdvisorLink")]
[assembly: AssemblyCompany("baiye24")]
[assembly: AssemblyVersion("1.2.15.0")]
[assembly: AssemblyFileVersion("1.2.15.0")]
namespace AdvisorLink;

public static partial class Bridge {
    const string Id="baiye24.advisorlink.coop.v1";
    static Harmony h;
    static int seat;
    static bool multi;
    static bool paused,restore;
    public static void Init(){
        if(h!=null)return;
        try {
            Install();
#if STABLE
            Godot.GD.Print("[AdvisorLink] Ready / v1.2.15 · Stable 0.111.1 · SL/NoSL · SpireAdvisor 1.9.0 + Ink Spark 0.1.46");
#else
            Godot.GD.Print("[AdvisorLink] Ready / v1.2.15 · Beta 0.115.0 · SL/NoSL · SpireAdvisor 1.9.0 + Ink Spark 0.1.46");
#endif
        } catch(Exception ex) {
            h?.UnpatchAll(Id); h=null;
            Godot.GD.PrintErr("[AdvisorLink] Integration disabled: "+ex);
        }
    }
#if STABLE
    static void Hook(Type t,string name,string pre=null,string post=null) {
        var m=AccessTools.Method(t,name) ?? throw new MissingMethodException(t.FullName,name);
        HarmonyMethod P(string n)=>n==null?null:new HarmonyMethod(AccessTools.Method(typeof(Bridge),n)??throw new MissingMethodException(n));
        h.Patch(m,P(pre),P(post));
#else
    static void Hook(Type t,string name,string pre=null,string post=null,string trans=null) {
        var m=AccessTools.Method(t,name) ?? throw new MissingMethodException(t.FullName,name);
        HarmonyMethod P(string n)=>n==null?null:new HarmonyMethod(AccessTools.Method(typeof(Bridge),n)??throw new MissingMethodException(n));
        h.Patch(m,P(pre),P(post),P(trans));
#endif
    }
    public static void Install(){
        if(h!=null)return;
#if STABLE
        if(!SpireAdvisor.Entry.IsSupportedGame || typeof(Scanner).Assembly.ManifestModule.ModuleVersionId.ToString()!="3faed1d8-6fac-41cc-9ed6-8942fc61cb3f" ||
           typeof(X.Entry).Assembly.ManifestModule.ModuleVersionId.ToString()!="d842da4a-4c9e-4940-899f-3375e2cb2e07")
            throw new NotSupportedException("Use the paired Stable SpireAdvisor build and XiaoSpireHint 0.1.46");
#else
        if(typeof(Scanner).Assembly.ManifestModule.ModuleVersionId.ToString()!="e1f9fdf2-a346-483a-8429-2476f90b1172" ||
           typeof(X.Entry).Assembly.ManifestModule.ModuleVersionId.ToString()!="d842da4a-4c9e-4940-899f-3375e2cb2e07")
            throw new NotSupportedException("Install original SpireAdvisor v1.9.0 and XiaoSpireHint v0.1.46 builds");
#endif
        h=new Harmony(Id);
        Hook(typeof(AutoPlay),"Tick",nameof(MayTick));
        Hook(typeof(Assist),"Apply",nameof(MayAssist));
        Hook(typeof(AdvisorLoop),"AssistTop",nameof(MayAssist));
#if !STABLE
        Hook(typeof(Scanner),"Scan",post:nameof(PreferTabletExit),trans:nameof(Adjust));
        Hook(typeof(Scanner),"BuildDecision",trans:nameof(Adjust));
        Hook(typeof(CombatDecision),"Enumerate",trans:nameof(Adjust));
#else
        Hook(typeof(Scanner),"Scan",post:nameof(PreferTabletExit));
#endif
        Hook(typeof(Decision),"Reset",nameof(Acting));
        Hook(typeof(Decision),"Seal",nameof(Normalize));
        Hook(typeof(SelectionCapture),"Top",post:nameof(Prompt));
        Hook(typeof(SpireHost.Obs.Encoding.ObsEncoder),"EncodeDecision",nameof(LargeParty));
        Hook(typeof(FrameSource),"Encode",nameof(View),post:nameof(RememberEvent));
        Hook(typeof(RunContext),"SeatScreen",nameof(NoScreen));
        Hook(typeof(RunContext),"SeatStatusBits",nameof(NoStatus));
#if STABLE
        Hook(typeof(AdvisorLoop),"IsInSoloRun",post:nameof(HasRun));
        Hook(typeof(AdvisorLoop),"OnFrame",pre:nameof(RefreshAdvisor));
#else
        Hook(typeof(AdvisorLoop),"CurrentRunCharacterId",trans:nameof(Adjust));
        Hook(typeof(AdvisorLoop),"CurrentRunGameModeEnum",trans:nameof(Adjust));
        Hook(typeof(AdvisorLoop),"ContextLine",trans:nameof(Adjust));
        Hook(typeof(AdvisorLoop),"IsInSoloRun",post:nameof(HasRun));
        Hook(typeof(AdvisorLoop),"OnFrame",pre:nameof(RefreshAdvisor),trans:nameof(Adjust));
#endif
        Hook(typeof(AdvisorLoop),"RefreshMarks",nameof(MayMark));
        Hook(typeof(AdvisorLoop),"MarkOnGameUi",nameof(MayMark));
        Hook(typeof(AdvisorClient),"Post",nameof(SaveFrame),nameof(Posted));
        h.Patch(AccessTools.Method(typeof(AdvisorLoop),"Step"),
            prefix:new HarmonyMethod(typeof(Bridge),nameof(StartStep)),
            finalizer:new HarmonyMethod(typeof(Bridge),nameof(RecoverStep)));
        Hook(typeof(AdvisorClient),"TakeReply",post:nameof(Review));
        Hook(typeof(AdvisorLoop),"Keys",post:nameof(OnRunKeys));
        Hook(typeof(AdvisorLoop),"Dispose",nameof(EndLoop));
        SetupInk();
        SetupMousePanel();
#if STABLE
        SpireAdvisor.StableLink.LocatePlayer=Locate;
        SpireAdvisor.StableLink.SuppressScan=Sync;
#endif
    }
    // AutoIndex drives both the advisor highlight and solo autoplay. Leave
    // the original buttons intact for manual play and multiplayer voting.
    static void PreferTabletExit(ScanResult __result){
        if(__result?.State is not (ScanState.Ask or ScanState.Auto) ||
           __result.Decision is not {Kind:DecisionKind.Event,Context:EventContext page} d ||
           page.Finished || page.Event is not MegaCrit.Sts2.Core.Models.Events.TabletOfTruth)return;
        for(int row=0;row<d.Actions.Count;row++){
            var action=d.Actions[row];
            if(action.Verb!=Verb.ChooseOption || action.Seat!=d.ActingSeat)continue;
            var index=action.Source.Index;
            if((uint)index>=(uint)page.Options.Count)continue;
            var option=page.Options[index];
            if(!option.Legal || option.IsLocked || option.WillKillPlayer || option.Synthesized)continue;
            if(option.TextKey is "TABLET_OF_TRUTH.pages.INITIAL.options.SMASH" or
                                 "TABLET_OF_TRUTH.pages.DECIPHER.options.GIVE_UP"){
                __result.AutoIndex=row;
                __result.State=ScanState.Auto;
                return;
            }
        }
        // An altered page without a safe exit must not auto-decipher.
        __result.AutoIndex=-1;
        __result.State=ScanState.Busy;
        __result.Note="Tablet of Truth: manual choice required";
    }
    static bool Coop(){
        var rm=RunManager.Instance;
        return rm?.DebugOnlyGetState() is {} r && (r.Players.Count>1 ||
            rm.NetService?.Type is NetGameType.Host or NetGameType.Client);
    }
    static bool MayAssist()=>!Coop()&&!Owns()&&!refreshAdvisor&&!AutoPaused;
    static bool MayTick(AutoPlay __instance,AdvisorLoop __0,double __1,bool __2){
        if(Coop()){
            // Never enter the solo driver in multiplayer. It can click events,
            // close overlays and start new runs without going through Assist.
            CoopFrame(__instance,__0,__1,__2);
            return false;
        }
        if(MayAssist())return true;
        __instance.ResetPending();return false;
    }
    static bool MayMark()=>!Owns();
    static int Locate(IReadOnlyList<Player> players){
        seat=0;multi=players.Count>1;
#if STABLE
        if(!multi)return players.Count==1?0:-1;
        for(int i=0;i<players.Count;i++)if(LocalContext.IsMe(players[i])){seat=i;return i;}
        return -1;
    }
#else
        if(!multi)return players.Count;
        for(int i=0;i<players.Count;i++)if(LocalContext.IsMe(players[i])){seat=i;return 1;}
        return 0;
    }
    static int LocalSeat()=>seat;
#endif
    static void Acting(ref int __2){if(multi)__2=seat;}
    static void Normalize(Decision __instance){
        if(!multi)return;
        __instance.ActingSeat=seat;
        CaptureCoopDecision(__instance);
        var a=__instance.Actions;
        for(int i=0;i<a.Count;i++){var action=a[i];action.Seat=seat;a[i]=action;}
    }
    static void Prompt(List<SelectionPrompt> ____open,ref SelectionPrompt __result){
        if(multi)__result=____open.LastOrDefault(x=>x.IsOpen && x.Player!=null && LocalContext.IsMe(x.Player));
    }
    static void View(FrameSource __instance){
        vocabulary=__instance.Vocab;var o=__instance.Encoder.Options;
        o.ViewMode=multi?1:0;o.ViewSeat=multi?seat:-1;
    }
    static bool NoScreen(ref DecisionKind __result){__result=default;return false;}
    static bool NoStatus(ref int __result){__result=0;return false;}
    static void HasRun(ref bool __result){if(!__result && Coop() && RunManager.Instance.IsInProgress)__result=true;}

#if !STABLE
    // Exact instruction slots belong to the checked upstream build. Preserve branch labels.
    static IEnumerable<CodeInstruction> Adjust(IEnumerable<CodeInstruction> instructions,MethodBase original){
        var c=instructions.ToList();
        void Slot(int i){
            if(c[i].opcode!=OpCodes.Ldc_I4_0)throw new InvalidProgramException(original.Name);
            c[i].opcode=OpCodes.Call;c[i].operand=AccessTools.Method(typeof(Bridge),nameof(LocalSeat));
        }
        switch(original.Name){
          case "Scan":
            if((c[58].operand as MethodInfo)?.Name!="get_Count")throw new InvalidProgramException("Scan");
            c[58].opcode=OpCodes.Call;c[58].operand=AccessTools.Method(typeof(Bridge),nameof(Locate)); Slot(99);break;
          case "BuildDecision":Slot(80);Slot(88);break;
          case "Enumerate":Slot(78);break;
          case "ContextLine":Slot(81);break;
          case "CurrentRunCharacterId":c[30].opcode=OpCodes.Blt;Slot(33);Slot(52);break;
          case "CurrentRunGameModeEnum":c[29].opcode=OpCodes.Blt;break;
          case "OnFrame":

            if(c[53].opcode!=OpCodes.Ldloc_1 || c[70].opcode!=OpCodes.Ldarg_0 || c[70].labels.Count==0)
                throw new InvalidProgramException("AdvisorLoop.OnFrame");
            c.InsertRange(53,new[]{new CodeInstruction(OpCodes.Ldarg_0),CodeInstruction.Call(typeof(Bridge),nameof(Sync)),new CodeInstruction(OpCodes.Brtrue,c[70].labels[0])});
            break;
        }
        return c;
    }
#endif
    static readonly AccessTools.FieldRef<AdvisorLoop,Hud> HudOf=AccessTools.FieldRefAccess<AdvisorLoop,Hud>("_hud");
    static readonly AccessTools.FieldRef<AdvisorLoop,Highlighter> MarksOf=AccessTools.FieldRefAccess<AdvisorLoop,Highlighter>("_marks");
    static readonly AccessTools.FieldRef<AdvisorLoop,long> Marked=AccessTools.FieldRefAccess<AdvisorLoop,long>("_lastMarked");
    static readonly AccessTools.FieldRef<AdvisorLoop,ulong> Hash=AccessTools.FieldRefAccess<AdvisorLoop,ulong>("_lastHash");
    static readonly AccessTools.FieldRef<AdvisorLoop,Decision> Asked=AccessTools.FieldRefAccess<AdvisorLoop,Decision>("<AskDecision>k__BackingField");
    static bool Sync(AdvisorLoop loop){
        var hud=HudOf(loop);
        if(Owns() && !(Coop() && AutoOn)){
            if(!paused){
                paused=true;restore=hud.Visible;Asked(loop)=null;
                MarksOf(loop).Clear(); Marked(loop)=-1;
            }
            hud.SetVisible(restore&&!X.Settings.PanelShown);return true;
        }
        if(paused){paused=false;hud.SetVisible(restore);loop.RequestImmediateScan();Hash(loop)=0;}
        return false;
    }
}
