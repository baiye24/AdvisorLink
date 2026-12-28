using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;
using SpireHost.Driver;

namespace AdvisorLink;

static partial class EventForecast {
    const BindingFlags EventFields=BindingFlags.Instance|BindingFlags.NonPublic;
    const CardCreationFlags FixedOffer=CardCreationFlags.NoRarityModification|CardCreationFlags.NoCardPoolModifications;

    // Each option gets a fresh RNG. Several rewards within one option instead
    // draw in order from the same copy of the player's rewards stream.
    static void PredictCards(EventModel ev,EventOptionInfo dst){
        var p=ev.Owner;
        var key=dst.TextKey;
        var pool=p.Character.CardPool;
#if STABLE
        Rng rewards=null,niche=null;
#else
        Rng rewards=null;
#endif
        int packs=0;
        void Pack(int count,CardCreationOptions setup,bool upgrade=false){
            rewards??=Copy(p.PlayerRng.Rewards);
#if STABLE
            niche??=Copy(p.RunState.Rng.Niche);
            foreach(var c in RollCards(p,count,setup,rewards,niche,packs))
#else
            foreach(var c in RollCards(p,count,setup,rewards,packs))
#endif
                Card(dst,upgrade?Display(c,p,1):c,p);
            if(setup.Flags.HasFlag(CardCreationFlags.IsCardReward))packs++;
        }
        void RandomChange(bool upgrade){
            var choices=p.Deck.Cards.Where(c=>upgrade?c.IsUpgradable:c.IsUpgraded).ToList();
            if(choices.Count>0)Card(dst,Display(Copy(ev.Rng).NextItem(choices),p,upgrade?1:-1),p);
        }
        switch(key){
            case "BRAIN_LEECH.pages.INITIAL.options.SHARE_KNOWLEDGE":
                Pack(ev.DynamicVars["FromCardChoiceCount"].IntValue,CardCreationOptions.ForNonCombatWithDefaultOdds([pool]));
                break;
            case "BRAIN_LEECH.pages.INITIAL.options.RIP":
                Pack(3,CardCreationOptions.ForNonCombatWithDefaultOdds([ModelDb.CardPool<ColorlessCardPool>()]).WithFlags(FixedOffer|CardCreationFlags.IsCardReward));
                break;
            case "INFESTED_AUTOMATON.pages.INITIAL.options.STUDY":
                Pack(1,CardCreationOptions.ForNonCombatWithDefaultOdds([pool],c=>c.Type==CardType.Power));
                break;
            case "INFESTED_AUTOMATON.pages.INITIAL.options.TOUCH_CORE":
                Pack(1,CardCreationOptions.ForNonCombatWithDefaultOdds([pool],c=>c.EnergyCost is {Canonical:0,CostsX:false})
                    .WithFlags(CardCreationFlags.NoCardPoolModifications));
                break;
            case "ROOM_FULL_OF_CHEESE.pages.INITIAL.options.GORGE":
                Pack(8,CardCreationOptions.ForNonCombatWithUniformOdds([pool],c=>c.Rarity==CardRarity.Common)
                    .WithFlags(CardCreationFlags.NoRarityModification));
                break;
#if !STABLE
            case "WATERFALL_OF_OBVIOUS_SECRETS.pages.ENTER.options.NEGOTIATE":
                Pack(1,CardCreationOptions.ForNonCombatWithUniformOdds([pool],c=>c.Rarity==CardRarity.Rare));
                break;
#endif
            case "ENDLESS_CONVEYOR.pages.ALL.options.FRIED_EEL":
                Pack(1,CardCreationOptions.ForNonCombatWithDefaultOdds([ModelDb.CardPool<ColorlessCardPool>()]));
                break;
            case "TRIAL.pages.NONDESCRIPT.options.GUILTY":
                for(int i=0;i<2;i++)Pack(3,CardCreationOptions.ForNonCombatWithDefaultOdds([pool]).WithFlags(CardCreationFlags.IsCardReward));
                break;
            case "THE_FUTURE_OF_POTIONS.pages.INITIAL.options.POTION" when ev is TheFutureOfPotions trade:{
                // The property lazily draws RNG. Only use the populated table.
                var map=typeof(TheFutureOfPotions).GetField("_cardTypes",EventFields)?.GetValue(trade)
                    as Dictionary<PotionModel,CardType>;
                var potion=p.Potions.ElementAtOrDefault(dst.Index);
                if(potion==null||map==null||!map.TryGetValue(potion,out var type))break;
                var rarity=(CardRarity)typeof(TheFutureOfPotions).GetMethod("GetCardRarity",EventFields).Invoke(trade,new object[]{potion});
                Pack(3,CardCreationOptions.ForNonCombatWithUniformOdds([pool],c=>c.Type==type && c.Rarity==rarity)
                    .WithFlags(FixedOffer|CardCreationFlags.IsCardReward),true);
#if !STABLE
                break;
            }
            case "MUSEUM_OF_TORTURE.pages.DISPLAY.options.TAKE":{
                var curses=ModelDb.CardPool<CurseCardPool>().GetUnlockedCards(p.UnlockState,p.RunState.CardMultiplayerConstraint)
                    .Where(c=>c.CanBeGeneratedByModifiers).OrderBy(c=>c.Id).ToList();
                if(curses.Count>0)Card(dst,Copy(p.PlayerRng.NonCombatGeneration).NextItem(curses),p);
#endif
                break;
            }
            case "ENDLESS_CONVEYOR.pages.INITIAL.options.OBSERVE_CHEF":
            case "ENDLESS_CONVEYOR.pages.ALL.options.SPICY_SNAPPY":
                RandomChange(true);
                break;
            case "WELCOME_TO_WONGOS.pages.INITIAL.options.LEAVE":
                RandomChange(false);
                break;
            case "BATTLEWORN_DUMMY.pages.INITIAL.options.SETTING_2":{
                // The prize is awarded only if the player beats the timer.
                var choices=p.Deck.Cards.Where(c=>c.IsUpgradable).ToList();
                choices.StableShuffle(Copy(ev.Rng));
                foreach(var c in choices.Take(2))Card(dst,Display(c,p,1),p);
                break;
            }
            case "REFLECTIONS.pages.INITIAL.options.TOUCH_A_MIRROR":
                MirrorOutcomes(p,Copy(ev.Rng),dst);
                break;
            case "AROMA_OF_CHAOS.pages.INITIAL.options.LET_GO":
            case "MORPHIC_GROVE.pages.INITIAL.options.GROUP":
            case "SYMBIOTE.pages.INITIAL.options.KILL_WITH_FIRE":
            case "WHISPERING_HOLLOW.pages.INITIAL.options.HUG":
            case "ENDLESS_CONVEYOR.pages.ALL.options.JELLY_LIVER":
            case "TRIAL.pages.NONDESCRIPT.options.INNOCENT":
                TransformChoices(ev,dst);
                break;
            default:
                if(ev is ColorfulPhilosophers && key.StartsWith("COLORFUL_PHILOSOPHERS.pages.INITIAL.options.",StringComparison.Ordinal)){
                    var other=p.UnlockState.CharacterCardPools.FirstOrDefault(candidate=>
                        key.EndsWith("."+candidate.EnergyColorName.ToUpperInvariant(),StringComparison.Ordinal));
                    if(other==null)break;
                    foreach(var rarity in new[]{CardRarity.Common,CardRarity.Uncommon,CardRarity.Rare}){
                        var setup=new CardCreationOptions([other],CardCreationSource.Other,CardRarityOddsType.Uniform,c=>c.Rarity==rarity);
                        Pack(ev.DynamicVars.Cards.IntValue,setup.WithFlags(FixedOffer|CardCreationFlags.IsCardReward));
                    }
                }else if(ev is TabletOfTruth && (key.EndsWith(".DECIPHER_1",StringComparison.Ordinal)||key.EndsWith(".DECIPHER",StringComparison.Ordinal))){
                    if(typeof(TabletOfTruth).GetField("_decipherCount",EventFields)?.GetValue(ev) is not int n)break;
                    if(n==4){
                        foreach(var c in p.Deck.Cards.Where(c=>c.IsUpgradable))Card(dst,Display(c,p,1),p);
                    }else RandomChange(true);
                }else if(ev is HungryForMushrooms && dst.Relic is FragrantMushroom mushroom){
                    var choices=p.Deck.Cards.Where(c=>c.IsUpgradable).ToList();
#if STABLE
                    choices.StableShuffle(Copy(p.RunState.Rng.Niche));
#else
                    choices.StableShuffle(Copy(p.PlayerRng.NonCombatGeneration));
#endif
                    foreach(var c in choices.Take(mushroom.DynamicVars.Cards.IntValue))Card(dst,Display(c,p,1),p);
                }else if(ev is SlipperyBridge bridge && key.Contains(".options.HOLD_ON_",StringComparison.Ordinal)){
                    NextBridgeLoss(bridge,dst);
                }else if(ev is TinkerTime && key.StartsWith("TINKER_TIME.pages.CHOOSE_CARD_TYPE.options.",StringComparison.Ordinal)){
                    TinkerChoices(ev,dst);
                }
                break;
        }
    }

