using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Random;
using SpireHost.Driver;

namespace AdvisorLink;

// Only enrich detached EventOptionInfo records. Never call Chosen, create
// cards through the run, draw from a live RNG, or consume a relic bag.
static partial class EventForecast {
    const BindingFlags Static=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    static Rng Copy(Rng source)=>new Rng(source.ToSerializable());
    static void Card(EventOptionInfo dst,CardModel card,Player owner){
        if(card==null)return;
        if(!card.IsMutable){
            card=card.ToMutable();
            card.Owner=owner;
        }
        dst.Cards.Add(card);
    }
    static void Model(EventOptionInfo dst,AbstractModel model){
        if(model is not (RelicModel or PotionModel) || dst.Relic?.Id==model.Id)return;
        dst.Models.Add(model);
    }

    // Match against public tips once. A second copy rolled in the same
    // reward is meaningful, as are identical cards in separate bundles.
    static void RemovePublicDuplicates<T>(List<T> list,int original,Func<T,T,bool> same){
        for(int old=0;old<original;old++){
            for(int i=original;i<list.Count;i++){
                if(!same(list[old],list[i]))continue;
                list.RemoveAt(i);
                break;
            }
        }
    }

    // The random draw for each choice starts at the same pre-choice position.
    static void Heap(EventModel ev,EventOptionInfo dst){
        if(dst.TextKey=="TRASH_HEAP.pages.INITIAL.options.DIVE_IN"){
            var pool=(RelicModel[])typeof(TrashHeap).GetProperty("Relics",Static).GetValue(null);
            Model(dst,Copy(ev.Rng).NextItem(pool));
        }else if(dst.TextKey=="TRASH_HEAP.pages.INITIAL.options.GRAB"){
            var pool=(CardModel[])typeof(TrashHeap).GetProperty("Cards",Static).GetValue(null);
            Card(dst,Copy(ev.Rng).NextItem(pool),ev.Owner);
        }
    }
    static void Dolls(EventModel ev,EventOptionInfo dst){
        int count=dst.TextKey switch {
            "DOLL_ROOM.pages.INITIAL.options.RANDOM"=>1,
            "DOLL_ROOM.pages.INITIAL.options.TAKE_SOME_TIME"=>2,
            "DOLL_ROOM.pages.INITIAL.options.EXAMINE"=>3,
            _=>0
        };
        if(count==0)return;
        var items=(Array)typeof(DollRoom).GetField("_dolls",Static).GetValue(null);
        var relic=items.GetType().GetElementType().GetField("relic",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);
        var pool=items.Cast<object>().Select(x=>(RelicModel)relic.GetValue(x)).ToList();
        var rng=Copy(ev.Rng);
        if(count==1){Model(dst,rng.NextItem(pool));return;}
        pool.StableShuffle(rng);
        foreach(var item in pool.Take(count))Model(dst,item);
    }
    static void Bones(Player owner,EventOptionInfo dst){
        // The curse comes AFTER the player takes the offered relics. Taking
        // relics may consume further randomness, so do not guess its identity.
        var eligible=(IEnumerable<RelicModel>)typeof(NeowsBones).GetMethod("GetValidRelics",Static).Invoke(null,new object[]{owner});
        var pool=eligible.ToList();
#if STABLE
        Copy(owner.PlayerRng.Rewards).Shuffle(pool);
#else
        pool.UnstableShuffle(Copy(owner.PlayerRng.NonCombatGeneration));
#endif
        foreach(var item in pool.Take(dst.Relic.DynamicVars["Relics"].IntValue))Model(dst,item);
    }

    // A single unsupported option must not erase the forecasts for its peers.
    // If a rule fails, roll back only its detached references.
    static readonly HashSet<string> failedOptions=new();
    public static void Attach(EventContext ec){
        if(ec.Finished||ec.Event?.Owner==null||ec.Event.GetType().Assembly!=typeof(EventModel).Assembly)return;
        foreach(var dst in ec.Options){
            if(!dst.Legal||dst.IsLocked||dst.IsProceed||dst.Synthesized||dst.Option==null||dst.WillKillPlayer)continue;
            var cards=dst.Cards.Count;
            var models=dst.Models.Count;
            var vars=dst.Vars.Count;
            try{
                if(dst.Relic is NeowsBones)Bones(ec.Event.Owner,dst);
                else if(ec.Event is TrashHeap)Heap(ec.Event,dst);
                else if(ec.Event is DollRoom)Dolls(ec.Event,dst);
                else if(ec.IsAncient && dst.Relic!=null)PredictAncient(ec.Event,dst);
                else if(!ec.IsAncient){
                    PredictCards(ec.Event,dst);
                    PredictItems(ec.Event,dst);
                }
                RemovePublicDuplicates(dst.Cards,cards,(a,b)=>a.Id==b.Id && a.CurrentUpgradeLevel==b.CurrentUpgradeLevel &&
                    a.GetType()!=typeof(MegaCrit.Sts2.Core.Models.Cards.MadScience));
                RemovePublicDuplicates(dst.Models,models,(a,b)=>a.Id==b.Id);
            }catch(Exception ex){
                dst.Cards.RemoveRange(cards,dst.Cards.Count-cards);
                dst.Models.RemoveRange(models,dst.Models.Count-models);
                dst.Vars.RemoveRange(vars,dst.Vars.Count-vars);
                if(failedOptions.Add(dst.TextKey))
                    Console.WriteLine("[AdvisorLink] Retained base option "+dst.TextKey+": "+ex.GetBaseException().Message);
            }
        }
    }
}
