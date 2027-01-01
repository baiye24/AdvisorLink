using System;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Runs;
using SpireAdvisor.Advisor;
using SpireAdvisor.Decisions;
using SpireAdvisor.Game;
using SpireHost.Driver;
using SpireHost.Driver.Combat;
using X=XiaoSpireHint;

namespace AdvisorLink;

public static partial class Bridge {
    static RunState coopRun;
    static CombatState coopBattle;
    static X.Answer coopAnswer;
    static string scannedPosition,coopPlan,lastSelection;
    static double performAt;

    static void ClearCoopBattle(){
        ResetCoopAction();
        coopBattle=null;
        coopPlan=scannedPosition=lastSelection=null;
        coopAnswer=null;
    }

    // The scanner reuses the same Decision instance. Save a snapshot at Seal,
    // not at reply time: a teammate can change the fight while the model runs.
    static void CaptureCoopDecision(Decision d){
        scannedPosition=d.Kind==DecisionKind.Combat && d.Context is CombatContext combat &&
            self?.PlayerCombatState!=null && board!=null && combat.State==board && AutoOn
            ?CoopPosition(self,board):null;
    }

    static int SuggestedRow(AdvisorLoop loop,Decision d){
        var s=loop.LastScan;
        if(s.State==ScanState.Auto)return s.AutoIndex;
        if(s.State==ScanState.Ask && loop.AskDecision==d &&
           loop.AskReply?["actions"] is JsonArray {Count:>0} a && a[0]?["row"] is JsonValue v &&
           v.TryGetValue<int>(out int row))return row;
        return -1;
    }

    static bool Due(string key,double now,int delay){
        if(coopPlan!=key){
            coopPlan=key;
            performAt=now+Math.Max(50,delay);
        }
        return now>=performAt;
    }

    static void CoopChoice(AdvisorLoop loop,Player me,SelectionPrompt prompt,double now){
        var scan=loop.LastScan;
        if(!prompt.IsOpen || prompt.Player!=me || scan?.Selection?.Prompt!=prompt ||
           scan.Decision is not {Kind:DecisionKind.CardSelect,Context:CardSelectContext {InCombat:true} ctx} d ||
           !LocalDecision(d,me))return;
        var top=NOverlayStack.Instance?.Peek();
        bool inHand=ctx.Kind is CardSelectKind.Hand or CardSelectKind.HandDiscard or CardSelectKind.HandUpgrade;
        if(inHand ? top!=null || NPlayerHand.Instance?.IsInCardSelection!=true
                  : top is not (NChooseACardSelectionScreen or NSimpleCardSelectScreen or NCombatPileCardSelectScreen))
            return;
        var row=SuggestedRow(loop,d);
        if((uint)row>=(uint)d.Actions.Count)return;
        var a=d.Actions[row];
        if(a.Seat!=d.ActingSeat || a.Verb is not (Verb.SelectCard or Verb.ConfirmSelection or Verb.Skip))return;
        string key=$"pick/{prompt.Serial}/{ctx.Picked.Count}/{d.ShapeHash()}/{row}";
        if(key==lastSelection || !Due(key,now,AutoOf(loop).CardSelectMs))return;
        // Use a single visible click. The solo helper may scroll, dismiss peek
        // mode or issue further clicks on later frames after F10 is turned off.
        var view=inHand?(Node)NPlayerHand.Instance:top as Node;
        if(view==null || !GodotObject.IsInstanceValid(view))return;
        var peek=inHand?NPlayerHand.Instance.PeekButton:ReadField(view,"_peekButton");
        if(peek!=null && peek.GetType().GetProperty("IsPeeking")?.GetValue(peek) is true)return;
        if(a.Verb==Verb.SelectCard){
            var holder=Assist.FindAll<NCardHolder>(view).FirstOrDefault(h=>h.IsVisibleInTree() &&
                !h.IsQueuedForDeletion() && h.CardModel is {} candidate &&
                (candidate.Owner==null || candidate.Owner==me) && !ctx.Picked.Contains(candidate) &&
                scan.Selection.Raw.Contains(candidate) && scan.Selection.OrdinalOf(candidate)==a.Source.Index);
            if(holder==null)return;
            if(view is NCardGridSelectionScreen){
                if(ReadField(view,"_grid") is not NCardGrid grid)return;
                grid.EmitSignal(NCardGrid.SignalName.HolderPressed,holder);
            }else holder.EmitSignal(NCardHolder.SignalName.Pressed,holder);
        }else{
            // Grids use their normal confirmation button for an empty choice.
            var field=inHand?"_selectModeConfirmButton":
                top is NChooseACardSelectionScreen && a.Verb==Verb.Skip?"_skipButton":"_confirmButton";
            if(ReadField(view,field) is not NButton button || !GodotObject.IsInstanceValid(button) ||
               !button.IsEnabled || !button.IsVisibleInTree() || button.IsQueuedForDeletion())return;
            button.ForceClick();
        }
        lastSelection=key;
        coopPlan=null;
        loop.RequestImmediateScan();
    }

    static bool LocalDecision(Decision d,Player me)=>d.Episode?.Run==coopRun &&
        (uint)d.ActingSeat<(uint)coopRun.Players.Count && coopRun.Players[d.ActingSeat]==me;