    static void MirrorOutcomes(Player p,Rng rng,EventOptionInfo dst){
        // A downgraded card re-enters the upgrade pool in its original slot.
        var cards=p.Deck.Cards.ToArray();
        var changed=new HashSet<int>();
        var candidates=Enumerable.Range(0,cards.Length).Where(i=>cards[i].IsUpgraded).ToList();
        void Roll(int count,int change){
            for(int step=0;step<count&&candidates.Count>0;step++){
                int index=rng.NextItem(candidates);
                candidates.Remove(index);
                cards[index]=Display(cards[index],p,change);
                changed.Add(index);
            }
        }
        Roll(2,-1);
        candidates=Enumerable.Range(0,cards.Length).Where(i=>cards[i].IsUpgradable).ToList();
        Roll(4,1);
        foreach(int i in changed.OrderBy(x=>x))Card(dst,cards[i],p);
    }

    static void NextBridgeLoss(SlipperyBridge ev,EventOptionInfo dst){
        var type=typeof(SlipperyBridge);
        if(type.GetField("_randomCardToLose",EventFields)?.GetValue(ev) is not CardModel current)return;
        var skipped=type.GetField("_skippedRemovals",EventFields)?.GetValue(ev) as HashSet<CardModel>;
        var deck=ev.Owner.Deck.Cards;
        var eligible=deck.Where(c=>c.GetType()!=current.GetType() && c.IsRemovable && skipped?.Contains(c)!=true).ToList();
        if(eligible.Count==0)eligible=deck.Where(c=>c.IsRemovable).ToList();
        if(eligible.Count>0)Card(dst,Display(Copy(ev.Rng).NextItem(eligible),ev.Owner),ev.Owner);
    }

