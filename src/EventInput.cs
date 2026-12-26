using System;
using System.Linq;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Runs;
using SpireAdvisor.Advisor;
using SpireAdvisor.Game;
using SpireAdvisor.Net;
using SpireHost.Driver;

namespace AdvisorLink;

public static partial class Bridge {
    sealed record EventInput(byte[] Original,FrameSource Frames,Decision Decision,int Episode,int Step,int AutoSteps);
    [ThreadStatic] static EventInput eventInput;
    static bool eventWarning;

    // Capture the actual bytes passed to Post. Keeping the original frame for
    // the advisor's state hash means F1 cannot look like a new event decision.
    static void RememberEvent(FrameSource __instance,Decision __0,int __1,int __2,int __3,byte[] __result){
        eventInput=InkEnabled && __0?.Kind==DecisionKind.Event && __0.Context is EventContext {Finished:false}
            ? new EventInput(__result,__instance,__0,__1,__2,__3) : null;
    }
    static EventContext CopyPage(EventContext source){
        var copy=new EventContext{
            Event=source.Event, EventId=source.EventId, PageKey=source.PageKey,
            IsShared=source.IsShared,IsAncient=source.IsAncient,Finished=source.Finished
        };
        copy.SeatVotes.AddRange(source.SeatVotes);
        copy.PageVars.AddRange(source.PageVars);
        foreach(var b in source.Options){
            var o=copy.NextOption();
            o.Index=b.Index; o.Option=b.Option; o.TextKey=b.TextKey; o.IsLocked=b.IsLocked;
            o.IsProceed=b.IsProceed; o.WasChosen=b.WasChosen; o.WillKillPlayer=b.WillKillPlayer;
            o.Legal=b.Legal; o.Synthesized=b.Synthesized; o.Relic=b.Relic;
            o.Vars.AddRange(b.Vars); o.Models.AddRange(b.Models); o.Cards.AddRange(b.Cards);
        }
        return copy;
    }
    static void ForecastEvent(Request request){
        var data=eventInput;
        eventInput=null;
        if(!InkEnabled || data==null || !ReferenceEquals(data.Original,request.Frame))return;
        var d=data.Decision;
        if(d.Context is not EventContext page || page.Finished || d.Kind!=DecisionKind.Event)return;
        try{
            var player=page.Event?.Owner;
            // Scanner includes discardable potions in the available actions.
            if(player==null||!LocalContext.IsMe(player)||d.Actions.Count<2)return;
            if(multi && (d.ActingSeat!=seat || (page.IsShared &&
                RunManager.Instance.EventSynchronizer.GetPlayerVote(player).HasValue)))return;
            var forecast=CopyPage(page);
            using(PreviewCloneGuard.Enter(d))EventForecast.Attach(forecast);
            int added=forecast.Options.Sum(o=>o.Cards.Count+o.Models.Count+o.Vars.Count)-page.Options.Sum(o=>o.Cards.Count+o.Models.Count+o.Vars.Count);
            if(added<=0)return;
            // Encode a private context with the same rows and action handles.
            // The UI, action matcher, history and save data keep their originals.
            d.Context=forecast;
            try{
                request.Frame=data.Frames.Encode(d,data.Episode,data.Step,data.AutoSteps);
            }finally{
                d.Context=page;
                eventInput=null;
            }
            Console.WriteLine($"[AdvisorLink] SL event {page.EventId}: {added} forecast references, local seat {d.ActingSeat}");
        }catch(Exception ex){
            request.Frame=data.Original;
            if(!eventWarning){
                eventWarning=true;
                Console.WriteLine("[AdvisorLink] Event forecast unavailable, retained original advice: "+ex.GetBaseException().Message);
            }
        }
    }
}
