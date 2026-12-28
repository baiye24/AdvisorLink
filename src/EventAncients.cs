using System;
using System.Collections.Generic;
using System.Linq;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;
using SpireHost.Driver;

namespace AdvisorLink;

static partial class EventForecast {
    // Keep the option's primary relic intact. Additional items describe what
    // this player would see after taking it, including offers they can skip.
    static void PredictAncient(EventModel ev,EventOptionInfo dst){
        var owner=ev.Owner;
        var relic=dst.Relic;
        switch(relic){
            case ToyBox:
            case LargeCapsule:
            case SmallCapsule:
                int pulls=relic is SmallCapsule?1:relic.DynamicVars["Relics"].IntValue;
                RollRelics(owner,Copy(owner.PlayerRng.Rewards),dst,pulls);
                if(relic is LargeCapsule){
                    var basics=owner.Character.CardPool.AllCards.Where(c=>c.Rarity==CardRarity.Basic);
                    foreach(var tag in new[]{CardTag.Strike,CardTag.Defend})
                        Card(dst,basics.FirstOrDefault(c=>c.Tags.Contains(tag)),owner);
                }
                break;
            case CallingBell:
                FixedRelics(owner,dst,RelicRarity.Common,RelicRarity.Uncommon,RelicRarity.Rare);
                break;
            case WarPaint:
            case Whetstone:
            case SandCastle:
            case FragrantMushroom:
                var candidates=owner.Deck.Cards.Where(c=>c!=null && c.IsUpgradable &&
                    (relic is not WarPaint || c.Type==CardType.Skill) &&
                    (relic is not Whetstone || c.Type==CardType.Attack)).ToList();
#if STABLE
                candidates.StableShuffle(Copy(owner.RunState.Rng.Niche));
#else
                candidates.StableShuffle(Copy(owner.PlayerRng.NonCombatGeneration));
#endif
                foreach(var c in candidates.Take(relic.DynamicVars.Cards.IntValue))
                    Card(dst,Display(c,owner,1),owner);
                break;
            case BeautifulBracelet:
                var swift=ModelDb.Enchantment<Swift>();
                var eligible=owner.Deck.Cards.Where(c=>swift.CanEnchant(c)).ToList();
#if STABLE
                eligible.UnstableShuffle(Copy(owner.RunState.Rng.Niche));
#else
                eligible.UnstableShuffle(Copy(owner.PlayerRng.NonCombatGeneration));
#endif
                foreach(var source in eligible.Take(relic.DynamicVars.Cards.IntValue)){
                    var copy=Display(source,owner);
                    copy.EnchantInternal(swift.ToMutable(),relic.DynamicVars["Swift"].IntValue);
                    Card(dst,copy,owner);
                }
                break;
            case DistinguishedCape:
                var curses=ModelDb.CardPool<CurseCardPool>().GetUnlockedCards(owner.UnlockState,owner.RunState.CardMultiplayerConstraint)
                    .Where(c=>c.CanBeGeneratedByModifiers).OrderBy(c=>c.Id).ToList();
#if STABLE
                var curseStream=Copy(owner.RunState.Rng.Niche);
#else
                var curseStream=Copy(owner.PlayerRng.NonCombatGeneration);
#endif
                for(int i=0;i<relic.DynamicVars["Curses"].IntValue && curses.Count>0;i++){
                    var curse=curseStream.NextItem(curses);
                    curses.Remove(curse);
                    Card(dst,curse,owner);
                }
                break;
            case PandorasBox:
            case LeafyPoultice:
#if STABLE
                var transforms=Copy(relic is PandorasBox?owner.RunState.Rng.Niche:owner.PlayerRng.Transformations);
#else
                var transforms=Copy(owner.PlayerRng.Transformations);
#endif
                var deck=owner.Deck.Cards;
                IEnumerable<CardModel> originals=relic is PandorasBox
                    ?deck.Where(c=>c.IsBasicStrikeOrDefend && c.IsRemovable)
                    :new[]{CardTag.Strike,CardTag.Defend}.Select(t=>deck.FirstOrDefault(c=>c.Rarity==CardRarity.Basic && c.Tags.Contains(t)));
                foreach(var source in originals){
                    if(source==null)continue;
                    if(!source.IsTransformable)break;
                    var pool=CardFactory.GetDefaultTransformationOptions(source,false);
                    Card(dst,transforms.NextItem(pool),owner);
                }
                break;
            case PhialHolster:
            case AlchemicalCoffer:
                // These effects sample without replacement within the batch.
                var count=relic.DynamicVars[relic is PhialHolster?"Potions":"PotionSlots"].IntValue;
#if STABLE
                foreach(var potion in PotionFactory.CreateRandomPotionsOutOfCombat(owner,count,Copy(owner.RunState.Rng.CombatPotionGeneration)))
#else
                foreach(var potion in PotionFactory.CreateRandomPotionsOutOfCombat(owner,count,Copy(owner.PlayerRng.NonCombatGeneration)))
#endif
                    Model(dst,potion);
                break;
            case Cauldron:
                var potions=Copy(owner.PlayerRng.Rewards);
                for(int i=0;i<relic.DynamicVars["Potions"].IntValue;i++)Model(dst,RollPotion(owner,potions));
                break;
            case ScrollBoxes:
                AncientBundles(owner,dst,Copy(owner.PlayerRng.Rewards));
                break;
            case Kaleidoscope or SeaGlass or MassiveScroll or Orrery or ArcaneScroll or HeftyTablet or GlassEye or LostCoffer or LeadPaperweight:
                AncientCards(owner,dst,Copy(owner.PlayerRng.Rewards));
                break;
        }
    }

