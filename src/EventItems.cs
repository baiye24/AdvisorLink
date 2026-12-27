using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Potions;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;
using SpireHost.Driver;

namespace AdvisorLink;

static partial class EventForecast {
    // Player bags do not refresh. Their serialized form omits the multiplayer
    // fallback queue, so copy that queue separately into the detached bag.
    static readonly FieldInfo ItemFallback=typeof(RelicGrabBag).GetField(
        "_mpFallbackDequeue", BindingFlags.Instance | BindingFlags.NonPublic);
    static RelicGrabBag PreviewBag(Player owner){
        var source=owner.RelicGrabBag;
        var bag=RelicGrabBag.FromSerializable(source.ToSerializable());
        if(owner.RunState.Players.Count>1 &&
           ItemFallback?.GetValue(source) is List<RelicModel> fallback &&
           ItemFallback.GetValue(bag) is List<RelicModel> copy && !ReferenceEquals(fallback,copy))
            copy.AddRange(fallback);
        return bag;
    }

    // Unlike RelicFactory.PullNextRelic*, drawing on a private RelicGrabBag
    // does not remove the item from the shared bag. The RNG is caller-owned.
    static void FixedRelics(Player owner,EventOptionInfo dst,params RelicRarity[] rarities){
        var bag=PreviewBag(owner);
        foreach(var rarity in rarities)
            Model(dst,bag.PullFromFront(rarity,owner.RunState) ?? RelicFactory.FallbackRelic);
    }
    static void RollRelics(Player owner,Rng rng,EventOptionInfo dst,int count=1){
        var rarities=new RelicRarity[count];
        for(int i=0;i<count;i++)rarities[i]=RelicFactory.RollRarity(rng);
        FixedRelics(owner,dst,rarities);
    }

    // PotionReward.Populate rolls rarity first. Some events instead draw
    // uniformly across all unlocked potions, without a rarity roll.
    static PotionModel RollPotion(Player owner,Rng rng)=>
        PotionFactory.CreateRandomPotionOutOfCombat(owner,rng);
    static void Repy(EventModel ev,EventOptionInfo dst,bool chest){
        var p=ev.Owner;
        // The first choice consumes one key before testing for another.
        bool both=ev.CurrentOptions.Count>1 && p.RunState.Players.Count==1 &&
            p.Deck.Cards.Count(c=>c is LanternKey)>1;
        if(!chest || both)Model(dst,ModelDb.Relic<HistoryCourse>());
        if(!chest && !both)return;
        var roll=Copy(p.PlayerRng.Rewards);
        Model(dst,RollPotion(p,roll));
        Model(dst,RollPotion(p,roll));
        RollRelics(p,roll,dst,2);
    }
    static void Wongo(Player owner,EventOptionInfo dst,int points){
        if(owner.UnlockState.WongoPoints%2000+points>=2000)
            Model(dst,ModelDb.Relic<WongoCustomerAppreciationBadge>());
    }

