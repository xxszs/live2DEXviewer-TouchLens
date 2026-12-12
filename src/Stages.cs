using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Config=ModelConfigData;

namespace TouchLens {
// Local observations are keyed by the available gestures, never by file names or frame numbers.
// Nothing in the model is executed during a scan.
sealed partial class Stages {
    readonly Dictionary<string,int> known=new Dictionary<string,int>();
    readonly Dictionary<string,HashSet<int>> seen=new Dictionary<string,HashSet<int>>();
    readonly List<int> path=new List<int>();
    readonly Dictionary<string,Hint> hints=new Dictionary<string,Hint>();
    string pending="",candidate="";
    float deadline,since;
    int from;
    public int Current {get;private set;}
    class Hint {public int sign;public string reason="";}
    static readonly Regex Back=new Regex(@"返回|回到|回退|上一步|上一阶段|上一个|后退|还原|復帰|戻[るす]?|もどる|前へ|(?:^|[^a-z])(back|prev(?:ious)?|return|reset|undo)(?:[^a-z]|$)",RegexOptions.IgnoreCase);
    static readonly Regex Forward=new Regex(@"前进|下一步|下一阶段|下一个|进入下一|進む|次へ|次の|(?:^|[^a-z])(next|forward|advance|continue)(?:[^a-z]|$)",RegexOptions.IgnoreCase);
    static readonly Regex Toggle=new Regex(@"(?:^|[;\s,])(hit_areas|param_hit|hit_params|motions)\s+(enable|disable)\s+([^\s,;]+)",RegexOptions.IgnoreCase);
    static readonly Regex Start=new Regex(@"(?:^|[;\s,])start_mtn\s+([^\s,;]+)",RegexOptions.IgnoreCase);
    static string Key(Area a){return a.index+"|"+a.name+"|"+a.kind+"|"+a.action;}
    static void Add(List<string> list,string s){if(!String.IsNullOrWhiteSpace(s)&&!list.Contains(s))list.Add(s);}
    public void Note(Area a,float now,bool physical=false){
        if(a==null||!a.active||Current==0)return;
        pending=Key(a);pendingName=a.name;from=Current;deadline=now+12f;
        pendingManual=!a.tap||(physical&&(a.drag||a.kind!="点击"));
        if(Going!=0&&physical&&(!manualStep||active[step].key!=pending))Stop("手动操作，导航已停止");
    }
    public void Cancel(){pending="";}
    static int Label(string name){
        string value=Regex.Replace(name??"","([a-z])([A-Z])","$1 $2");
        bool back=Back.IsMatch(value),forward=Forward.IsMatch(value);
        return back==forward?0:back?-1:1;
    }
    static Hint Explain(Config c,Area a,Config.HitArea h){
        var refs=new List<string>();var notes=new List<string>();
        Add(refs,a.action);
        if(h!=null){
            Add(refs,h.down_mtn);Add(refs,h.up_mtn);Add(refs,h.enter_mtn);Add(refs,h.exit_mtn);
            var pc=c.controllers==null?null:c.controllers.param_hit;
            var ps=pc==null?c.hit_params:pc.enabled?pc.items:null;
            if(ps!=null)foreach(var p in ps)if(p!=null&&p.enabled&&String.Equals(p.hit_area,h.name,StringComparison.OrdinalIgnoreCase)){
                Add(refs,p.begin_mtn);Add(refs,p.end_mtn);Add(refs,p.max_mtn);Add(refs,p.min_mtn);
            }
        }
        int sign=Label(a.name);
        bool ambiguous=false;
        for(int i=0;i<refs.Count&&i<16;i++){
            string key=refs[i]; int k=Label(key);
            if(k!=0){if(sign!=0&&sign!=k)ambiguous=true;else sign=k;}
            var id=key.Split(':');Config.Motion[] group;
            if(c.motions==null||!c.motions.TryGetValue(id[0],out group)||group==null)continue;
            foreach(var m in group){
                if(m==null||!m.enabled||(id.Length>1&&id[1]!=m.name))continue;
                int label=Label(m.name);
                if(label!=0){if(sign!=0&&sign!=label)ambiguous=true;else sign=label;}
                if(!String.IsNullOrWhiteSpace(m.pre_mtn))Add(notes,"需先 "+m.pre_mtn);
                if(!String.IsNullOrWhiteSpace(m.next_mtn)){Add(notes,"接播 "+m.next_mtn);Add(refs,m.next_mtn);}
                foreach(string commands in new[]{m.command,m.post_command}){
                    if(String.IsNullOrEmpty(commands))continue;
                    foreach(Match mt in Toggle.Matches(commands)){
                        string what=mt.Groups[1].Value=="hit_areas"?"区域":mt.Groups[1].Value=="motions"?"动作":"手势";
                        Add(notes,(mt.Groups[2].Value.ToLowerInvariant()=="enable"?"开启":"关闭")+what+" "+mt.Groups[3].Value);
                    }
                    foreach(Match mt in Start.Matches(commands)){
                        Add(notes,"调用 "+mt.Groups[1].Value);Add(refs,mt.Groups[1].Value);
                    }
                }
            }
        }
        if(ambiguous)sign=0;
        var hint=new Hint{sign=sign,reason=String.Join(" · ",notes.Take(5).ToArray())};
        if(sign!=0)hint.reason="名称提示"+(hint.reason!=""?" · "+hint.reason:"");
        return hint;
    }
    public void Scan(Config cfg,Config.HitArea[] hits,List<Area> rows,float now){
        string state=String.Join("\n",rows.Where(a=>a.active).Select(Key).ToArray());
        if(now>deadline)pending="";
        if(candidate!=state){candidate=state;since=now;}
        int n;
        // An animation often hides all hotspots while playing. Do not consume its
        // pending edge until the next interactive configuration is stable.
        if(Current==0||now-since>=.22f&&(pending==""||rows.Any(a=>a.active&&a.index<(hits==null?0:hits.Length)))){
            if(!known.TryGetValue(state,out n)){
                if(known.Count>=128){known.Clear();seen.Clear();path.Clear();Current=0;pending="";ClearMap();}
                n=known.Count+1;known[state]=n;
            }
            if(Current!=n){
                if(pending!=""&&from==Current){
                    string edge=Current+"/"+pending;
                    HashSet<int> dest;
                    if(!seen.TryGetValue(edge,out dest))seen[edge]=dest=new HashSet<int>();
                    dest.Add(n);
                    if(pendingManual)hand.Add(edge);else hand.Remove(edge);
                    blocked.Remove(edge);
                    if(!titles.ContainsKey(n))titles[n]=pendingName;
                    List<Hop> links;
                    if(!graph.TryGetValue(Current,out links))graph[Current]=links=new List<Hop>();
                    links.RemoveAll(hop=>hop.key==pending);
                    if(dest.Count==1)links.Add(new Hop{src=Current,dst=n,key=pending,name=pendingName,hand=pendingManual});
                }
                pending="";int last=path.LastIndexOf(n);
                if(last>=0)path.RemoveRange(last+1,path.Count-last-1);else path.Add(n);
                Current=n;
                dirty=true;
            }
        }
        if(known.TryGetValue(state,out n)&&n==Current){
            stable=true;
            Visit(cfg,rows);
        }else stable=false;
        foreach(var a in rows){
            if(!a.active)continue;
            var h=hits!=null&&a.index<hits.Length?hits[a.index]:null;
            string key=Key(a);
            Hint hint;
            if(!hints.TryGetValue(key,out hint))hints[key]=hint=Explain(cfg,a,h);
            a.evidence=hint.reason;
            HashSet<int> targets;
            if(seen.TryGetValue(Current+"/"+key,out targets)){
                int dst=targets.First();
                a.direction=targets.Count==1?(path.Contains(dst)?-1:1):2;
                a.route=targets.Count==1?(a.direction<0?"返回 S":"前往 S")+dst:"多个去向";
                a.evidence="曾到 "+String.Join(" / ",targets.Select(x=>"S"+x).ToArray())+(hint.reason==""?"":" · "+hint.reason);
            }else if(hint.sign!=0){
                a.direction=hint.sign;a.route=hint.sign>0?"前进 ?":"返回 ?";
            }else if(hint.reason!=""){a.direction=2;a.route="有关联";}
        }
    }
}
}
