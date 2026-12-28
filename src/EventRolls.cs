using System;
using System.Collections.Generic;
using System.Linq;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Models.Modifiers;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Odds;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;
namespace AdvisorLink;

static partial class EventForecast {
    // Unlike RunState.CreateCard, this never registers a card in the run.
    // Cloning a live deck card happens inside SpireAdvisor.PreviewCloneGuard.
    static CardModel Display(CardModel source,Player owner,int upgrade=0){
        if(source==null)return null;
        var card=source.IsMutable?(CardModel)source.MutableClone():source.ToMutable();
        if(card.Owner==null)card.Owner=owner;
        if(upgrade>0&&card.IsUpgradable){
#if STABLE
            card.UpgradeInternal();
            card.FinalizeUpgradeInternal();
        }else if(upgrade<0 && card.IsUpgraded)card.DowngradeInternal();
#else
            card.UpgradeInternal(true);
            card.FinalizeUpgradeInternal();
        }else if(upgrade<0 && card.IsUpgraded)card.DowngradeInternal(1);
#endif
        return card;
    }

    // Use only vanilla, pure pool modifiers and newly created options. Running
    // all reward hooks here could affect other mods or trigger a real reward.
    static CardCreationOptions PreviewPool(Player owner,CardCreationOptions input){
        var options=new CardCreationOptions(input.CardPools,input.Source,input.RarityOdds,input.CardPoolFilter).WithFlags(input.Flags);
        if(options.Flags.HasFlag(CardCreationFlags.NoCardPoolModifications))return options;
        foreach(var listener in owner.RunState.IterateHookListeners(null))
            if(listener is DingyRug or PrismaticGem or CharacterCards or BigGameHunter)
                options=listener.ModifyCardRewardCreationOptions(owner,options);
        return options;
    }