    static void PredictItems(EventModel ev,EventOptionInfo dst){
        var p=ev.Owner;
        var key=dst.TextKey;
        switch(key){
            case "THIS_OR_THAT.pages.INITIAL.options.ORNATE":
            case "UNREST_SITE.pages.INITIAL.options.KILL":
            case "RANWID_THE_ELDER.pages.INITIAL.options.POTION":
            case "RANWID_THE_ELDER.pages.INITIAL.options.GOLD":
            case "LUMINOUS_CHOIR.pages.INITIAL.options.OFFER_TRIBUTE":
            case "WATERFALL_OF_OBVIOUS_SECRETS.pages.ENTER.options.BEAT_UP":
            case "ROUND_TEA_PARTY.pages.INITIAL.options.PICK_FIGHT":
            case "ROUND_TEA_PARTY.pages.PICK_FIGHT.options.CONTINUE_FIGHT":
            // The dummy's prize is conditional on beating its timer.
            case "BATTLEWORN_DUMMY.pages.INITIAL.options.SETTING_3":
                RollRelics(p,Copy(ev.Rng),dst);
                return;
            case "RANWID_THE_ELDER.pages.INITIAL.options.RELIC":
            case "TRIAL.pages.MERCHANT.options.GUILTY":
                RollRelics(p,Copy(ev.Rng),dst,2);
                return;
            case "TRIAL.pages.INITIAL.options.ACCEPT":
            case "TRIAL.pages.REJECT.options.ACCEPT":{
                // Only the merchant branch offers relics as a later choice.
                var trial=Copy(ev.Rng);
                if(trial.NextInt(3)==0)RollRelics(p,trial,dst,2);
                return;
            }
            case "PUNCH_OFF.pages.INITIAL.options.NAB":
                // FIGHT's bonus items follow ordinary combat rewards, which
                // depend on the combat itself. Don't reuse the NAB draw.
                RollRelics(p,Copy(p.PlayerRng.Rewards),dst);
                return;
            case "WAR_HISTORIAN_REPY.pages.INITIAL.options.UNLOCK_CAGE":
                Repy(ev,dst,false);
                return;
            case "WAR_HISTORIAN_REPY.pages.INITIAL.options.UNLOCK_CHEST":
                Repy(ev,dst,true);
                return;
            case "WELCOME_TO_WONGOS.pages.INITIAL.options.BARGAIN_BIN":{
                var bag=PreviewBag(p);
                Model(dst,bag.PullFromFront(RelicRarity.Common,r=>r.IsAllowedInShops,p.RunState)
                    ?? RelicFactory.FallbackRelic);
                Wongo(p,dst,32);
                return;
            }
            case "WELCOME_TO_WONGOS.pages.INITIAL.options.MYSTERY_BOX":
                Model(dst,ModelDb.Relic<WongosMysteryTicket>());
                Wongo(p,dst,8);
                return;
            case "WELCOME_TO_WONGOS.pages.INITIAL.options.FEATURED_ITEM":
                // The featured relic is already in the option's hover tips.
                Wongo(p,dst,16);
                return;
            case "WHISPERING_HOLLOW.pages.INITIAL.options.GOLD":{
                var roll=Copy(p.PlayerRng.Rewards);
                Model(dst,RollPotion(p,roll));
                Model(dst,RollPotion(p,roll));
                return;
            }
            case "POTION_COURIER.pages.INITIAL.options.RANSACK":
                Model(dst,Copy(p.PlayerRng.Rewards).NextItem(
                    PotionFactory.GetPotionOptions(p).Where(x=>x.Rarity==PotionRarity.Uncommon)));
                return;
            case "WUPPY_IN_TROUBLE.pages.INITIAL.options.IGNORE":
            case "ENDLESS_CONVEYOR.pages.ALL.options.SUSPICIOUS_CONDIMENT":
            case "THE_LEGENDS_WERE_TRUE.pages.INITIAL.options.SLOWLY_FIND_AN_EXIT":
            case "WELLSPRING.pages.INITIAL.options.BOTTLE":
            case "BATTLEWORN_DUMMY.pages.INITIAL.options.SETTING_1":
                Model(dst,Copy(p.PlayerRng.Rewards).NextItem(PotionFactory.GetPotionOptions(p)));
                return;
        }

        // Some events expose only a name or the effect's supporting tips.
        // Model() skips IDs already represented by the original option.
        AbstractModel item=key switch {
            "THERMAE_NONUPEIPE.pages.INITIAL.options.THERMAL_BATHS"=>ModelDb.Relic<BathTowel>(),
            "THERMAE_NONUPEIPE.pages.INITIAL.options.PRIVATE_OASIS"=>ModelDb.Relic<BathRobes>(),
            "THERMAE_NONUPEIPE.pages.INITIAL.options.DRINK_WATERS" when ev is ThermaeNonupeipe bath=>bath.DrinkRelic,
            "TEA_MASTER.pages.INITIAL.options.BONE_TEA"=>ModelDb.Relic<BoneTea>(),
            "TEA_MASTER.pages.INITIAL.options.EMBER_TEA"=>ModelDb.Relic<EmberTea>(),
            "TEA_MASTER.pages.INITIAL.options.TEA_OF_DISCOURTESY"=>ModelDb.Relic<TeaOfDiscourtesy>(),
            "WUPPY_IN_TROUBLE.pages.INITIAL.options.HELP_IMMEDIATELY" or
            "WUPPY_IN_TROUBLE.pages.INITIAL.options.BE_CAUTIOUS"=>ModelDb.Relic<Wuppy>(),
            "ROOM_FULL_OF_CHEESE.pages.INITIAL.options.SEARCH"=>ModelDb.Relic<ChosenCheese>(),
            "SUNKEN_STATUE.pages.INITIAL.options.GRAB_SWORD"=>ModelDb.Relic<SwordOfStone>(),
            "SHRINE_OF_THE_WARLORD.pages.INITIAL.options.TAKE_WINGS"=>ModelDb.Relic<MightyWings>(),
            "LOST_WISP.pages.INITIAL.options.CLAIM"=>ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.LostWisp>(),
            "GRAVE_OF_THE_FORGOTTEN.pages.INITIAL.options.ACCEPT"=>ModelDb.Relic<ForgottenSoul>(),
            "COLOSSAL_FLOWER.pages.REACH_DEEPER_2.options.POLLINOUS_CORE"=>ModelDb.Relic<PollinousCore>(),
            "ROUND_TEA_PARTY.pages.INITIAL.options.ENJOY_TEA"=>ModelDb.Relic<RoyalPoison>(),
            "POTION_COURIER.pages.INITIAL.options.GRAB_POTIONS"=>ModelDb.Potion<FoulPotion>(),
            "DROWNING_BEACON.pages.INITIAL.options.BOTTLE"=>ModelDb.Potion<GlowwaterPotion>(),
            "DROWNING_BEACON.pages.INITIAL.options.CLIMB"=>ModelDb.Relic<FresnelLens>(),
            _=>null
        };
        if(item!=null)Model(dst,item);
    }
}
