using System;
using System.Text.Json.Nodes;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;
using SpireAdvisor.Advisor;
using SpireAdvisor.Decisions;
using SpireAdvisor.Net;

namespace AdvisorLink;

public static partial class Bridge {
    static AdvisorLoop roomLoop;
    static object roomRun, roomToken;
    static bool wasTraveling, wasOwned;
    static ulong failedHash;
    static readonly AccessTools.FieldRef<AdvisorLoop,ScanResult> LatestScan=AccessTools.FieldRefAccess<AdvisorLoop,ScanResult>("<LastScan>k__BackingField");
    static readonly AccessTools.FieldRef<AdvisorLoop,ScanState> DisplayState=AccessTools.FieldRefAccess<AdvisorLoop,ScanState>("_shownState");
    static readonly AccessTools.FieldRef<AdvisorLoop,JsonObject> VisibleReply=AccessTools.FieldRefAccess<AdvisorLoop,JsonObject>("_reply");

    // Keep the run's action history and model session. Only invalidate the visible decision.
    static void ResetCoopAdvice(AdvisorLoop loop){
        SerialOf(loop)++;
        Asked(loop)=null;
        LatestScan(loop)=null;
        VisibleReply(loop)=null;
        DisplayState(loop)=ScanState.NoRun; // Render must not rebuild rows from the previous decision.
        Hash(loop)=0;
        Marked(loop)=-1;
        pending=null;
        scannedPosition=coopPlan=null;
        loop.RequestImmediateScan();
        MarksOf(loop)?.Clear();
        var hud=HudOf(loop);
        hud?.ClearRows();
        hud?.SetContext("");
        hud?.SetMetrics(null,null,null,null,null);
        hud?.SetStatus(null);
        AutoOf(loop)?.ResetPending();
    }

    static void TrackCoopRoom(AdvisorLoop loop,object run,object room,bool traveling,bool owned){
        if(roomLoop==loop && ReferenceEquals(roomRun,run) && ReferenceEquals(roomToken,room)
           && wasTraveling==traveling && wasOwned==owned)return;
        roomLoop=loop;
        roomRun=run;
        roomToken=room;
        wasTraveling=traveling;
        wasOwned=owned;
        failedHash=0;
        ResetCoopAdvice(loop);
    }

    static void ForgetRoom(){
        roomLoop=null;
        roomRun=roomToken=null;
        wasTraveling=wasOwned=false;
    }

    // OnFrame polls replies before Sync. Detect transitions before that poll, even on
    // frames where the scanner is throttled or Ink owns the combat panel.
    static void WatchRoom(AdvisorLoop loop){
        if(!Coop()){
            if(roomLoop!=null)ForgetRoom();
            return;
        }
        var rm=RunManager.Instance;
        var run=rm.DebugOnlyGetState();
#if STABLE
        bool changing=MegaCrit.Sts2.Core.Nodes.NGame.Instance?.Transition?.InTransition==true;
#else
        bool changing=rm.IsChangingRooms;
#endif
        TrackCoopRoom(loop,run,run.CurrentRoom,changing || NMapScreen.Instance?.IsTraveling==true,Owns() && !AutoOn);
    }

    static void Posted(Request __0){
        if(roomLoop!=null && __0.Serial==SerialOf(roomLoop))postedThisStep=true;
    }
    // Step caches the hash before labels, encoding metadata and Post finish.
    // A failed submission must not suppress the next scan of that same position.
    static void RecoverStep(AdvisorLoop __instance,Exception __exception,ulong __state){
        if(__exception==null || roomLoop!=__instance || Hash(__instance)==__state)return;
        if(!postedThisStep)Hash(__instance)=0;
    }
    static bool postedThisStep;
    static void StartStep(AdvisorLoop __instance,out ulong __state){
        __state=roomLoop==__instance?Hash(__instance):0;
        postedThisStep=false;
    }
    static void RetryError(long serial,JsonObject result){
        var loop=roomLoop;
        if(loop==null || result==null || serial!=SerialOf(loop))return;
        if(result["ok"] is not JsonValue ok || !ok.TryGetValue(out bool success))return;
        if(success){failedHash=0;return;}
        // Schema negotiation is owned by PollReply. Retry other explicit failures once per position.
        if(result["error"]?.ToString()=="reset_flags_mismatch" || failedHash==Hash(loop))return;
        failedHash=Hash(loop);
        Hash(loop)=0;
        loop.RequestImmediateScan();
    }
}
