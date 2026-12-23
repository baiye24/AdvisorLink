using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using X=XiaoSpireHint;
using Clock=System.Environment;
namespace AdvisorLink;

public static partial class Bridge {
    static long until;
    static bool claimed,discard;
    static Player self;
    static CombatState board;
    static string position,choice;
    static bool Owns()=>until>Clock.TickCount64;
    static bool Solo()=>X.Reader.Run() is { Players.Count:1 } r && LocalContext.IsMe(r.Players[0]);
    static readonly Dictionary<string,FieldInfo> fields=typeof(X.Entry).GetFields(BindingFlags.NonPublic|BindingFlags.Static).ToDictionary(f=>f.Name);
    static T Read<T>(string key)=>(T)fields[key].GetValue(null);
    static void Put(string key,object val)=>fields[key].SetValue(null,val);
    static Task<X.Answer> Job=>Read<Task<X.Answer>>("_task");
    // Requests for card plays, card choices and no-win checks all use Settings.Opts.
    static int currentBeam=512;
    static int WidthFor(MegaCrit.Sts2.Core.Rooms.RoomType room,int index,int count,bool hasSecond,string second,string encounter){
        if(room!=MegaCrit.Sts2.Core.Rooms.RoomType.Boss)return 512;
        if(count<=0 || index!=count-1)return 2048;
        if(hasSecond && (string.IsNullOrEmpty(second)||encounter!=second))return 2048;
        return 4096;
    }
    static int CombatWidth(RunState run,CombatState combat){
        if(combat==null||run==null)return 512;
        var fight=combat.Encounter;
        var room=fight?.RoomType??run.CurrentRoom?.RoomType;
        if(room!=MegaCrit.Sts2.Core.Rooms.RoomType.Boss)return 512;
        var acts=run.Acts;
        if(acts==null||run.CurrentActIndex<0||run.CurrentActIndex>=acts.Count)return 2048;
        var act=acts[run.CurrentActIndex];
        bool two=act.HasSecondBoss;
        return WidthFor(room.Value,run.CurrentActIndex,acts.Count,two,
            two?act.SecondBossEncounter?.Id.Entry:null,fight?.Id.Entry);
    }
    static void BeamOptions(X.JObj __result){
        if(__result!=null)__result["beam"]=currentBeam;
    }
    static void SetupInk(){
        var e=typeof(X.Entry);
        Hook(typeof(X.Settings),"Opts",post:nameof(BeamOptions));
        Hook(typeof(X.Pilot),"Set",nameof(AllowPilot));
        Hook(typeof(X.Pilot),"Act",nameof(AllowAct));
        Hook(e,"TogglePilot",nameof(Solo));
        Hook(e,"Frame",nameof(BeforeInk),nameof(AfterInk));
        Hook(e,"Collect",nameof(BeforeCollect),nameof(AfterCollect));
        Hook(typeof(X.Reader),"CombatInfo",post:nameof(Project));
        Hook(typeof(X.HintPick),"Find",post:nameof(Choice));
        Hook(typeof(X.Overlay),"Draw",nameof(Show),nameof(Drawn));
        Hook(typeof(X.Overlay),"DrawPick",post:nameof(Picked));
        Hook(typeof(X.Overlay),"Panel",post:nameof(Panel));
        Hook(typeof(X.Settings),"Load",post:nameof(Keys));
        Hook(typeof(X.Settings),"Read",post:nameof(Keys));
        Hook(typeof(X.Overlay),"KeyTag",nameof(KeyLabel));
        Keys();
    }
    static void Keys(){
        X.Settings.KeyHint=Key.F1;X.Settings.KeyPanel=Key.F2;X.Settings.KeyCancel=Key.F3;
        X.Settings.KeyPilot=Key.None;X.Settings.KeyPace=Key.None;
    }
    static bool KeyLabel(Key __0,ref string __result){
        if(__0!=Key.None)return true;__result="";return false;
    }
    static void AllowPilot(ref bool __0){if(__0&&!Solo())__0=false;}
    static bool AllowAct(Player __1,ref string __result){
        if(Solo()&&LocalContext.IsMe(__1))return true;__result="manual";return false;
    }
    static void Project(RunState __0,Player __1,ref X.JObj __result){
        if(__0.Players.Count<2 || __result==null)return;
        __result["allies"]=new List<object>();
        if(__result.TryGetValue("history",out var h) && h is X.JObj hist && CombatManager.Instance?.History is {} history)
            hist["plays_fight"]=history.CardPlaysFinished.Count(e=>e.CardPlay.Player==__1);
    }
    static void Invalidate(bool fight){
        foreach(var k in new[]{"_answer","_answerVer","_hintCards","_status"})Put(k,null);
        foreach(var k in new[]{"_hintAsked","_hintAnswered","_hintOpen"})Put(k,false);
        Put("_retryAt",DateTime.MinValue);
        if(fight){
            Put("_hintBroken",false);Put("_pilotScreen",false);Put("_nowinFight",null);Put("_nowinNow",false);
        }
        if(Job!=null && Read<object>("_taskPick")==null){
            discard=true;
            if(!Job.IsCompleted && !Read<bool>("_cancelSent"))X.Entry.CancelDeep();
        }
        until=0;
    }
    static bool BeforeInk(){
        claimed=false;
        var r=X.Reader.Run();var p=X.Reader.Me(r);var c=X.Reader.Combat();
        currentBeam=CombatWidth(r,c);
        bool coop=r!=null && r.Players.Count>1;
        if(coop && X.Pilot.On)X.Pilot.Set(false);
        if(c==null||p?.PlayerCombatState==null||!p.Creature.IsAlive||!LocalContext.IsMe(p)||CombatManager.Instance.IsOverOrEnding){c=null;p=null;}
        string key=null;
        if(coop && c!=null){
            var b=new StringBuilder(X.Reader.Version(p,c,Read<long>("_actions")));
            foreach(var card in p.PlayerCombatState.Hand.Cards)b.Append('/').Append(X.Ids.Of(card));
            void Unit(Creature u){
                if(u==null)return;
                b.Append('|').Append(u.CombatId).Append(':').Append(u.Monster?.NextMove?.Id);
                foreach(var power in u.Powers)b.Append('/').Append(power.Id.Entry).Append(':').Append(power.Amount);
            }
            Unit(p.Creature);Unit(p.Osty);foreach(var enemy in c.Enemies)Unit(enemy);
            key=b.ToString();
        }
        bool changed=c!=board || p!=self;
        if(changed || key!=position){Invalidate(changed);board=c;self=p;position=key;choice=null;}
        if(discard && Job?.IsCompleted==true)BeforeCollect();
        if(coop && c==null && X.Reader.Combat()!=null){
            X.Overlay.Build();
            X.Overlay.Hide(); X.Overlay.Panel(false,null,false,false); return false;
        }
        return true;
    }
    static void AfterInk(){
        var running=Job!=null && !discard && (X.Settings.Hint||X.Pilot.On);
        until=board!=null && (claimed||running||X.Pilot.On)?Clock.TickCount64+500:0;
    }
    static bool BeforeCollect(){
        if(!discard)return true;
        if(Job!=null && !Job.IsCompleted)return false;
        discard=false;Put("_task",null);Put("_taskVer",null);Put("_taskHint",false);
        Put("_staleStop",false);Put("_hintAsked",false);Put("_cancelSent",false);return false;
    }
    static void AfterCollect(){
        if(Coop() && Read<X.Answer>("_answer")?.NoWin==true){
            Put("_nowinFight",null);Put("_nowinNow",false);
        }
    }
    static void Choice(ref X.HintScreen __result){
        if(!Coop())return;
        if(__result!=null && (self==null || __result.Options.Any(card=>card.Owner!=null && card.Owner!=self)))__result=null;
        var hs=__result;
        string id=hs==null?null:hs.Context+"|"+hs.Min+"|"+hs.Max+"|"+string.Join(",",hs.Options.Select(c=>X.Ids.Of(c)));
        if(id!=choice){choice=id;Invalidate(false);}
    }
    static bool Show(X.Answer __0,Player __1,CombatState __2){
        if(self!=null && __1==self && __2==board && (!Coop()||LocalAnswer(__0,__1,__2)))return true;
        X.Overlay.Hide();return false;
    }
    static void Drawn(bool __runOriginal,Godot.Panel ____frame,Godot.Panel ____cardFrame){
        if(__runOriginal && (____frame?.Visible==true || (GodotObject.IsInstanceValid(____cardFrame) && ____cardFrame.Visible)))claimed=true;
    }
    static void Picked(int[] __1,List<Godot.Panel> ____pickFrames){if(__1?.Length>0 && !discard && ____pickFrames.Any(x=>GodotObject.IsInstanceValid(x)&&x.Visible))claimed=true;}
    static void Panel(bool __2,Button ____pilotBtn,Button ____paceBtn,Label ____title,Button ____beamBtn){
        if(!__2 || ____pilotBtn==null || ____paceBtn==null)return;
        bool coop=Coop();____pilotBtn.Visible=____paceBtn.Visible=!coop;
        if(coop && ____title!=null)____title.Text="Ink Spark · 联机仅提示";
        if(____beamBtn!=null && X.Settings.Open){
            ____beamBtn.Text=X.S.T("beam")+currentBeam+" · Auto";
            ____beamBtn.Disabled=true;
        }
    }
    private static bool LocalAnswer(X.Answer a, Player p, CombatState c) {
        if(a==null || a.NoWin || a.Err!=null || !LocalContext.IsMe(p))return false;
        if(a.Act=="end")return true;
        Creature enemy=null;
        if(a.Target.HasValue) enemy=c.Enemies.FirstOrDefault(e=>e.CombatId==(uint?)a.Target.Value && e.IsAlive && e.IsHittable);
        if(a.Act=="play"){
            var card=p.PlayerCombatState.Hand.Cards.FirstOrDefault(x=>X.Ids.Of(x)==a.Card);
            if(card==null || card.Owner!=p || !card.CanPlay(out UnplayableReason reason,out AbstractModel why)) return false;
            if(card.TargetType==TargetType.AnyAlly || card.TargetType==TargetType.AnyPlayer) return false;
            if(card.TargetType==TargetType.AnyEnemy) return enemy!=null && card.IsValidTarget(enemy);
            a.Target=null; return true;
        }
        if(a.Act=="potion" && a.Slot>=0 && a.Slot<p.PotionSlots.Count && p.CanUseOrRemovePotions){
            var potion=p.PotionSlots[a.Slot];
            if(potion==null || potion.TargetType==TargetType.AnyAlly)return false;
            if(potion.TargetType==TargetType.AnyEnemy) return enemy!=null;
            if(potion.TargetType==TargetType.AnyPlayer && a.Target.HasValue && (uint?)a.Target.Value!=p.Creature.CombatId)return false;
            a.Target=null; return true;
        }
        return false;
    }
}




