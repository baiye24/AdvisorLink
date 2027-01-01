using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Models;
using X=XiaoSpireHint;

namespace AdvisorLink;

public static partial class Bridge {
    // Ink 0.1.46 gates both AskPick and the next play on Pilot._next.
    // Treat the mandatory return as part of the play. Keep Pilot.Paused
    // after resolution, including the normal gap before the next action.
    static readonly FieldInfo pilotDeadline=typeof(X.Pilot).GetField("_next",BindingFlags.Static|BindingFlags.NonPublic);

    static void ContinueHologram(string context,int min,int max,IReadOnlyList<CardModel> options){
        if(context!="FromCombatPile" || min!=1 || max!=1 || options==null || options.Count==0 ||
           !X.Pilot.On || X.Pilot.CanActNow || X.Pilot.LastPlayedKey!="HOLOGRAM" ||
           !InkEnabled || board==null || self?.PlayerCombatState==null || !Solo() ||
           CombatManager.Instance?.History is not {} history)return;
        var play=history.CardPlaysStarted.LastOrDefault(e=>e.HappenedThisTurn(board)&&e.CardPlay.Player==self);
        if(play?.CardPlay?.Card?.Id.Entry!="HOLOGRAM")return;
        var pile=self.PlayerCombatState.DiscardPile.Cards;
        if(options.All(card=>pile.Contains(card)))ReleaseHologramDelay();
    }

    static void ReleaseHologramDelay(){
        if(pilotDeadline?.FieldType==typeof(DateTime))
            pilotDeadline.SetValue(null,DateTime.MinValue);
    }
}
