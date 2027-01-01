using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Nodes;
using SpireAdvisor.Net;
using SpireHost.Obs.Vocab;
namespace AdvisorLink;

// Re-rank only replies that match the original request serial. Never send a synthetic action to the game.
public static partial class Bridge {
    static VocabSet vocabulary;
    static Request pending;
    static bool warned;
    static void SaveFrame(Request __0){ForecastEvent(__0);pending=InkEnabled?__0:null;}
    static void Review(long __0,JsonObject __result){
        RetryError(__0,__result);
        if(!InkEnabled||__result==null||pending==null||pending.Serial!=__0)return;
        var r=pending;pending=null;
        try {
            if(__result["frame_character"]?.ToString()!="IRONCLAD"||__result["model_character"]?.ToString()!="IRONCLAD"||
              __result["ux_guard_event"]!=null||__result["actions"] is not JsonArray actions||actions.Count<2||vocabulary==null)return;
            Rerank(r.Frame,actions,vocabulary);
        } catch(Exception ex){if(!warned){warned=true;Console.WriteLine("[AdvisorLink] Retained model recommendation: "+ex.Message);}}
    }
    // SpireAdvisor v1 OBS: 16 header words, 64 global words, 16 directory entries, optional trailers.
    static int[][] Table(byte[] b,int id){
        int I(int word)=>BitConverter.ToInt32(b,word*4);
        int pos=80+5*Math.Min(id,15);
        for(int k=15;k<id;k++)pos=I(pos+3)/4+I(pos+1)*I(pos+2);
        if(pos+5>b.Length/4 || I(pos)!=id)return [];
        int n=I(pos+1),cols=I(pos+2),offset=I(pos+3);
        if(n<=0||cols<=0||offset<0||offset+(long)n*cols*4>b.Length)return [];
        var rows=new int[n][];
        for(int k=0;k<n;k++){rows[k]=new int[cols];Buffer.BlockCopy(b,offset+4*k*cols,rows[k],0,cols*4);}
        return rows;
    }
    record Move(int Row,int Bit,string Card,int Cost,int Target,int Dmg,int Hits,int Gain,int Loss,double Prior);
    record State(int First,int Used,int Energy,int[] Left,int Block,int Hurt,int Vuln,double Prior,double Score);
    record Result(double Score,bool Won,int Loss,int Damage);
    static readonly HashSet<string> attacks=new("STRIKE_IRONCLAD ANGER BASH BLUDGEON IRON_WAVE TWIN_STRIKE PERFECTED_STRIKE ASHEN_STRIKE BODY_SLAM FEED UPPERCUT MANGLE POMMEL_STRIKE HEADBUTT HEMOKINESIS".Split(' '));
    static readonly HashSet<string> defenses=new("DEFEND_IRONCLAD IRON_WAVE IMPERVIOUS FLAME_BARRIER SHRUG_IT_OFF".Split(' '));
    static readonly string[] unsafePowers="THORNS INTANGIBLE SLIPPERY INVINCIBLE PLATED_ARMOR CURL_UP SHARP_HIDE MALLEABLE ANGRY ENRAGE REBIRTH BUFFER".Split(' ');
    public static void Rerank(byte[] b,JsonArray actions,VocabSet v){
        int G(int k)=>BitConverter.ToInt32(b,64+k*4);
        int who=G(5);
        if(G(0)!=2||who<0||G(3)!=0&&G(4)!=who)return;
        var own=Table(b,0).FirstOrDefault(r=>r[0]==who);
        if(own==null||own[3]==0||own[4]==0||v["character"].Entries[own[1]]!="IRONCLAD")return;
        var turn=Table(b,17).FirstOrDefault(r=>r[0]==own[2]);
        if(turn==null)return;
        int energy=own[10],hp=own[5],block=own[7],incoming=turn[3];
        var creatures=Table(b,3);
        var enemies=Enumerable.Range(0,creatures.Length).Where(i=>creatures[i][0]==3 && creatures[i][8]>0).ToArray();
        var foes=Table(b,18).ToDictionary(r=>r[0]);
        if(enemies.Length==0||enemies.Any(i=>!foes.ContainsKey(i)||(foes[i][4]&30)!=0))return;
        var life=enemies.Select(i=>Math.Max(foes[i][1],creatures[i][4]+creatures[i][7])).ToArray();
        var threats=enemies.Select(i=>Math.Max(0,foes[i][3])).ToArray();
        bool reliable=incoming>=0&&(turn[10]&28)==0&&turn[7]==Math.Max(0,incoming-block)&&threats.Sum()==incoming;
        if(life.Min()<=0)return;
        var powers=Table(b,4).Where(r=>r[2]!=0 && enemies.Contains(r[0])).ToLookup(r=>r[0],r=>v["power"].Entries[r[1]]);
        if(powers.Any(ps=>ps.Any(p=>unsafePowers.Any(x=>p.Contains(x)))))return;
        var vals=new Dictionary<(int,int,string),int>();
        foreach(var r in Table(b,2))if(r[0]==1&&(r[7]&4)==0)vals[(r[1],r[2],v["var_name"].Entries[r[3]])]=r[4];
        var rows=Table(b,15);var cards=Table(b,1);
        int root=(int)actions[0]["row"];
        if(rows[root][1]!=who||rows[root][0] is not (1 or 3))return;
        var moves=new List<Move>();var bits=new Dictionary<int,int>();
        foreach(var a in actions){
            int ix=(int)a["row"];var row=rows[ix];
            if((bool)a["banned"]||row[0]!=3||row[1]!=who||row[2]!=1)continue;
            int k=row[3],target=row[4];var c=cards[k];int cost=c[6];
            if(c[0]!=1||c[1]!=who||cost<0||cost>energy||c[9]>0||(c[7]&5)!=0||c[15]>1||c[12]>1)continue;
            string name=v["card"].Entries[c[4]];
            bool attack=attacks.Contains(name),defend=defenses.Contains(name);
            int j=attack?Array.IndexOf(enemies,target):-1;
            if(!attack&&!defend||attack&&j<0)continue;
            int Val(string key,int fallback=0)=>vals.GetValueOrDefault((k,target,key),vals.GetValueOrDefault((k,-1,key),fallback));
            int dmg=attack?Val("Damage",Val("CalculatedDamage")):0,gain=defend?Val("Block"):0;
            if(attack&&dmg<=0&&name!="BODY_SLAM"||defend&&gain<=0)continue;
            if(!bits.ContainsKey(k))bits[k]=1<<bits.Count;
            moves.Add(new Move(ix,bits[k],name,cost,j,dmg,name=="TWIN_STRIKE"?Math.Max(1,Val("HitCount",2)):1,gain,
                name=="HEMOKINESIS"?Val("HpLoss",2):0,Math.Log(Math.Max(1e-12,(double)a["prob"]))));
        }
        if(moves.Count==0)return;
        var frontier=new List<State>{new(-1,0,energy,life,block,0,0,0,0)};
        var best=new Dictionary<int,Result>();
        var timer=Stopwatch.StartNew();
        for(int depth=0;depth<6&&frontier.Count>0;depth++){
            var next=new Dictionary<(int,int,string,int,int),State>();
            foreach(var s in frontier){
                if(timer.Elapsed.TotalMilliseconds>12)break;
                foreach(var m in moves){
                    int j=m.Target;
                    if((s.Used&m.Bit)!=0||m.Cost>s.Energy||s.Hurt+m.Loss>=hp||j>=0&&s.Left[j]<=0)continue;
                    var left=(int[])s.Left.Clone();int vuln=s.Vuln;
                    if(j>=0){
                        int amount=m.Dmg+(m.Card=="BODY_SLAM"?s.Block-block:0);
                        if((vuln&(1<<j))!=0)amount=amount*3/2;
                        left[j]=Math.Max(0,left[j]-amount*m.Hits);
                        if(m.Card=="BASH"&&!powers[enemies[j]].Any(p=>p is "ARTIFACT_POWER" or "VULNERABLE_POWER"))vuln|=1<<j;
                    }
                    int threat=0,damage=0;
                    for(int i=0;i<life.Length;i++){if(left[i]>0)threat+=threats[i];damage+=life[i]-left[i];}
                    bool win=left.All(x=>x==0);
                    int hurt=s.Hurt+m.Loss,shield=s.Block+m.Gain,loss=hurt+Math.Max(0,threat-shield);
                    double prior=s.Prior+m.Prior*Math.Pow(.35,depth);
                    double score=(win?100000:0)-(loss>=hp?10000:0)-loss*3+damage*.4+prior*.2-(depth+1)*.1;
                    int first=depth==0?m.Row:s.First;
                    if(!best.TryGetValue(first,out var old)||score>old.Score)best[first]=new(score,win,loss,damage);
                    if(win||m.Card is "HEADBUTT" or "POMMEL_STRIKE" or "SHRUG_IT_OFF")continue;
                    var key=(first,s.Used|m.Bit,string.Join(",",left),shield,vuln);
                    if(!next.TryGetValue(key,out var prev)||score>prev.Score)next[key]=new(first,s.Used|m.Bit,s.Energy-m.Cost,left,shield,hurt,vuln,prior,score);
                }
            }
            frontier=next.Values.OrderByDescending(s=>s.Score).Take(40).ToList();
        }
        if(best.Count==0)return;
        var winner=best.MaxBy(k=>k.Value.Score);
        if(winner.Key==root)return;
        var original=rows[root][0]==1?new Result(0,false,Math.Max(0,incoming-block),0):best.GetValueOrDefault(root);
        var w=winner.Value;
        if(w.Won?original?.Won==true:!reliable||original==null||original.Won||w.Loss>=hp||
                (original.Loss<hp&&!(w.Loss<original.Loss&&w.Damage>=original.Damage)))return;
        var sorted=actions.Select(a=>a.DeepClone()).ToList();
        var chosen=sorted.First(a=>(int)a["row"]==winner.Key);
        double z=(double)sorted[0]["logit"]+.5;
        chosen["logit"]=z;sorted.Remove(chosen);sorted.Insert(0,chosen);
        double total=sorted.Where(a=>!(bool)a["banned"]).Sum(a=>Math.Exp((double)a["logit"]-z));
        foreach(var a in sorted){
            double delta=(double)a["logit"]-z;a["delta_logit"]=delta;
            a["prob"]=(bool)a["banned"]?0:Math.Exp(delta)/total;
        }
        actions.Clear();foreach(var a in sorted)actions.Add(a);
    }
}
