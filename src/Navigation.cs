using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Config=ModelConfigData;
namespace TouchLens {
sealed partial class Stages {
    sealed class Hop {
        public int src,dst;
        public string key,name;
        public bool guess,hand;
    }
    readonly Dictionary<int,List<Hop>> graph=new Dictionary<int,List<Hop>>();
    readonly Dictionary<int,string> titles=new Dictionary<int,string>();
    readonly Dictionary<int,List<Hop>> routes=new Dictionary<int,List<Hop>>();
    readonly HashSet<int> visited=new HashSet<int>();
    readonly HashSet<string> hand=new HashSet<string>();
    readonly HashSet<string> blocked=new HashSet<string>();
    readonly Dictionary<int,Dictionary<int,bool>> effect=new Dictionary<int,Dictionary<int,bool>>();
    public List<Destination> Buttons=new List<Destination>();
    public int Going {get;private set;}
    public string Status {get;private set;}
    public int Focus=-1;
    bool dirty=true,pendingManual,manualStep,stable,waiting;
    int step;
    float expires,ready;
    string layout="",pendingName="";
    List<Hop> active;
    static readonly Regex Changes=new Regex(@"^\s*hit_areas\s+(enable|disable)\s+([^\s,;]+)\s*$",RegexOptions.IgnoreCase);
    void ClearMap(){
        graph.Clear();titles.Clear();routes.Clear();visited.Clear();hand.Clear();effect.Clear();
        blocked.Clear();layout="";dirty=true;Stop("阶段记录已重建");
    }
    // Only simulate literal switches with an unambiguous motion. Do not run scripts to explore.
    static Dictionary<int,bool> ReadEffect(Config c,Area a,List<Area> all){
        if(!a.tap||String.IsNullOrWhiteSpace(a.action)||c.motions==null)return null;
        var result=new Dictionary<int,bool>();
        var chain=new HashSet<string>();
        string action=a.action;
        while(!String.IsNullOrWhiteSpace(action)){
            if(chain.Count>=10||!chain.Add(action))return null;
            var parts=action.Split(':');Config.Motion[] choices;
            if(!c.motions.TryGetValue(parts[0],out choices)||choices==null)return null;
            var valid=choices.Where(x=>x!=null&&x.enabled&&(parts.Length==1||x.name==parts[1])).Take(2).ToArray();
            if(valid.Length!=1)return null;
            var m=valid[0];
            foreach(var block in new[]{m.command,m.post_command}){
                if(String.IsNullOrWhiteSpace(block))continue;
                foreach(var line in block.Split(new[]{';','\n','\r',','},StringSplitOptions.RemoveEmptyEntries)){
                    var match=Changes.Match(line);
                    if(!match.Success){
                        if(Regex.IsMatch(line,@"\b(hit_areas|start_mtn|change_model|change_cos|open_url|motions|param_hit|hit_params)\b",RegexOptions.IgnoreCase))return null;
                        continue;
                    }
                    var targets=all.Where(x=>x.name==match.Groups[2].Value).Take(2).ToArray();
                    if(targets.Length!=1)return null;
                    result[targets[0].index]=match.Groups[1].Value.Equals("enable",StringComparison.OrdinalIgnoreCase);
                }
            }
            action=m.next_mtn;
        }
        return result.Count==0?null:result;
    }
    void Visit(Config cfg,List<Area> rows){
        string now=String.Join("\n",rows.Select(Key).ToArray());
        if(now!=layout){
            effect.Clear();layout=now;dirty=true;
            foreach(var a in rows)effect[a.index]=ReadEffect(cfg,a,rows);
        }
        if(!dirty)return;
        dirty=false;visited.Add(Current);
        if(!titles.ContainsKey(Current))titles[Current]=Current==1?"本次起点":"已到访";
        // Compute reachable states from the current controls. Keep destination IDs stable.
        var queue=new Queue<KeyValuePair<int,bool[]>>();
        var done=new HashSet<int>();
        queue.Enqueue(new KeyValuePair<int,bool[]>(Current,rows.Select(a=>a.active).ToArray()));
        int budget=900;
        while(queue.Count>0&&budget>0){
            var item=queue.Dequeue();int src=item.Key;
            if(!done.Add(src))continue;
            var edges=new List<Hop>();graph[src]=edges;
            for(int i=0;i<rows.Count;i++){
                if(!item.Value[i])continue;
                Area area=rows[i];string key=Key(area),id=src+"/"+key;
                HashSet<int> observed;int dst;bool guess=false;
                if(blocked.Contains(id))continue;
                if(seen.TryGetValue(id,out observed)){
                    if(observed.Count!=1)continue;
                    dst=observed.First();
                }else{
                    Dictionary<int,bool> updates;
                    if(!effect.TryGetValue(i,out updates)||updates==null||budget--<=0)continue;
                    var mask=(bool[])item.Value.Clone();
                    foreach(var u in updates)mask[u.Key]=u.Value;
                    if(!mask.Any(x=>x)||mask.SequenceEqual(item.Value))continue;
                    string dest=String.Join("\n",rows.Where((x,j)=>mask[j]).Select(Key).ToArray());
                    if(!known.TryGetValue(dest,out dst)){
                        if(known.Count>=64)continue;
                        dst=known.Count+1;known[dest]=dst;
                    }
                    if(!done.Contains(dst))queue.Enqueue(new KeyValuePair<int,bool[]>(dst,mask));
                    guess=true;
                }
                if(src==dst)continue;
                if(!titles.ContainsKey(dst))titles[dst]=area.name??"入口";
                edges.Add(new Hop{src=src,dst=dst,name=area.name,key=key,guess=guess,hand=hand.Contains(id)||!area.tap});
            }
        }
        // Prefer proven paths, then paths requiring fewer manual gestures, then shorter paths.
        routes.Clear();routes[Current]=new List<Hop>();
        var cost=new Dictionary<int,int>{{Current,0}};
        var open=new HashSet<int>{Current};
        while(open.Count>0){
            int n=open.OrderBy(x=>cost[x]).ThenBy(x=>x).First();open.Remove(n);
            List<Hop> edges;if(!graph.TryGetValue(n,out edges))continue;
            foreach(var h in edges){
                string id=n+"/"+h.key;
                HashSet<int> targets;
                if(blocked.Contains(id)||(seen.TryGetValue(id,out targets)&&(targets.Count!=1||!targets.Contains(h.dst))))continue;
                int value=cost[n]+1+(h.guess?20000:0)+(h.hand?130:0);
                if(cost.ContainsKey(h.dst)&&cost[h.dst]<=value)continue;
                cost[h.dst]=value;routes[h.dst]=new List<Hop>(routes[n]){h};open.Add(h.dst);
            }
        }
        Buttons=new List<Destination>();
        foreach(var id in titles.Keys.OrderBy(x=>x)){
            List<Hop> route;bool can=routes.TryGetValue(id,out route)&&id!=Current;
            if(!can&&!visited.Contains(id))continue;
            var b=new Destination{id=id,label=titles[id],available=can,predicted=!visited.Contains(id)};
            if(can){
                b.steps=route.Count;b.manual=route.Any(h=>h.hand);b.predicted=route.Any(h=>h.guess);
                b.via=route[0].name;
                b.path="S"+Current+String.Concat(route.Select(h=>" → S"+h.dst).ToArray());
            }else b.path=id==Current?"当前阶段":"没有记录到从这里出发的单一去向";
            Buttons.Add(b);
        }
    }
    public string Begin(int target,float now){
        if(Going!=0)return "正在导航，请先取消";
        if(target==Current)return "已在 S"+target;
        List<Hop> r;
        if(!stable||!routes.TryGetValue(target,out r)||r.Count==0)return "当前无法前往，等待触点稳定";
        active=new List<Hop>(r);Going=target;step=0;ready=now;waiting=manualStep=false;
        Focus=-1;pending="";expires=now+15;
        return Status="准备前往 S"+target+" · "+r.Count+" 步";
    }
    public string Stop(string reason){
        Going=0;active=null;manualStep=waiting=false;Focus=-1;pending="";
        return Status=reason;
    }
    public Area Advance(List<Area> rows,float now,bool paused,bool transitioning=false){
        if(Going==0)return null;
        var hop=active[step];
        if(paused){Stop("已暂停，导航停止");return null;}
        if(now>expires){
            if(waiting&&!manualStep&&hop.guess){blocked.Add(hop.src+"/"+hop.key);dirty=true;}
            Stop("等待超时，停在 S"+Current);return null;
        }
        if(!stable||now<ready)return null;
        if(waiting){
            if(Current==hop.src)return null;
            if(Current!=hop.dst){Stop("去向有变，停在 S"+Current);return null;}
            if(++step>=active.Count){Stop("已到达 S"+Current);return null;}
            ready=now+.65f;expires=now+15;manualStep=waiting=false;Focus=-1;
            Status="已到 S"+Current+" · 等待下一步";return null;
        }
        if(Current!=hop.src||blocked.Contains(hop.src+"/"+hop.key)){Stop("阶段变化，已停止");return null;}
        if(step>0&&transitioning&&now-ready<8f){Status="已到 S"+Current+" · 等待过渡动画";return null;}
        Area a=rows.FirstOrDefault(x=>x.active&&Key(x)==hop.key);
        if(a==null){Stop("入口不可用，已停止");return null;}
        Focus=a.index;waiting=true;manualStep=hop.hand||!a.tap||String.IsNullOrEmpty(a.action);
        expires=now+(manualStep?35:12);
        string prefix=(step+1)+"/"+active.Count+"  S"+hop.src+" → S"+hop.dst;
        if(manualStep){Status=prefix+"  请在 #"+(a.index+1)+" "+a.kind;return null;}
        Status=prefix+"  "+a.name;Note(a,now);return a;
    }
}
}
