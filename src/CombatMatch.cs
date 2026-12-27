#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using SpireHost.Driver;
using SpireHost.Driver.Combat;

namespace AdvisorLink;

public static partial class Bridge
{
    static object? CombatPlanValue(object? item, string name) =>
        item?.GetType().GetProperty(name)?.GetValue(item);

    // Read the current hand on the game thread. Legal actions omit unplayable
    // copies, so neither their order nor the localized card title identifies a card.
    static int PlannedHandIndex(IReadOnlyList<CardModel> hand, object step)
    {
        if (CombatPlanValue(step, "CardId") is not string id || id.Length == 0 ||
            CombatPlanValue(step, "CardOccurrence") is not int occurrence || occurrence < 0 ||
            CombatPlanValue(step, "CardStateKey") is not string key ||
            CombatPlanValue(step, "CardStateOccurrence") is not int stateOccurrence || stateOccurrence < 0)
            return -1;

        var support = step.GetType().Assembly.GetType("CombatSolver.HotKernel.HotImportSupport");
        var format = support?.GetMethod("FormatLiveChoiceCardKey", new[] { typeof(CardModel), typeof(CardModel) });
        int seen = 0, sameState = 0;
        for (int i = 0; i < hand.Count; i++)
        {
            CardModel card = hand[i];
            if (card.Id.Entry != id) continue;
            int copy = seen++;
            if (key.Length != 0)
            {
                if (format?.Invoke(null, new object?[] { card, null }) is not string liveKey || liveKey != key)
                    continue;
                if (sameState++ != stateOccurrence) continue;
            }
            if (copy != occurrence) continue;
            if (CombatPlanValue(step, "CardUpgradeLevel") is not int level || level != card.CurrentUpgradeLevel ||
                CombatPlanValue(step, "CardEnchantmentId") is not string enchantment ||
                enchantment != (card.Enchantment?.Id.Entry ?? ""))
                return -1;
            return i;
        }
        return -1;
    }

    // Only the next action is valid for this decision. Choice screens and
    // subsequent actions must go through a new scan.
    static int MatchCombat(Decision d, object result)
    {
        if (d is not { Kind: DecisionKind.Combat, Sealed: true, Context: CombatContext context } ||
            d.Episode?.Run is not { } run || !ReferenceEquals(run, RunManager.Instance?.DebugOnlyGetState()) ||
            !TryLocate(run, out int seat) || seat != d.ActingSeat || seat >= context.Seats.Count)
            return -1;
        var me = run.Players[seat];
        var cm = CombatManager.Instance;
        if (!ReferenceEquals(context.Seats[seat].Player, me) ||
            CombatReadiness.Engine(cm, RunManager.Instance, out var state) != NotReady.Ready ||
            state == null || !ReferenceEquals(context.State, state) ||
            CombatReadiness.Seat(cm, RunManager.Instance, me, true) != NotReady.Ready ||
            me.PlayerCombatState is not { } combat ||
            CombatPlanValue(result, "StartTurnNumber") is not int turn || combat.TurnNumber != turn ||
            CombatPlanValue(CombatPlanValue(result, "BestNode"), "Actions") is not IEnumerable steps)
            return -1;

        object? step = null;
        foreach (object candidate in steps)
        {
            if (CombatPlanValue(candidate, "Turn") is not int t || t > turn) return -1;
            if (t < turn) continue; // Cached continuations may retain earlier turns.
            step = candidate;
            break;
        }
        if (step == null || CombatPlanValue(step, "TargetIndex") is not int enemyIndex) return -1;
        object? enemyId = CombatPlanValue(step, "TargetCombatId");
        Creature? target = null;
        if (enemyIndex >= 0)
        {
            // Solver indices start at the first enemy. Advisor indices include allies.
            if (enemyId is not uint id || enemyIndex >= state.Enemies.Count ||
                state.Enemies[enemyIndex].CombatId != id) return -1;
            target = state.Enemies[enemyIndex];
        }
        else if (enemyIndex != -1 || enemyId != null) return -1;

        Verb verb;
        GameRef source;
        switch (CombatPlanValue(step, "Kind")?.ToString())
        {
            case "PlayCard":
                var hand = combat.Hand.Cards;
                int index = PlannedHandIndex(hand, step);
                if (index < 0) return -1;
                verb = Verb.PlayCard;
                source = GameRef.OfCard(hand[index], index);
                break;
            case "UsePotion":
                if (CombatPlanValue(step, "PotionSlot") is not int slot || (uint)slot >= (uint)me.PotionSlots.Count ||
                    me.PotionSlots[slot] is not { } potion ||
                    CombatPlanValue(step, "PotionId") is not string potionId || potion.Id.Entry != potionId)
                    return -1;
                // The solver only encodes enemy targets. Self-use is explicit in the advisor.
                if (target == null && potion.TargetType is TargetType.Self or TargetType.AnyPlayer)
                    target = me.Creature;
                verb = Verb.UsePotion;
                source = GameRef.OfPotionSlot(me, slot);
                break;
            case "EndTurn":
                if (target != null || (combat.Energy > 0 &&
                    d.Actions.Exists(a => a.Seat == seat && a.Verb == Verb.PlayCard))) return -1;
                verb = Verb.EndTurn;
                source = GameRef.None;
                break;
            default:
                return -1;
        }

        int match = -1;
        for (int i = 0; i < d.Actions.Count; i++)
        {
            var a = d.Actions[i];
            if (a.Seat != seat || a.Verb != verb || a.Source.Kind != source.Kind ||
                a.Source.Index != source.Index || !ReferenceEquals(a.Source.Object, source.Object) ||
                a.Target.Kind != (target == null ? RefKind.None : RefKind.Creature) ||
                !ReferenceEquals(a.Target.Object, target)) continue;
            if (match >= 0) return -1;
            match = i;
        }
        return match;
    }
}