#if STABLE
    // Stable uses player Rewards for rarity, card and upgrade rolls, and the
    // run's Niche for WingCharm. Share both copies across packs for one choice.
    static List<CardModel> RollCards(Player owner,int count,CardCreationOptions options,Rng rng,Rng niche,int priorPacks){
        if(rng==null || ReferenceEquals(rng,owner.PlayerRng.Rewards) ||
           niche==null || ReferenceEquals(niche,owner.RunState.Rng.Niche))throw new ArgumentException("Expected copied card RNGs");
        var setup=PreviewPool(owner,options);
        // CardFactory.FilterForPlayerCount in v0.111.1.
        var excluded=owner.RunState.Players.Count>1?CardMultiplayerConstraint.SingleplayerOnly:CardMultiplayerConstraint.MultiplayerOnly;
        var pool=setup.GetPossibleCards(owner).Distinct().Where(c=>c.MultiplayerConstraint!=excluded).ToList();
#else
    // The caller owns the detached stream so a multi-pack reward can advance
    // it across packs. Rarity odds must also be detached from the player.
    static List<CardModel> RollCards(Player owner,int count,CardCreationOptions options,Rng rng,int priorPacks=0){
        if(rng==null || ReferenceEquals(rng,owner.PlayerRng.Rewards) ||
           ReferenceEquals(rng,owner.PlayerRng.NonCombatGeneration))throw new ArgumentException("Expected a copied card RNG");
        var setup=PreviewPool(owner,options);
        var pool=setup.GetPossibleCards(owner).Distinct().Where(c=>c.IsAllowedInRun(owner.RunState)).ToList();
#endif
        var odds=new CardRarityOdds(owner.PlayerOdds.CardRarity.CurrentValue,rng);
        var result=new List<CardModel>();
        bool adjust=setup.Flags.HasFlag(CardCreationFlags.ForceRarityOddsChange) ||
            (setup.Source==CardCreationSource.Encounter && setup.RarityOdds is
                CardRarityOddsType.RegularEncounter or CardRarityOddsType.EliteEncounter or CardRarityOddsType.BossEncounter);
        for(int i=0;i<count;i++){
            IEnumerable<CardModel> choices;
            if(setup.RarityOdds==CardRarityOddsType.Uniform)
                choices=pool.Where(c=>c.Rarity is not (CardRarity.Basic or CardRarity.Ancient));
            else{
#if STABLE
                var rarity=adjust?odds.Roll(setup.RarityOdds):odds.RollWithBaseOdds(setup.RarityOdds);
#else
                var rarity=adjust?odds.Roll(setup.RarityOdds,rng):odds.RollWithBaseOdds(setup.RarityOdds,rng);
#endif
                var start=rarity;
                while(!pool.Any(c=>c.Rarity==rarity)){
                    rarity=rarity.GetNextHighestRarityWithWrapping();
                    if(rarity==start||rarity==CardRarity.None)return new();
                }
                choices=pool.Where(c=>c.Rarity==rarity);
            }
            var selected=rng.NextItem(choices);
            if(selected==null)return new();
            pool.Remove(selected);
            var card=Display(selected,owner);
            if(!options.Flags.HasFlag(CardCreationFlags.NoUpgradeRoll)){
#if STABLE
                // v0.111.1 rolls even for non-upgradable and rare cards.
#else
                // v0.115.0 rolls even for non-upgradable and rare cards.
#endif
                decimal roll=(decimal)rng.NextFloat(1f);
                decimal rate=card.Rarity==CardRarity.Rare?0m:
                    owner.RunState.CurrentActIndex*(owner.RunState.AscensionLevel>=7?0.125m:0.25m);
                if(roll<=rate&&card.IsUpgradable){
#if STABLE
                    card.UpgradeInternal();
#else
                    card.UpgradeInternal(true);
#endif
                    card.FinalizeUpgradeInternal();
                }
            }
            result.Add(card);
        }
        if(!options.Flags.HasFlag(CardCreationFlags.NoModifyHooks))
#if STABLE
            ApplyCardEffects(owner,options,result,niche,priorPacks);
#else
            ApplyCardEffects(owner,options,result,rng,priorPacks);
#endif
        return result;
    }

    // Only edit detached cards. Calling the actual reward hooks would clone
    // cards into the run, draw from the player RNG and charge limited relics.
#if STABLE
    static void ApplyCardEffects(Player owner,CardCreationOptions options,List<CardModel> cards,Rng niche,int priorPacks){
#else
    static void ApplyCardEffects(Player owner,CardCreationOptions options,List<CardModel> cards,Rng rng,int priorPacks){
#endif
        bool reward=options.Flags.HasFlag(CardCreationFlags.IsCardReward);
        void Upgrade(CardType? type){
            foreach(var card in cards){
                if(!card.IsUpgradable || (type.HasValue && card.Type!=type.Value))continue;
#if STABLE
                card.UpgradeInternal();
#else
                card.UpgradeInternal(true);
#endif
                card.FinalizeUpgradeInternal();
            }
        }
        void ApplyAll(EnchantmentModel effect,int amount){
            foreach(var card in cards)
                if(effect.CanEnchant(card))card.EnchantInternal(effect.ToMutable(),amount);
        }
        foreach(var listener in owner.RunState.IterateHookListeners(null)){
            if(listener is not RelicModel relic || relic.Owner!=owner)continue;
            switch(relic){
                case WingCharm:
                    var swift=ModelDb.Enchantment<Swift>();
                    var eligible=cards.Where(c=>swift.CanEnchant(c)).ToList();
                    if(eligible.Count!=0)
#if STABLE
                        niche.NextItem(eligible).EnchantInternal(swift.ToMutable(),relic.DynamicVars["SwiftAmount"].IntValue);
#else
                        rng.NextItem(eligible).EnchantInternal(swift.ToMutable(),relic.DynamicVars["SwiftAmount"].IntValue);
#endif
                    break;
                case FresnelLens:
                    ApplyAll(ModelDb.Enchantment<Nimble>(),relic.DynamicVars["NimbleAmount"].IntValue);
                    break;
                case Glitter:
                    ApplyAll(ModelDb.Enchantment<Glam>(),1);
                    break;
                case SilkenTress when reward && priorPacks==0 && typeof(SilkenTress).GetField("_isUsed",EventFields)?.GetValue(relic) is false:
                    ApplyAll(ModelDb.Enchantment<Glam>(),1);
                    break;
                case SilverCrucible crucible when reward && crucible.TimesUsed+priorPacks<relic.DynamicVars.Cards.IntValue:
                    Upgrade(null);
                    break;
                case FrozenEgg or ToxicEgg or MoltenEgg when !options.Flags.HasFlag(CardCreationFlags.NoHookUpgrades):
                    Upgrade(relic is FrozenEgg?CardType.Power:relic is MoltenEgg?CardType.Attack:CardType.Skill);
                    break;
            }
        }
    }
}
