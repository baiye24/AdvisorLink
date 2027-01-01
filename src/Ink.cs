using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Runs;
using SpireAdvisor.Decisions;
using X=XiaoSpireHint;
using Clock=System.Environment;
namespace AdvisorLink;

public static partial class Bridge {
    static long until;
    static bool claimed,discard;
    static Task<X.Answer> retiredCoopJob;
    static Player self;
    static CombatState board;
    static string position,choice,hintKind,pendingHintKind;
    static bool inHintAsk;
    static readonly JsonSerializerOptions hintJsonOpts=new(){Encoder=JavaScriptEncoder.UnsafeRelaxedJsonEscaping};
    const float PanelMargin=16f,PanelDefaultTop=120f,GrowGap=8f;
#if STABLE
    static string panelConfigPath=Path.Combine(SpireAdvisor.Entry.StableDataDir,"advisorlink_panel.json");
#else
    static string panelConfigPath=Path.Combine(Clock.GetFolderPath(Clock.SpecialFolder.LocalApplicationData),"SpireAdvisor","advisorlink_panel.json");
#endif
    static PanelContainer wiredPanel;
    static bool panelLoaded,panelCustom,panelDragging;
    static Vector2 panelSavedPos,panelDragOffset;
    static bool Owns()=>InkEnabled && until>Clock.TickCount64;
    static bool Solo()=>!Coop() && X.Reader.Run() is { Players.Count:1 } r && LocalContext.IsMe(r.Players[0]);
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
        Hook(e.Assembly.GetType("XiaoSpireHint.SelectorCompat",true),"Push",nameof(AllowInkSelector));
        Hook(e,"TogglePilot",nameof(PilotClick));
        Hook(e,"Frame",nameof(BeforeInk),nameof(AfterInk));
        Hook(e,"Collect",nameof(BeforeCollect),nameof(AfterCollect));
        Hook(typeof(X.Reader),"CombatInfo",post:nameof(Project));
        Hook(typeof(X.HintPick),"Find",post:nameof(Choice));
        Hook(e,"AskHintPick",nameof(BeforeHintAsk),nameof(AfterHintAsk));
        Hook(typeof(X.Core),"Ask",nameof(BeforeAsk),nameof(RememberAsk));
        Hook(typeof(X.Overlay),"Draw",nameof(Show),nameof(Drawn));
        Hook(typeof(X.Overlay),"DrawPick",post:nameof(Picked));
        Hook(typeof(X.Overlay),"Build",post:nameof(AfterBuild));
        Hook(typeof(X.Overlay),"Panel",post:nameof(Panel));
        Hook(typeof(X.Settings),"Load",post:nameof(Keys));
        Hook(typeof(X.Settings),"Read",post:nameof(Keys));
        Hook(typeof(X.Settings),"Save",nameof(KeepPendingPanelKey));
        Hook(typeof(X.Overlay),"KeyTag",nameof(KeyLabel));
        Hook(typeof(X.Settings),"ToggleHint",post:nameof(CheckMode));
        Keys();
    }
    // The former link default opens game feedback. Ink's own default toggles
    // advisor auto-play. Keep all other panel bindings from settings.txt.
    static Key PanelKey(Key key)=>key is Key.F2 or Key.F10 or Key.None ? Key.F4 : key;
    static void Keys(){
        X.Settings.KeyHint=Key.F1;X.Settings.KeyPanel=PanelKey(X.Settings.KeyPanel);X.Settings.KeyCancel=Key.F3;
        X.Settings.KeyPilot=Key.None;X.Settings.KeyPace=Key.None;
        CheckMode();
    }
    // Ink polls the file every two seconds. A button press can save before
    // that poll. Merge just the key, so the button's own change survives too.
    static readonly Func<string,Key,Key> InkKeyOr=AccessTools.Method(typeof(X.Settings),"KeyOr").CreateDelegate<Func<string,Key,Key>>();
    static void KeepPendingPanelKey(string ____path,DateTime ____stamp){
        if(string.IsNullOrEmpty(____path))return;
        try{
            if(!File.Exists(____path)||File.GetLastWriteTimeUtc(____path)==____stamp)return;
            foreach(var line in File.ReadLines(____path)){
                int split=line.IndexOf('=');
                if(split<0||!line[..split].Trim().Equals("key_panel",StringComparison.OrdinalIgnoreCase))continue;
                X.Settings.KeyPanel=PanelKey(InkKeyOr(line[(split+1)..].Trim(),X.Settings.KeyPanel));
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    static bool KeyLabel(Key __0,ref string __result){
        if(__0!=Key.None)return true;__result="";return false;
    }
    static void AllowPilot(ref bool __0){if(__0&&(!InkEnabled||!Solo()))__0=false;}
    static bool AllowAct(X.Answer __0,Player __1,CombatState __2,ref string __result){
        if(InkEnabled&&Solo()&&LocalContext.IsMe(__1)){
            if(!IsUnsafeGambit(__0,__1,__2))return true;
            // At maximum pace the native frame clears the answer immediately.
            if(linkedFight==__2)LetAdvisorPlay("unsafe action");
        }
        __result="manual";return false;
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
        hintKind=null;pendingHintKind=null;inHintAsk=false;
        until=0;
    }
    static string CoopPosition(Player p,CombatState c){
        var b=new StringBuilder(X.Reader.Version(p,c,Read<long>("_actions")));
        foreach(var card in p.PlayerCombatState.Hand.Cards)b.Append('/').Append(X.Ids.Of(card));
        b.Append("|potions");
        foreach(var slot in p.PotionSlots)b.Append('/').Append(slot?.Id.Entry);
        void Unit(Creature u){
            if(u==null)return;
            b.Append('|').Append(u.CombatId).Append(':').Append(u.CurrentHp).Append(':').Append(u.Block)
             .Append(':').Append(u.Monster?.NextMove?.Id);
            foreach(var power in u.Powers)b.Append('/').Append(power.Id.Entry).Append(':').Append(power.Amount);
        }
        Unit(p.Creature);Unit(p.Osty);foreach(var enemy in c.Enemies)Unit(enemy);
        return b.ToString();
    }
    static bool BeforeInk(){
        coopAnswer=null;
        skipInk=false;
        CheckMode();
        claimed=false;
        var r=X.Reader.Run();var p=X.Reader.Me(r);var c=X.Reader.Combat();
        currentBeam=CombatWidth(r,c);
        bool coop=Coop();
        if((coop || !InkEnabled) && X.Pilot.On)X.Pilot.Set(false);
        if(c==null||p?.PlayerCombatState==null||!p.Creature.IsAlive||!LocalContext.IsMe(p)||CombatManager.Instance.IsOverOrEnding){c=null;p=null;}
        string key=coop && c!=null?CoopPosition(p,c):null;
        bool changed=c!=board || p!=self;
        if(changed)lastRequest=default;
        // A cancelled search from a different battle can outlive the transition.
        // Leave it quarantined until Collect; only the new battle may use Advisor.
        if(coop && c!=board && board!=null && Job!=null)retiredCoopJob=Job;
        if(retiredCoopJob!=null && (!coop || Job!=retiredCoopJob))retiredCoopJob=null;
        if(changed || key!=position){Invalidate(changed);board=c;self=p;position=key;choice=null;}
        if(discard && Job?.IsCompleted==true)BeforeCollect();
        if(!BeginPilotFrame()){
            skipInk=true;
            PauseInkFrame();
            return false;
        }
        if(X.Picker.Pending is {} pick)
            ContinueHologram(pick.Context,pick.Min,pick.Max,pick.Options);
        if(coop && c==null && X.Reader.Combat()!=null){
            X.Overlay.Build();
            X.Overlay.Hide(); X.Overlay.Panel(false,null,false,false); return false;
        }
        return true;
    }
    static void AfterInk(){
        if(skipInk || !InkEnabled){until=0;return;}
        var blocked=IsUnsafeGambit(Read<X.Answer>("_answer"),self,board);
        FinishPilotFrame(blocked);
        if(board!=null&&board==advisorFight){until=0;return;}
        var running=Job!=null && !discard && (X.Settings.Hint||X.Pilot.On);
        until=!blocked && board!=null && (claimed||running||X.Pilot.On)?Clock.TickCount64+500:0;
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
        // The game ignores clicks during the first 350 ms. Ink marks its
        // single attempt complete even if SelectHolder silently rejects it.
        if(X.Pilot.On && __result?.Screen is NChooseACardSelectionScreen screen &&
           ReadField(screen,"_openedTicks") is ulong opened &&
           (opened==0 || Time.GetTicksMsec()<=opened+350))__result=null;
        if(Coop()){
            if(__result!=null && (self==null || __result.Options.Any(card=>card.Owner!=null && card.Owner!=self)))__result=null;
            var hs=__result;
            string id=hs==null?null:hs.Context+"|"+hs.Min+"|"+hs.Max+"|"+string.Join(",",hs.Options.Select(c=>X.Ids.Of(c)));
            if(id!=choice){choice=id;Invalidate(false);}
        }
        if(__result is {} screenPick && X.Pilot.On && !(Read<bool>("_pilotScreen") && Read<bool>("_pilotChose")))
            ContinueHologram(screenPick.Context,screenPick.Min,screenPick.Max,screenPick.Options);
        hintKind=ResolveHintKind(__result);
    }
    static object ReadField(object o,string name){
        for(var t=o?.GetType();t!=null;t=t.BaseType){
            var f=t.GetField(name,BindingFlags.DeclaredOnly|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
            if(f!=null)return f.GetValue(o);
        }
        return null;
    }
    static string SelectKindFor(string context,int max,bool upgradeMode,CardSelectorPrefs? prefs,IReadOnlyList<CardModel> options,bool discardPile,string lastPlayed){
        if(context=="FromHand"){
            if(upgradeMode)return "upgrade";
            if(max!=1)return null;
            if(prefs.HasValue){
                if(X.Text.SameKey(prefs.Value.Prompt,CardSelectorPrefs.ExhaustSelectionPrompt))return "exhaust";
                if(X.Text.SameKey(prefs.Value.Prompt,CardSelectorPrefs.DiscardSelectionPrompt))return "discard";
                string prompt=(X.Text.Raw(prefs.Value.Prompt)??"").ToLowerInvariant();
                if(prompt.Contains("消耗")||prompt.Contains("exhaust"))return "exhaust";
                if(prompt.Contains("丢弃")||prompt.Contains("discard"))return "discard";
            }
            return lastPlayed switch{"BURNING_PACT" or "TRUE_GRIT" or "BRAND"=>"exhaust",_=>null};
        }
        if(context=="FromCombatPile"){
            if(max!=1)return null;
            if(discardPile && lastPlayed=="HEADBUTT")return "top";
            if(prefs.HasValue){
                string prompt=(X.Text.Raw(prefs.Value.Prompt)??"").ToLowerInvariant();
                if(prompt.Contains("抽牌堆顶")||prompt.Contains("top of your draw"))return "top";
            }
            return null;
        }
        if(context=="FromChooseACardScreen"){
            return options!=null && options.Any(c=>c.Id.Entry=="DISINTEGRATION")?"curse":null;
        }
        return null;
    }
    static string ResolveHintKind(X.HintScreen hs){
        if(hs==null)return null;
        CardSelectorPrefs? prefs=null;
        bool upgradeMode=false;
        bool discardPile=false;
        if(hs.Context=="FromHand"){
            var hand=NPlayerHand.Instance;
            if(hand!=null && GodotObject.IsInstanceValid(hand)){
                upgradeMode=hand.CurrentMode==NPlayerHand.Mode.UpgradeSelect;
                if(ReadField(hand,"_prefs") is CardSelectorPrefs hp)prefs=hp;
            }
        }else if(hs.Screen is NCardGridSelectionScreen){
            if(ReadField(hs.Screen,"_prefs") is CardSelectorPrefs gp)prefs=gp;
            if(hs.Screen is NCombatPileCardSelectScreen && ReadField(hs.Screen,"_pile") is CardPile pile && self?.PlayerCombatState!=null)
                discardPile=pile==self.PlayerCombatState.DiscardPile;
        }
        string lastPlayed=X.Pilot.LastPlayedKey;
        if(lastPlayed==null && board!=null && self!=null && CombatManager.Instance?.History is {} hist)
            lastPlayed=hist.CardPlaysStarted.Where(e=>e.HappenedThisTurn(board)&&e.CardPlay.Player==self).LastOrDefault()?.CardPlay?.Card?.Id.Entry;
        return SelectKindFor(hs.Context,hs.Max,upgradeMode,prefs,hs.Options,discardPile,lastPlayed);
    }
    static string InjectSelectKind(string json,string kind){
        if(string.IsNullOrEmpty(json)||string.IsNullOrEmpty(kind))return json;
        var node=JsonNode.Parse(json);
        if(node?["select"] is JsonObject sel && sel["kind"]==null){
            sel["kind"]=kind;
            return node.ToJsonString(hintJsonOpts);
        }
        return json;
    }
    static void BeforeHintAsk(X.HintScreen __3){
        pendingHintKind=hintKind??ResolveHintKind(__3);
        inHintAsk=true;
    }
    static void AfterHintAsk(){
        inHintAsk=false;
        pendingHintKind=null;
    }
    // The native solver consumes a step on repeated calls. Scope the last
    // request to the current combat and local player, not to SL visibility.
    static (string Json,Task<X.Answer> Work) lastRequest;
    static bool Reusable(X.Answer a)=>a!=null && a.Err==null && !a.NoWin &&
        (a.Act=="end" || (a.Act=="play" && a.Card>=0) || (a.Act=="potion" && a.Slot>=0)
         || (a.Act=="cards" && a.Cards!=null));

    // LocalAnswer may normalize a target and the picker owns its card array.
    // Keep the original result private and hand each consumer a separate copy.
    static async Task<X.Answer> AnswerCopy(Task<X.Answer> work){
        var a=await work.ConfigureAwait(false);
        if(a==null)return null;
        return new X.Answer{Act=a.Act,Card=a.Card,Target=a.Target,Slot=a.Slot,
            Cards=a.Cards==null?null:(int[])a.Cards.Clone(),Err=a.Err,What=a.What,
            WaitMs=a.WaitMs,NoWin=a.NoWin};
    }
    // Ink 0.1.46 rejects the whole snapshot for either multiplayer card, even
    // in exhaust. Project only the private solver input, never game models.
    // Blade of Ink gives two Shivs (its Weak is an approximation). Chill+
    // channels per enemy, so repeat it against a single target. Replan from
    // actual cards and orbs after the action, retaining the real instance ID.
    static string ProjectTeamCards(string json){
        if(string.IsNullOrEmpty(json) || (!json.Contains("BLADE_SYMPHONY") && !json.Contains("HIBERNATE")))return json;
        var root=JsonNode.Parse(json);
        if(root?["state"]?["combat"] is not JsonObject combat)return json;
        var enemies=(combat["enemies"] as JsonArray)?.Count(e=>e?["alive"]?.GetValue<bool>()!=false)??0;
        bool changed=false;
        void Card(JsonNode node){
            if(node is not JsonObject card)return;
            switch(card["key"]?.GetValue<string>()){
                case "BLADE_SYMPHONY":
                    card["key"]="BLADE_OF_INK";
                    card["upgrades"]=0; // Symphony+ reduces cost, not the Shiv count.
                    break;
                case "HIBERNATE":
                    int count=card["upgrades"]?.GetValue<int>()>0?3:2;
                    if(enemies==1)card["replay"]=((card["replay"]?.GetValue<int>()??0)+1)*count-1;
                    card["key"]="CHILL";
                    card["upgrades"]=1;
                    break;
                default:return;
            }
            changed=true;
        }
        void Cards(JsonNode node){
            if(node is JsonArray cards)foreach(var card in cards)Card(card);
        }
        Cards(combat["hand"]);Cards(combat["draw_order"]);Cards(combat["discard"]);Cards(combat["exhaust"]);
        Cards(root["select"]?["options"]);
        if(combat["player"]?["powers"] is JsonArray powers){
            for(int i=powers.Count-1;i>=0;i--){
                Card(powers[i]?["card"]); // Nightmare remembers its own snapshot.
                // Sharing Frost block has no additional effect on the local player.
                if(powers[i]?["key"]?.GetValue<string>()=="HIBERNATE_POWER"){
                    powers.RemoveAt(i);
                    changed=true;
                }
            }
        }
        return changed?root.ToJsonString(hintJsonOpts):json;
    }
    static bool BeforeAsk(ref string __0,ref Task<X.Answer> __result){
        PatchHintAsk(ref __0);
        __0=ProjectTeamCards(__0);
        if(!InkEnabled || board==null || self==null || string.IsNullOrEmpty(__0))return true;
        var (json,work)=lastRequest;
        if(work==null || !string.Equals(json,__0,StringComparison.Ordinal))return true;
        if(work.IsCompleted && (!work.IsCompletedSuccessfully || !Reusable(work.Result)))return true;
        __result=AnswerCopy(work);
        if(wiredPanel!=null)GD.Print("[AdvisorLink] Reusing Ink recommendation for unchanged combat state");
        return false;
    }
    static void RememberAsk(string __0,ref Task<X.Answer> __result,bool __runOriginal){
        if(!__runOriginal || __result==null || !InkEnabled || board==null || self==null)return;
        lastRequest=(__0,__result);
        __result=AnswerCopy(__result);
    }
    static void PatchHintAsk(ref string __0){
        if(!inHintAsk)return;
        string kind=pendingHintKind;
        inHintAsk=false;
        pendingHintKind=null;
        if(!string.IsNullOrEmpty(kind)&&__0!=null)__0=InjectSelectKind(__0,kind);
    }
    static bool Show(X.Answer __0,Player __1,CombatState __2){
        if(InkEnabled && self!=null && __1==self && __2==board && !IsUnsafeGambit(__0,__1,__2) && (!Coop()||LocalAnswer(__0,__1,__2))){
            if(Coop() && AutoOn)coopAnswer=__0;
            return true;
        }
        X.Overlay.Hide();return false;
    }
    static bool ShouldRejectGambit(bool hasGambitPower,int playerHp,int playerBlock,int incomingDamage,int totalEnemyHp)
        => !hasGambitPower && incomingDamage>=0 && incomingDamage<playerHp+playerBlock && totalEnemyHp>80;
    static bool IsUnsafeGambit(X.Answer a,Player p,CombatState c){
        if(a==null || a.NoWin || a.Err!=null || a.Act!="play" || p?.PlayerCombatState==null || p.Creature==null || c==null)return false;
        var card=p.PlayerCombatState.Hand.Cards.FirstOrDefault(x=>X.Ids.Of(x)==a.Card);
        if(card==null || card.Id.Entry!="THE_GAMBIT")return false;
        if(p.Creature.Powers.Any(pw=>pw.Id.Entry=="THE_GAMBIT_POWER"))return false;
        int totalEnemyHp=0;
        long incoming=0;
        var targets=new List<Creature>{p.Creature};
        foreach(var enemy in c.Enemies){
            if(!enemy.IsAlive)continue;
            totalEnemyHp+=enemy.CurrentHp+enemy.Block;
            var move=enemy.Monster?.NextMove;
            if(move?.Intents==null)return false;
            foreach(var intent in move.Intents){
                if(intent is AttackIntent atk){
                    int dmg=atk.GetSingleDamage(targets,enemy);
                    incoming+=(long)dmg*Math.Max(1,atk.Repeats);
                }
            }
        }
        return ShouldRejectGambit(false,p.Creature.CurrentHp,p.Creature.Block,(int)Math.Min(int.MaxValue,incoming),totalEnemyHp);
    }
    static void Drawn(bool __runOriginal,Godot.Panel ____frame,Godot.Panel ____cardFrame){
        if(__runOriginal && (____frame?.Visible==true || (GodotObject.IsInstanceValid(____cardFrame) && ____cardFrame.Visible)))claimed=true;
    }
    static void Picked(int[] __1,List<Godot.Panel> ____pickFrames){if(__1?.Length>0 && !discard && ____pickFrames.Any(x=>GodotObject.IsInstanceValid(x)&&x.Visible))claimed=true;}
    // canCancel is Ink's live long-search flag. A normal move or a card
    // selection alone says nothing about whether the whole fight is winnable.
    static bool OfferWinningLine(bool canCancel){
        if(!canCancel || !InkEnabled || discard || board==null || !X.Core.ProgressKnown || !X.Core.ProgressWon ||
           Job is not { IsCompleted:false } || Read<string>("_taskVer")==null || Read<bool>("_nowinNow") ||
           X.Picker.Pending!=null || (X.Pilot.On && Read<bool>("_pilotScreen")))return false;
        var run=X.Reader.Run();
        if(run?.CurrentActIndex!=2 || run.Acts.Count<=2 ||
           board.Encounter?.RoomType!=MegaCrit.Sts2.Core.Rooms.RoomType.Boss)return false;
        var act=run.Acts[2];
        return act.HasSecondBoss && act.SecondBossEncounter?.Id.Entry is { Length:>0 } second &&
               board.Encounter.Id.Entry==second &&
               Read<WeakReference<CombatState>>("_taskFight")?.TryGetTarget(out var fight)==true && fight==board;
    }
    static (string Status,string Action) WinningLineText(bool pilot,bool coop,bool zh,int seconds,int loss){
        if(zh){
            var line=coop?"本机推演找到可赢路线":"已找到通关路线";
            var ask=pilot?"要直接开始吗？":"现在查看建议吗？";
            return ($"{line}，预计掉 {loss} 血。\n{ask}\n已搜索 {seconds} 秒，不操作将继续搜索。",
                pilot?"直接开打 [F3]":"查看当前建议 [F3]");
        }
        var found=coop?"Winning line in local simulation":"Winning line found";
        return ($"{found} (est. {loss} HP lost).\n{(pilot?"Start now?":"See advice now?")}\nSearching for {seconds}s. Wait to keep searching.",
            pilot?"Play now [F3]":"Show advice [F3]");
    }
    static void Panel(bool __0,bool __2,bool __3,Button ____hintBtn,Button ____pilotBtn,Button ____paceBtn,Label ____title,Button ____beamBtn,PanelContainer ____panel,PanelContainer ____growPanel,Button ____setBtn,VBoxContainer ____setBox,Label ____status,Button ____cancelBtn){
        if(!__2 || ____pilotBtn==null || ____paceBtn==null)return;
        bool coop=Coop();
        ____pilotBtn.Visible=____paceBtn.Visible=InkEnabled && !coop;
        if(____title!=null)____title.Text=ModeTitle(coop);
        if(____hintBtn!=null){
            ____hintBtn.Text=ModeButton();
            if(____hintBtn!=modeButton){
                modeButton=____hintBtn;
                modeButton.TooltipText="点击或按 F1 切换打法。SL 优先使用 Ink Spark，NoSL 只用 SpireAdvisor。不会自动读档。";
            }
        }
        if(____hintBtn!=null)ShowTowerControls(____pilotBtn,____hintBtn,coop);
        if(____setBtn!=null)____setBtn.Visible=InkEnabled;
        if(!InkEnabled){
            if(____setBox!=null)____setBox.Visible=false;
            if(____growPanel!=null)____growPanel.Visible=false;
            if(____status!=null)____status.Visible=false;
            if(____cancelBtn!=null)____cancelBtn.Visible=false;
        }
        if(InkEnabled && ____beamBtn!=null && X.Settings.Open){
            ____beamBtn.Text=X.S.T("beam")+currentBeam+" · Auto";
            ____beamBtn.Disabled=true;
        }
        // Ink restores both strings on every frame. Keep its button callback,
        // F3 shortcut and uninterrupted search when the player does nothing.
        if(____status!=null && ____cancelBtn!=null && OfferWinningLine(__3)){
            int seconds=(int)(DateTime.Now-Read<DateTime>("_taskStart")).TotalSeconds;
            int loss=Math.Max(0,Read<int>("_taskHp")-X.Core.ProgressHpEnd);
            (____status.Text,____cancelBtn.Text)=WinningLineText(__0&&!coop,coop,Labels.Chinese,seconds,loss);
        }
        WirePanel(____panel,____title,____growPanel);
        ApplyPanelLayout(____panel,____growPanel);
    }
    static void AfterBuild(PanelContainer ____panel,Label ____title,PanelContainer ____growPanel){
        WirePanel(____panel,____title,____growPanel);
        ApplyPanelLayout(____panel,____growPanel);
    }
    static Vector2 ClampPanel(Vector2 pos,Vector2 size,Vector2 viewport){
        float maxX=Math.Max(0f,viewport.X-size.X);
        float maxY=Math.Max(0f,viewport.Y-size.Y);
        return new Vector2(Math.Clamp(pos.X,0f,maxX),Math.Clamp(pos.Y,0f,maxY));
    }
    static Vector2 DefaultPanelPos(Vector2 size,Vector2 viewport)=>
        ClampPanel(new Vector2(viewport.X-size.X-PanelMargin,PanelDefaultTop),size,viewport);
    static Vector2 ResolvePanelPos(bool custom,Vector2 savedPos,Vector2 size,Vector2 viewport)=>
        custom?ClampPanel(savedPos,size,viewport):DefaultPanelPos(size,viewport);
    static Vector2 ResolveGrowPos(Vector2 panelPos,Vector2 panelSize,Vector2 growSize,Vector2 viewport){
        float rightX=panelPos.X+panelSize.X+GrowGap;
        float rawX=(rightX+growSize.X<=viewport.X)?rightX:(panelPos.X-growSize.X-GrowGap);
        float maxX=Math.Max(0f,viewport.X-growSize.X);
        float maxY=Math.Max(0f,viewport.Y-growSize.Y);
        return new Vector2(Math.Clamp(rawX,0f,maxX),Math.Clamp(panelPos.Y,0f,maxY));
    }
    // Top-level PanelContainers grow with their children but keep their old
    // size when rows disappear. Fit both axes before clamping or docking.
    static Vector2 FitContent(Control panel){
        var required=panel.GetCombinedMinimumSize();
        if(required.X>0f && required.Y>0f && !panel.Size.IsEqualApprox(required))
            panel.ResetSize();
        return panel.Size;
    }
    static void LoadPanelPos(){
        if(panelLoaded)return;
        panelLoaded=true;
        if(string.IsNullOrEmpty(panelConfigPath)||!File.Exists(panelConfigPath))return;
        var node=JsonNode.Parse(File.ReadAllText(panelConfigPath));
        if(node is JsonObject obj && obj["x"] is JsonValue xv && obj["y"] is JsonValue yv &&
           xv.TryGetValue<double>(out double x) && yv.TryGetValue<double>(out double y) &&
           double.IsFinite(x) && double.IsFinite(y)){
            panelSavedPos=new Vector2((float)x,(float)y);
            panelCustom=true;
        }
    }
    static void SavePanelPos(Vector2 pos){
        if(string.IsNullOrEmpty(panelConfigPath))return;
        string dir=Path.GetDirectoryName(panelConfigPath);
        if(!string.IsNullOrEmpty(dir))Directory.CreateDirectory(dir);
        File.WriteAllText(panelConfigPath,new JsonObject{["x"]=pos.X,["y"]=pos.Y}.ToJsonString());
    }
    static void ClearPanelPos(){
        panelCustom=false;
        panelSavedPos=default;
        if(!string.IsNullOrEmpty(panelConfigPath)&&File.Exists(panelConfigPath))File.Delete(panelConfigPath);
    }
    static void PositionGrowPanel(PanelContainer panel,PanelContainer growPanel,Vector2 panelSize,Vector2 viewport){
        if(growPanel==null||!GodotObject.IsInstanceValid(growPanel)||!growPanel.Visible)return;
        growPanel.Position=ResolveGrowPos(panel.Position,panelSize,FitContent(growPanel),viewport);
    }
    static void ApplyPanelLayout(PanelContainer panel,PanelContainer growPanel){
        if(panel==null||!GodotObject.IsInstanceValid(panel)||!panel.IsVisibleInTree())return;
        LoadPanelPos();
        Vector2 vp=panel.GetViewportRect().Size;
        if(vp.X<=0f||vp.Y<=0f)return;
        Vector2 size=FitContent(panel);
        if(size.X<=0f||size.Y<=0f)return;
        if(!panelDragging)panel.Position=ResolvePanelPos(panelCustom,panelSavedPos,size,vp);
        PositionGrowPanel(panel,growPanel,size,vp);
    }
    static void WirePanel(PanelContainer panel,Label title,PanelContainer growPanel){
        if(panel==null||!GodotObject.IsInstanceValid(panel)||wiredPanel==panel)return;
        wiredPanel=panel;
        panelDragging=false;
        panel.MouseFilter=Control.MouseFilterEnum.Stop;
        panel.MouseDefaultCursorShape=Control.CursorShape.Move;
        if(title!=null&&GodotObject.IsInstanceValid(title)){
            title.MouseFilter=Control.MouseFilterEnum.Pass;
            title.MouseDefaultCursorShape=Control.CursorShape.Move;
        }
        panel.GuiInput+=(InputEvent ev)=>{
            if(!GodotObject.IsInstanceValid(panel))return;
            if(ev is InputEventMouseButton mb && mb.ButtonIndex==MouseButton.Left){
                if(mb.Pressed && mb.DoubleClick){
                    panelDragging=false;
                    ClearPanelPos();
                    ApplyPanelLayout(panel,growPanel);
                    panel.AcceptEvent();
                }else if(mb.Pressed){
                    panelDragOffset=panel.GetViewport().GetMousePosition()-panel.Position;
                    panelDragging=true;
                    panel.AcceptEvent();
                }else if(panelDragging){
                    panelDragging=false;
                    Vector2 vp=panel.GetViewportRect().Size;
                    Vector2 size=FitContent(panel);
                    Vector2 clamped=vp.X>0f&&vp.Y>0f?ClampPanel(panel.Position,size,vp):panel.Position;
                    panel.Position=clamped;
                    panelSavedPos=clamped;
                    panelCustom=true;
                    SavePanelPos(clamped);
                    PositionGrowPanel(panel,growPanel,size,vp);
                    panel.AcceptEvent();
                }
            }else if(ev is InputEventMouseMotion && panelDragging){
                Vector2 vp=panel.GetViewportRect().Size;
                Vector2 size=FitContent(panel);
                if(!Input.IsMouseButtonPressed(MouseButton.Left)){
                    panelDragging=false;
                    Vector2 clamped=vp.X>0f&&vp.Y>0f?ClampPanel(panel.Position,size,vp):panel.Position;
                    panel.Position=clamped;
                    panelSavedPos=clamped;
                    panelCustom=true;
                    SavePanelPos(clamped);
                    PositionGrowPanel(panel,growPanel,size,vp);
                    return;
                }
                Vector2 next=panel.GetViewport().GetMousePosition()-panelDragOffset;
                if(vp.X>0f&&vp.Y>0f)next=ClampPanel(next,size,vp);
                panel.Position=next;
                panelSavedPos=next;
                panelCustom=true;
                if(vp.X>0f&&vp.Y>0f)PositionGrowPanel(panel,growPanel,size,vp);
                panel.AcceptEvent();
            }
        };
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
