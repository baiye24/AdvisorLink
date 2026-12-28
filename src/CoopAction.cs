using System;
using System.Linq;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Actions;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace AdvisorLink;

public static partial class Bridge {
    // Hosts enqueue synchronously. Clients can see an empty queue until the
    // host echoes the request, and the echo is a new GameAction instance.
    sealed class CoopRequest(Player player, CombatState fight, ActionQueueSet queue,
                             Func<GameAction,bool> matches, string kind) {
        public readonly Player Player=player;
        public readonly CombatState Fight=fight;
        public readonly ActionQueueSet Queue=queue;
        public readonly string Kind=kind;
        public readonly long SentAt=Environment.TickCount64;
        public readonly int Turn=player.PlayerCombatState.TurnNumber;
        public GameAction Accepted;
        public bool TimedOut;

        public void Enqueued(GameAction action){
            if(pendingCoop!=this || Accepted!=null || action.OwnerId!=Player.NetId ||
               Player.PlayerCombatState?.TurnNumber!=Turn || !matches(action))return;
            Accepted=action;
            Queue.ActionEnqueued-=Enqueued;
        }
    }

    static CoopRequest pendingCoop;

    static void ResetCoopAction(){
        var request=pendingCoop;
        pendingCoop=null;
        if(request!=null && request.Accepted==null)request.Queue.ActionEnqueued-=request.Enqueued;
    }

    static bool WaitingForCoopAction(Player me,CombatState state){
        var request=pendingCoop;
        if(request==null)return false;
        var cm=CombatManager.Instance;
        if(state==null || state!=request.Fight || cm==null || !cm.IsInProgress ||
           cm.IsOverOrEnding || cm.DebugOnlyGetState()!=state){
            ResetCoopAction();
            return false;
        }
        if(request.Player!=me || RunManager.Instance?.ActionQueueSet!=request.Queue){
            ResetCoopAction();
            Console.WriteLine("[AdvisorLink] Co-op player or queue changed. Stopping auto-play.");
            StopAuto();
            return true;
        }
        var action=request.Accepted;
        if(action==null){
            // A timeout is not a rejection. Keep the request latched until a
            // late echo or combat teardown, even across a toggle off and on.
            if(Environment.TickCount64-request.SentAt>=15000){
                if(!request.TimedOut)
                    Console.WriteLine($"[AdvisorLink] Co-op {request.Kind} turn {request.Turn}: no host confirmation after 15 s. Stopping auto-play without retry.");
                request.TimedOut=true;
                StopAuto();
            }
            return true;
        }
        // A card may pause for a player choice and later resume with a new
        // queue ID. Follow the actual action, without timing out that choice.
        if(action.State is not (GameActionState.Finished or GameActionState.Canceled))return true;
        ResetCoopAction();
        if(action.State==GameActionState.Finished && action.Exception==null)return false;
        Console.WriteLine($"[AdvisorLink] Co-op {request.Kind} turn {request.Turn}: action cancelled or failed. Stopping auto-play. {action.Exception}");
        StopAuto();
        return true;
    }