    static void AncientCards(Player owner,EventOptionInfo dst,Rng rng){
        var own=owner.Character.CardPool;
        var relic=dst.Relic;
#if STABLE
        var niche=Copy(owner.RunState.Rng.Niche);
        int packs=0;
        void Offer(int count,CardCreationOptions options){
            foreach(var c in RollCards(owner,count,options,rng,niche,packs))Card(dst,c,owner);
#else
        int packs=0;
        void Offer(int count,CardCreationOptions options){
            foreach(var c in RollCards(owner,count,options,rng,packs))Card(dst,c,owner);
#endif
            if(options.Flags.HasFlag(CardCreationFlags.IsCardReward))packs++;
        }
        CardCreationOptions Default(CardPoolModel pool)=>new(new[]{pool},CardCreationSource.Other,CardRarityOddsType.RegularEncounter);
        CardCreationOptions Uniform(CardPoolModel pool,CardRarity rarity)=>
            CardCreationOptions.ForNonCombatWithUniformOdds(new[]{pool},c=>c.Rarity==rarity);

        switch(relic){
            case Kaleidoscope:
#if STABLE
                // Color selection and WingCharm share the same stream on stable.
                for(int pack=0;pack<relic.DynamicVars.Cards.IntValue;pack++){
                    var others=owner.UnlockState.CharacterCardPools.Where(p=>p!=own).ToList();
                    others.StableShuffle(niche);
#else
                // Character selection and actual card generation are separate streams.
                var colors=Copy(owner.PlayerRng.NonCombatGeneration);
                for(int pack=0;pack<relic.DynamicVars.Cards.IntValue;pack++){
                    var others=owner.UnlockState.CharacterCardPools.Where(p=>p!=own).ToList();
                    others.StableShuffle(colors);
#endif
                    foreach(var pool in others.Take(3))
                        Offer(1,Default(pool).WithFlags(CardCreationFlags.NoCardPoolModifications));
                }
                break;
            case SeaGlass glass when glass.CharacterId!=null:
                var foreign=ModelDb.GetById<CharacterModel>(glass.CharacterId).CardPool;
                foreach(var rarity in new[]{CardRarity.Common,CardRarity.Uncommon,CardRarity.Rare}){
                    var options=Uniform(foreign,rarity).WithFlags(CardCreationFlags.NoRarityModification|CardCreationFlags.NoCardPoolModifications);
                    Offer(relic.DynamicVars.Cards.IntValue/3,options);
                }
                break;
            case MassiveScroll when owner.RunState.Players.Count>1:
                Offer(3,new CardCreationOptions(new[]{own,ModelDb.CardPool<ColorlessCardPool>()},
                    CardCreationSource.Other,CardRarityOddsType.RegularEncounter,c=>c.MultiplayerConstraint==CardMultiplayerConstraint.MultiplayerOnly));
                break;
            case Orrery:
                for(int pack=0;pack<relic.DynamicVars.Cards.IntValue;pack++)
                    Offer(3,Default(own).WithFlags(CardCreationFlags.IsCardReward));
                break;
            case HeftyTablet:
            case ArcaneScroll:
                Offer(relic.DynamicVars.Cards.IntValue,Uniform(own,CardRarity.Rare));
                break;
            case GlassEye:
                foreach(var rarity in new[]{CardRarity.Common,CardRarity.Common,CardRarity.Uncommon,CardRarity.Uncommon,CardRarity.Rare})
                    Offer(3,Uniform(own,rarity).WithFlags(CardCreationFlags.NoRarityModification|CardCreationFlags.IsCardReward));
                break;
            case LostCoffer:
                Offer(3,Default(own).WithFlags(CardCreationFlags.IsCardReward));
                Model(dst,RollPotion(owner,rng));
                break;
            case LeadPaperweight:
                Offer(2,Default(ModelDb.CardPool<ColorlessCardPool>()));
                break;
        }
    }

    static void AncientBundles(Player owner,EventOptionInfo dst,Rng rng){
        // Scroll Boxes shares its exclusion list across both bundles.
        List<CardModel> Candidates(CardRarity rarity){
            var options=CardCreationOptions.ForNonCombatWithUniformOdds(new[]{owner.Character.CardPool},c=>c.Rarity==rarity)
                .WithFlags(CardCreationFlags.NoRarityModification);
            return PreviewPool(owner,options).GetPossibleCards(owner).ToList();
        }
        var common=Candidates(CardRarity.Common);
        var uncommon=Candidates(CardRarity.Uncommon);
        for(int pack=0;pack<2;pack++){
            if(owner.Character is Defect && rng.NextInt(100)==0){
                for(int n=0;n<3;n++)Card(dst,ModelDb.Card<Claw>(),owner);
                continue;
            }
            for(int n=0;n<3;n++){
                var pool=n==2?uncommon:common;
                if(pool.Count==0)return;
                var selected=rng.NextItem(pool);
                pool.RemoveAll(c=>c.Id==selected.Id);
                Card(dst,selected,owner);
            }
        }
    }
}
