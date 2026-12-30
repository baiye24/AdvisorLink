using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Runs;
using SpireHost.Driver;
using SpireHost.Obs.Encoding;

namespace AdvisorLink;

public static partial class Bridge {
    // The OBS schema and checkpoints have four seat rows. Keep the live run,
    // decision, network identities and target objects unchanged. Only the
    // encoder gets a private one-seat view, after PreviewCloneGuard has seen
    // every live card. Action row i must still address original action i.
    static class LocalView {
        static readonly MethodInfo clone=AccessTools.Method(typeof(object),"MemberwiseClone");
        static readonly FieldInfo players=AccessTools.Field(typeof(RunState),"_players");
        static readonly FieldInfo run=AccessTools.Field(typeof(RunContext),"<Run>k__BackingField");
        static readonly FieldInfo actions=AccessTools.Field(typeof(Decision),"Actions");
        static T Copy<T>(T source,FieldInfo field,object value){
            var copy=(T)clone.Invoke(source,null);
            field.SetValue(copy,value);
            return copy;
        }
        internal static Decision Project(Decision d,Player me){
            var snapshot=Copy(d.Episode.Run,players,new List<Player>{me});
            var rows=new List<LegalAction>(d.Actions.Count);
            foreach(var original in d.Actions){
                var a=original;
                a.Seat=0;
                rows.Add(a);
            }
            var view=Copy(d,actions,rows);
            view.Episode=Copy(d.Episode,run,snapshot);
            view.ActingSeat=0;
            view.SeatMask=rows.Count==0?0:1;
            return view;
        }
    }
    static void LargeParty(ObsEncoder __instance,ref Decision __0){
        var players=__0.Episode?.Run?.Players;
        if(players==null || players.Count<=4)return;
        int index=__0.ActingSeat;
        if((uint)index>=(uint)players.Count || !LocalContext.IsMe(players[index]))
            throw new InvalidOperationException("Large party: no matching local player");
        __0=LocalView.Project(__0,players[index]);
        __instance.Options.ViewMode=1;
        __instance.Options.ViewSeat=0;
    }
}