    // The two sources of advice share one submission path. Ink's solo Pilot
    // and global picker stay disabled, including when another player is picking.
    static void CoopFrame(AutoPlay auto,AdvisorLoop loop,double now,bool paused){
        var rm=RunManager.Instance;
        var cm=CombatManager.Instance;
        var battle=cm?.DebugOnlyGetState();
        if(coopBattle!=battle || cm?.IsOverOrEnding==true || cm?.IsInProgress!=true){
            if(coopBattle!=null)ClearCoopBattle();
            if(battle==null || cm?.IsInProgress!=true || cm.IsOverOrEnding)return;
            coopBattle=battle;
        }
        if(!auto.Enabled || paused || refreshAdvisor || Assist.Running || !AutoOn || AutoPaused ||
           coopRun==null || coopRun.Players.Count<2 || rm.DebugOnlyGetState()!=coopRun || !rm.IsInProgress || coopRun.IsGameOver ||
#if STABLE
           MegaCrit.Sts2.Core.Nodes.NGame.Instance?.Transition?.InTransition==true ||
#else
           rm.HasRunEnded || rm.IsChangingRooms ||
#endif
           rm.IsCleaningUp || rm.IsPaused || cm.IsPaused ||
           rm.NetService is not {IsConnected:true,Type:NetGameType.Host or NetGameType.Client} ||
           NCapstoneContainer.Instance?.InUse==true || NModalContainer.Instance?.OpenModal!=null ||
           NMapScreen.Instance?.IsOpen==true){
            coopPlan=null;
            return;
        }
        var me=self;
        if(board!=battle || me?.PlayerCombatState==null || !me.Creature.IsAlive ||
           !LocalContext.IsMe(me) || rm.NetService.NetId!=me.NetId || !coopRun.Players.Contains(me))return;
        // An accepted card can be waiting for its own choice while the action
        // queue is paused. Resolve that choice before testing queue readiness.
        if(SelectionCapture.Top() is {} prompt){
            CoopChoice(loop,me,prompt,now);
            return;
        }
        if(WaitingForCoopAction(me,battle) || NOverlayStack.Instance?.Peek()!=null ||
           NPlayerHand.Instance?.IsInCardSelection==true ||
           CombatReadiness.Engine(cm,rm,out var state)!=NotReady.Ready || state!=battle ||
           CombatReadiness.Seat(cm,rm,me,true)!=NotReady.Ready){
            coopPlan=null;
            return;
        }
        var live=CoopPosition(me,battle);
        if(live!=position){coopPlan=null;return;}
        CardModel card=null;
        PotionModel potion=null;
        Creature target=null;
        string source;
        if(InkEnabled && !discard && coopAnswer is {} ink && Read<X.Answer>("_answer")==ink &&
           LocalAnswer(ink,me,battle) && !IsUnsafeGambit(ink,me,battle)){
            source="Ink";
            if(ink.Act=="play")card=me.PlayerCombatState.Hand.Cards.First(c=>X.Ids.Of(c)==ink.Card);
            else if(ink.Act=="potion")potion=me.PotionSlots[ink.Slot];
            else if(ink.Act!="end")return;
            if(ink.Target.HasValue){
                target=battle.Enemies.FirstOrDefault(e=>e.CombatId==(uint?)ink.Target.Value);
                if(target==null)return;
            }
        }else{
            bool retired=discard && retiredCoopJob!=null && Job==retiredCoopJob;
            if(InkEnabled && (Owns() || (!retired && (Job!=null || discard))))return;
            if(loop.LastScan?.Decision is not {Kind:DecisionKind.Combat,Context:CombatContext ctx} d ||
               ctx.State!=battle || !LocalDecision(d,me) || scannedPosition!=live)return;
            int row=SuggestedRow(loop,d);
            if((uint)row>=(uint)d.Actions.Count)return;
            var a=d.Actions[row];
            if(a.Seat!=d.ActingSeat)return;
            source="Advisor";
            if(a.Verb==Verb.PlayCard && a.Source.Object is CardModel model)card=model;
            else if(a.Verb==Verb.UsePotion && a.Source.Object==me && (uint)a.Source.Index<(uint)me.PotionSlots.Count){
                potion=me.PotionSlots[a.Source.Index];
                if(potion==null)return;
            }else if(a.Verb!=Verb.EndTurn)return;
            target=a.Target.IsNone?a.Payload as Creature:a.Target.Creature;
        }
        var what=card?.Id.Entry??potion?.Id.Entry??"end";
        var key=$"{live}/{source}/{card?.GetHashCode()}/{potion?.GetHashCode()}/{target?.CombatId}";
        if(!Due(key,now,card==null && potion==null?auto.CombatEndTurnMs:auto.CombatCardMs))return;
        coopPlan=null;
        if(!SubmitCoopAction(me,card,potion,target))return;
        Console.WriteLine($"[AdvisorLink] Co-op {source} / seat={me.NetId} turn={me.PlayerCombatState?.TurnNumber} action={what}");
        scannedPosition=null;
        coopAnswer=null;
        loop.RequestImmediateScan();
    }
}
