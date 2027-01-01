using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Runs;
using SpireAdvisor.Advisor;
using SpireAdvisor.Decisions;
using SpireAdvisor.Ui;
using X=XiaoSpireHint;

namespace AdvisorLink;

public static partial class Bridge {
    // The advisor's existing toggle is the sole source of truth for the run.
    static AdvisorLoop activeLoop;
    static readonly AccessTools.FieldRef<AdvisorLoop,SettingsPanel> Preferences=AccessTools.FieldRefAccess<AdvisorLoop,SettingsPanel>("_settings");
    static readonly AccessTools.FieldRef<SettingsPanel,Action<bool>> ApplyAuto=AccessTools.FieldRefAccess<SettingsPanel,Action<bool>>("_setAutoplayEnabled");
    static readonly AccessTools.FieldRef<AdvisorLoop,bool> Switching=AccessTools.FieldRefAccess<AdvisorLoop,bool>("_modelSwitching");
    static readonly AccessTools.FieldRef<AdvisorLoop,bool> Mismatch=AccessTools.FieldRefAccess<AdvisorLoop,bool>("_autoPlayMismatchPaused");
    static readonly Action InkKeys=AccessTools.Method(typeof(X.Entry),"Keys").CreateDelegate<Action>();
    static readonly Func<Node,Action,int,Button> InkButton=AccessTools.Method(typeof(X.Overlay),"MakeButton").CreateDelegate<Func<Node,Action,int,Button>>();
    static SettingsPanel OptionsPanel=>activeLoop==null?null:Preferences(activeLoop);
    static bool AutoOn=>activeLoop!=null && AutoOf(activeLoop).Enabled;
    static bool AutoPaused=>OptionsPanel?.Visible==true || (AutoOn&&(Switching(activeLoop)||Mismatch(activeLoop)));
    static CombatState linkedFight,advisorFight;
    static bool lastAuto,startingPilot,skipInk;
    static Button towerButton;
    static int LinkPace()=>(int)X.Settings.Pace;
    static void SetLinkPace(int index){
        if(index is <0 or >3 || index==LinkPace() || Coop() || !InkEnabled)return;
        X.Settings.Pace=(X.Pace)index;
        X.Settings.Save();
    }
    static void SetLinkMode(bool sl){
        if(InkEnabled!=sl)X.Settings.ToggleHint();
    }
    static void StopAuto(){
        if(!AutoOn)return;
        var options=OptionsPanel;
        ApplyAuto(options)(false);
        options.RefreshFromConfig();
        SyncEnabled();
    }
    static bool PilotClick(){
        if(!Solo())return false;
        if(startingPilot||!AutoOn)return true;
        StopAuto();
        return false;
    }
    static void SyncEnabled(){
        var run=RunManager.Instance?.DebugOnlyGetState();
        var session=Coop()?run:null;
        if(coopRun!=session){
            coopRun=session;
            ClearCoopBattle();
            // Opt in once per co-op run. Neither entering nor leaving a lobby
            // should carry a previous run's auto-play into a new game.
            if(AutoOn){StopAuto();return;}
        }
        bool enabled=AutoOn;
        if(enabled==lastAuto)return;
        lastAuto=enabled;
        coopPlan=lastSelection=null;
        if(coopRun!=null){
            refreshAdvisor=true;
            AutoOf(activeLoop).ResetPending();
        }
        linkedFight=advisorFight=null;
        if(!enabled){
            if(X.Pilot.On)X.Pilot.Set(false);
            ReleaseInkPick();
            until=0;
        }
        Console.WriteLine("[AdvisorLink] Auto-play "+(enabled?"on":"off")+" / "+(InkEnabled?"SL":"NoSL"));
    }
    static void OnRunKeys(AdvisorLoop __instance){
        activeLoop=__instance;
        SyncEnabled();
    }
    static void EndLoop(AdvisorLoop __instance){
        if(roomLoop==__instance)ForgetRoom();
        if(activeLoop!=__instance)return;
        EndLinkedFight();
        ClearCoopBattle();
        coopRun=null;
        activeLoop=null;
        lastAuto=false;
    }
    static void EndLinkedFight(){
        if(linkedFight!=null){
            if(X.Pilot.On)X.Pilot.Set(false);
            ReleaseInkPick();
        }
        linkedFight=advisorFight=null;
    }
    static void LetAdvisorPlay(string reason){
        if(board==null || !AutoOn || advisorFight==board)return;
        advisorFight=board;
        linkedFight=null;
        if(X.Pilot.On)X.Pilot.Set(false);
        ReleaseInkPick();
        claimed=false;
        until=0;
        X.Overlay.Hide();
        refreshAdvisor=true;
        Console.WriteLine("[AdvisorLink] Auto-play / SpireAdvisor for this fight: "+reason);
    }
    // The fallback skips Entry.Frame, so its normal Picker.Tidy(false) may
    // never run. Detach the worker before releasing an already hidden choice.
    static void ReleaseInkPick(){
        if(Read<object>("_taskPick")!=null){
            Put("_taskPick",null);
            Invalidate(false);
        }
        if(X.Picker.Pending!=null && !X.Pilot.On && Solo())X.Picker.Tidy(false);
    }
    // Toolbox and Knowledge Demon can pause SetupPlayerTurn before the first
    // draw. Only the local player's phase tells us when that setup is done.
    static bool Opening(Player player)=>player?.PlayerCombatState is {
        TurnNumber: <=1, Phase: PlayerTurnPhase.None or PlayerTurnPhase.Start or PlayerTurnPhase.AutoPrePlay
    };
    // A manually enabled pilot may still be on from the preceding fight.
    // Keep these choices on the visible game UI even before our first frame.
    static bool AllowInkSelector()=>Solo() && !Opening(X.Reader.Me(X.Reader.Run()));
    // A native rejection or no-win result must not be overridden on the next
    // frame. A new fight or an explicit mode change can enable the pilot again.
    static bool BeginPilotFrame(){
        SyncEnabled();
        if(board!=linkedFight && board!=advisorFight)EndLinkedFight();
        if(board==null||!AutoOn||!InkEnabled)EndLinkedFight();
        if(AutoPaused)return false;
        if(board==null||!AutoOn||!InkEnabled||!Solo())return true;
        if(advisorFight==board)return false;
        if(!X.Core.Loaded){LetAdvisorPlay("core unavailable");return false;}
        if(linkedFight==null){
            // Let the advisor handle visible pre-draw choices; never wait for
            // a non-empty hand (some legitimate effects leave it empty).
            if(self.PlayerCombatState.TurnNumber<=1 &&
               (self.PlayerCombatState.Phase!=PlayerTurnPhase.Play ||
                RunManager.Instance.ActionQueueSynchronizer?.CombatState!=ActionSynchronizerCombatState.PlayPhase))
                return false;
            linkedFight=board;
            if(!X.Pilot.On){
                startingPilot=true;
                try{X.Entry.TogglePilot();}finally{startingPilot=false;}
            }
            if(!X.Pilot.On){LetAdvisorPlay("pilot unavailable");return false;}
            GD.Print($"[AdvisorLink] Auto-play / Ink Spark engaged / turn={self.PlayerCombatState.TurnNumber} phase={self.PlayerCombatState.Phase} hand={self.PlayerCombatState.Hand.Cards.Count}");
        }
        return true;
    }
    static void FinishPilotFrame(bool blocked){
        if(linkedFight==null || !AutoOn || board!=linkedFight)return;
        var answer=Read<X.Answer>("_answer");
        if(!X.Pilot.On || answer?.NoWin==true)LetAdvisorPlay("pilot stopped");
        else if(blocked)LetAdvisorPlay("unsafe action");
        else if(answer?.Err is string err && err!="wait" && err!="busy")LetAdvisorPlay(err);
    }
    static void PauseInkFrame(){
        // Keep the native mode and cancel hotkeys live. Do not resolve any
        // pending card picker while the player is editing settings.
        X.Settings.Poll();
        Put("_focused",DisplayServer.WindowIsFocused());
        InkKeys();
        X.Turbo.Set(false);
        if(wiredPanel!=null&&GodotObject.IsInstanceValid(wiredPanel)){
            X.Overlay.Hide();
            if(board!=null && !AutoPaused && (advisorFight==board || AutoOn)){
                var status=advisorFight==board
                    ? (Labels.Chinese?"本场由顾问接手":"Advisor active this fight")
                    : (Labels.Chinese?"等待开局结算":"Waiting for turn setup");
                X.Overlay.Panel(false,status,X.Settings.PanelShown,false);
            }else wiredPanel.Visible=false;
        }
        until=0;
    }
    static void ShowTowerControls(Button pilot,Button mode,bool coop){
        if(towerButton==null||!GodotObject.IsInstanceValid(towerButton)||towerButton.GetParent()!=mode.GetParent()){
            var box=mode.GetParent();
            towerButton=InkButton(box,()=>OptionsPanel?.Toggle(),15);
            towerButton.Name="AdvisorLinkSettings";
            box.MoveChild(towerButton,mode.GetIndex()+1);
            pilot.Name="AdvisorLinkStopAuto";
        }
        bool linked=AutoOn&&!coop;
        pilot.Visible=!coop&&(InkEnabled||linked);
        if(linked)pilot.Text=Labels.Chinese?"停止自动爬塔":"Stop auto-play";
        towerButton.Text=coop?(Labels.Chinese?"战斗设置":"Combat settings"):(Labels.Chinese?"爬塔设置":"Auto-play settings");
        towerButton.Visible=OptionsPanel!=null;
    }
}