    static bool SubmitCoopAction(Player me,CardModel card,PotionModel potion,Creature target){
        if(pendingCoop!=null || me?.PlayerCombatState==null || !LocalContext.IsMe(me) ||
           (card!=null && potion!=null))return false;
        var rm=RunManager.Instance;
        var cm=CombatManager.Instance;
        var net=rm?.NetService;
        if(net==null || !net.IsConnected || net.Type is not (NetGameType.Host or NetGameType.Client) ||
           net.NetId!=me.NetId || !rm.IsInProgress || rm.IsPaused || rm.IsCleaningUp ||
           cm==null || !cm.IsInProgress || cm.IsPaused || cm.IsOverOrEnding || cm.IsEnemyTurnStarted ||
           cm.EndingPlayerTurnPhaseOne || cm.EndingPlayerTurnPhaseTwo || cm.PlayerActionsDisabled ||
           !cm.IsPartOfPlayerTurn(me) || cm.IsPlayerReadyToEndTurn(me) || cm.IsExecutingCardOrPotionEffect(me) ||
           !me.Creature.IsAlive || me.PlayerCombatState.Phase!=PlayerTurnPhase.Play)return false;
        var state=cm.DebugOnlyGetState();
        var queue=rm.ActionQueueSet;
        var sync=rm.ActionQueueSynchronizer;
        if(state==null || state.Players.Count<2 || !state.Players.Contains(me) || me.Creature.CombatState!=state ||
           sync?.CombatState!=ActionSynchronizerCombatState.PlayPhase || queue==null || !queue.IsEmpty ||
           queue.ActionQueueIsPaused(me.NetId) || rm.ActionExecutor is not {IsRunning:false,IsPaused:false,CurrentlyRunningAction:null})return false;

        Func<GameAction,bool> matches;
        string kind;
        int turn=me.PlayerCombatState.TurnNumber;
        uint? targetId=target?.CombatId;
        if(card!=null){
            if(card.Owner!=me || card.HasBeenRemovedFromState || !me.PlayerCombatState.Hand.Cards.Contains(card) ||
               card.TargetType is TargetType.AnyAlly or TargetType.AnyPlayer || !card.CanPlayTargeting(target))return false;
            var netCard=NetCombatCard.FromModel(card);
            var modelId=card.Id;
            matches=a=>a is PlayCardAction p && p.Player==me && p.NetCombatCard==netCard &&
                p.CardModelId==modelId && p.TargetId==targetId;
            kind="play";
        }else if(potion!=null){
            if(!me.CanUseOrRemovePotions || potion.IsQueued || potion.HasBeenRemovedFromState ||
               potion.Owner!=me || potion.Usage is not (PotionUsage.CombatOnly or PotionUsage.AnyTime) ||
               !potion.PassesCustomUsabilityCheck || potion.TargetType==TargetType.AnyAlly)return false;
#if !STABLE
            if(rm.IsPotionUseLocked)return false;
#endif
            int slot=me.GetPotionSlotIndex(potion);
            if(slot<0 || !ReferenceEquals(me.PotionSlots[slot],potion))return false;
            // PotionModel.EnqueueManualUse substitutes the owner for a null
            // self-target. Match the target the game actually sends.
            if(target==null && potion.IsValidTarget(me.Creature))target=me.Creature;
            if(!potion.IsValidTarget(target))return false;
            targetId=target?.CombatId;
            matches=a=>a is UsePotionAction p && p.Player==me && p.WasEnqueuedInCombat &&
                p.PotionIndex==(uint)slot && p.TargetId==targetId;
            kind="potion";
        }else{
            if(target!=null)return false;
            matches=a=>a is EndPlayerTurnAction end && end.ToNetAction() is NetEndPlayerTurnAction msg && msg.turnNumber==turn;
            kind="end";
        }
        if(target!=null && (!targetId.HasValue || state.GetCreature(targetId)!=target || !target.IsAlive ||
           (target!=me.Creature && (!target.IsHittable || !state.Enemies.Contains(target)))))return false;

        var request=new CoopRequest(me,state,queue,matches,kind);
        pendingCoop=request;
        queue.ActionEnqueued+=request.Enqueued;
        try{
            if(card!=null){
                if(card.TryManualPlay(target))return true;
                ResetCoopAction();
                return false;
            }
            if(potion!=null)potion.EnqueueManualUse(target);
            else sync.RequestEnqueue(new EndPlayerTurnAction(me,turn));
            return true;
        }catch(Exception e){
            // The request may already have reached the host.
            Console.WriteLine($"[AdvisorLink] Co-op {kind} turn {turn}: submission failed. Stopping auto-play without retry. {e}");
            StopAuto();
            return false;
        }
    }
}
