using System;
using Godot;
using HarmonyLib;
using SpireAdvisor.Advisor;
using SpireAdvisor.Decisions;
using SpireAdvisor.Game;
using X=XiaoSpireHint;

namespace AdvisorLink;
public static partial class Bridge {
    // The native hint button, F1, and settings.txt all share one persisted value.
    static bool InkEnabled=>X.Settings.Hint;
    static bool? previousMode;
    static bool refreshAdvisor;
    static Button modeButton;
    static string ModeTitle(bool coop){
        var title=InkEnabled?"Ink Spark":"SpireAdvisor";
        if(!coop)return title;
        if(Labels.Chinese)return title+(AutoOn?" · 联机本人自动战斗":" · 联机仅提示");
        return title+(AutoOn?" · Co-op auto-battle (you only)":" · Co-op advice only");
    }
    static string ModeButton()=>InkEnabled?"SL  ·  切到 NoSL  [F1]":"NoSL  ·  切到 SL  [F1]";
    static void CheckMode(){
        bool enabled=InkEnabled;
        if(previousMode==enabled)return;
        bool initial=previousMode==null;
        previousMode=enabled;
        if(!enabled && X.Pilot.On)X.Pilot.Set(false);
        if(initial)return;
        EndLinkedFight();
        refreshAdvisor=true;
        pending=null;
        claimed=false;
        choice=null;
        // The native Picker.Tidy(false) releases any in-flight pilot selection.
        // Do not allow its worker to resolve that choice a second time.
        Put("_taskPick",null);
        Invalidate(true);
        if(wiredPanel!=null && GodotObject.IsInstanceValid(wiredPanel))X.Overlay.Hide();
        Console.WriteLine("[AdvisorLink] "+(enabled?"SL / Ink Spark":"NoSL / SpireAdvisor"));
    }

    static readonly AccessTools.FieldRef<AdvisorLoop,long> SerialOf=AccessTools.FieldRefAccess<AdvisorLoop,long>("_serial");
    static readonly AccessTools.FieldRef<AdvisorLoop,AutoPlay> AutoOf=AccessTools.FieldRefAccess<AdvisorLoop,AutoPlay>("_autoPlay");
    static void RefreshAdvisor(AdvisorLoop __instance){
        WatchRoom(__instance);
        if(!refreshAdvisor)return;
        if(roomLoop==__instance){
            ResetCoopAdvice(__instance);
            refreshAdvisor=false;
            return;
        }
        // Reject a reply still in flight before PollReply or AssistTop can use it.
        SerialOf(__instance)++;
        Asked(__instance)=null;
        Marked(__instance)=-1;
        MarksOf(__instance)?.Clear();
        HudOf(__instance)?.ClearRows();
        AutoOf(__instance)?.ResetPending();
        Hash(__instance)=0;
        __instance.RequestImmediateScan();
        refreshAdvisor=false;
    }
}