    static void TransformChoices(EventModel ev,EventOptionInfo dst){
        // Each possible first target has its own excluded card and pool. These
        // are alternatives, not later draws after an as-yet unchosen target.
        var p=ev.Owner;
        var seen=new HashSet<ModelId>();
        foreach(var target in p.Deck.Cards.Where(c=>c.IsTransformable).DistinctBy(c=>c.Id)){
            var pool=CardFactory.GetDefaultTransformationOptions(Display(target,p),false);
            var result=Copy(ev.Rng).NextItem(pool);
            if(result!=null && seen.Add(result.Id))Card(dst,result,p);
        }
    }

    static void TinkerChoices(EventModel ev,EventOptionInfo dst){
        var type=dst.TextKey.Split('.').Last() switch{
            "ATTACK"=>CardType.Attack,"SKILL"=>CardType.Skill,"POWER"=>CardType.Power,_=>CardType.None
        };
        if(type==CardType.None)return;
        var riders=type switch{
            CardType.Attack=>new[]{TinkerTime.RiderEffect.Sapping,TinkerTime.RiderEffect.Violence,TinkerTime.RiderEffect.Choking},
            CardType.Skill=>new[]{TinkerTime.RiderEffect.Energized,TinkerTime.RiderEffect.Wisdom,TinkerTime.RiderEffect.Chaos},
            _=>new[]{TinkerTime.RiderEffect.Expertise,TinkerTime.RiderEffect.Curious,TinkerTime.RiderEffect.Improvement}
        };
        foreach(var rider in riders.TakeRandom(2,Copy(ev.Rng))){
            var card=(MadScience)Display(ModelDb.Card<MadScience>(),ev.Owner);
            card.TinkerTimeType=type;
            card.TinkerTimeRider=rider;
            // All variants have the same card ID but different observation fields.
            dst.Cards.Add(card);
        }
    }
}
