using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Newtonsoft.Json;
using Config=ModelConfigData;
using Hit=ModelConfigData.HitArea;
namespace TouchLens {
public static class Entry {
    public static void Boot(){
        try {
#if TEST
            Tests.Run(); Application.Quit();
#else
            var go=new GameObject("TouchLens");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<Lens>();
            go.AddComponent<EarlyClick>().lens=go.GetComponent<Lens>();
#endif
        } catch(Exception e){ Debug.LogError("TouchLens: "+e); }
    }
}
static class R {
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.DeclaredOnly;
    static Dictionary<Type,Dictionary<string,MemberInfo>> cache=new Dictionary<Type,Dictionary<string,MemberInfo>>();
    static MemberInfo Member(object o,string key){
        Type t=o.GetType();
        Dictionary<string,MemberInfo> map;
        if(!cache.TryGetValue(t,out map))cache[t]=map=new Dictionary<string,MemberInfo>();
        MemberInfo m;
        if(!map.TryGetValue(key,out m)){
            for(;t!=null;t=t.BaseType){
                m=(MemberInfo)t.GetField(key,Flags)??t.GetProperty(key,Flags);
                if(m!=null)break;
            }
            map[key]=m;
        }
        return m;
    }
    public static object Get(object o,string key){
        if(o==null)return null;
        MemberInfo m=Member(o,key);
        if(m is FieldInfo)return ((FieldInfo)m).GetValue(o);
        return m==null?null:((PropertyInfo)m).GetValue(o,null);
    }
    public static object OfType(object o,Type type){
        if(o!=null)for(Type t=o.GetType();t!=null;t=t.BaseType)
            foreach(var f in t.GetFields(Flags))if(type.IsAssignableFrom(f.FieldType))return f.GetValue(o);
        return null;
    }
    public static float Num(object o,string key){return Convert.ToSingle(Get(o,key));}
    public static void Set(object o,string key,float v){Assign(o,key,v);}
    public static void Assign(object o,string key,object v){
        var m=Member(o,key);
        if(m is FieldInfo)((FieldInfo)m).SetValue(o,v);
        else if(m is PropertyInfo)((PropertyInfo)m).SetValue(o,v,null);
        else throw new MissingMemberException(key);
    }
}
static class Catalog {
    static void Add(List<string> a,string v){if(!String.IsNullOrWhiteSpace(v)&&!a.Contains(v))a.Add(v);}
    static void Link(List<string> details, string label,string value){if(!String.IsNullOrWhiteSpace(value))Add(details,label+" "+value);}
    static string Tap(Config c,string name){
        if(c.motions==null)return "";
        string id=("tap"+name).Replace("_","").ToLowerInvariant();
        foreach(var kv in c.motions){
            if(kv.Key.Replace("_","").ToLowerInvariant().Split('#')[0]==id&&kv.Value!=null&&kv.Value.Any(x=>x!=null&&x.enabled))return kv.Key;
        }
        return "";
    }
    public static List<Area> Read(Config c,Hit[] hits){
        var rows=new List<Area>();
        var ctrl=c.controllers==null?null:c.controllers.param_hit;
        var pars=ctrl==null?c.hit_params:(ctrl.enabled?ctrl.items:null);
        string common=Tap(c,"");
        int index=0;
        foreach(var h in hits??new Hit[0]){
            if(h==null)continue;
            Area a=new Area{index=index++,name=String.IsNullOrEmpty(h.name)?h.id:h.name,active=h.enabled,order=h.order};
            var kinds=new List<string>();var links=new List<string>();
            a.action=String.IsNullOrWhiteSpace(h.motion)?Tap(c,h.name):h.motion;
            if(!String.IsNullOrEmpty(a.action)){Add(kinds,"点击");a.tap=true;Link(links,"点击",a.action);}
            if(!String.IsNullOrEmpty(h.down_mtn)){Add(kinds,"按下");Link(links,"按下",h.down_mtn);}
            if(!String.IsNullOrEmpty(h.up_mtn)){Add(kinds,"松开");Link(links,"松开",h.up_mtn);}
            if(!String.IsNullOrEmpty(h.enter_mtn)||!String.IsNullOrEmpty(h.exit_mtn)){
                Add(kinds,"移入/出");Link(links,"进入",h.enter_mtn);Link(links,"离开",h.exit_mtn);
            }
            if(pars!=null)foreach(var p in pars){
                if(p==null||!p.enabled||!String.Equals(p.hit_area,h.name,StringComparison.OrdinalIgnoreCase))continue;
                string dir=p.axis==1?"纵向":"横向";
                Add(kinds,p.type==2?"长按":p.type==1?dir+"抚摸":p.type==0?dir+"滑动":"参数交互");
                if(p.type<2)a.drag=true;
                Link(links,"开始",p.begin_mtn);Link(links,"最小",p.min_mtn);Link(links,"最大",p.max_mtn);Link(links,"松开",p.end_mtn);
                if(p.lock_param)Add(links,"松开后保持");
            }
            if(kinds.Count==0)Add(kinds,"未标手势");
            a.kind=String.Join(" · ",kinds.ToArray());
            a.detail=string.Join("  /  ",links.ToArray());
            if(a.detail=="")a.detail="区域 ID  "+h.id;
            rows.Add(a);
        }
        if(common!="")rows.Add(new Area{index=index,name="模型通用",kind="点击",tap=true,action=common,detail="未命中专用区域时的通用动作  "+common,active=true});
        return rows;
    }
}
class Playback {
    public object clip;
    public int layer;
    public bool spine;
    public string title;
    public float duration,original,last;
    public object animation;
    float stamp,limit,at,prevRate=1;
    object timer;
    bool armed;
    bool changed;
    public string SpeedKey { get{return spine?"TimeScale":"FIHLNLBDHGC";} }
    public string TimeKey { get{return spine?"TrackTime":"<NLFEPJCDJMO>k__BackingField";} }
    public float Position {get{return R.Num(clip,TimeKey);} }
    public Playback(object item,int n,bool isSpine){
        clip=item;layer=n;spine=isSpine;
        object anim=spine?R.Get(item,"Animation"):item;
        animation=anim;
        title=Convert.ToString(R.Get(anim,spine?"Name":"CPJIGKCGJGJ"));
        duration=spine?R.Num(item,"AnimationEnd")-R.Num(item,"AnimationStart"):R.Num(item,"<MNGANPJADDI>k__BackingField");
        if(spine&&duration<=0)duration=R.Num(anim,"Duration");
        original=last=R.Num(clip,SpeedKey);
    }
    public void Rate(float v){
        float now=R.Num(clip,SpeedKey);
        if(Math.Abs(now-last)>0.0001f)original=now;
        last=original*v;
        if(Math.Abs(now-last)>0.00001f)R.Set(clip,SpeedKey,last);
        changed=v!=1;
    }
    public void Restore(){if(changed)Rate(1);}
    // A timed motion uses a real-time deadline in addition to clip time. Advance its
    // elapsed time for the interval just played, keeping loop transitions in host code.
    public void Sync(object mgr,float now,float nextRate){
        if(mgr==null||title=="<empty>"||original<=0){armed=false;return;}
        float seconds=R.Num(mgr,"MHDNBNEFKAE");
        if(seconds<=0||true.Equals(R.Get(mgr,"<KLDJLIKPFJC>k__BackingField"))){armed=false;return;}
        float start=R.Num(mgr,"AFBFGDPCMHJ"), dt=now-at;
        if(armed&&ReferenceEquals(timer,mgr)&&seconds==limit&&start==stamp&&dt>0&&dt<.4f&&prevRate!=1){
            float elapsed=now-start;
            if(elapsed>=0&&elapsed<seconds){
                start=now-Mathf.Clamp(elapsed+dt*(prevRate-1),0,seconds);
                R.Set(mgr,"AFBFGDPCMHJ",start);
            }
        }
        at=now;stamp=start;prevRate=nextRate;limit=seconds;timer=mgr;armed=true;
    }
    public float LocalTime(){
        float pos=Position;
        if(spine&&duration>0&&true.Equals(R.Get(clip,"Loop")))pos%=duration;
        return Mathf.Clamp(pos,0,Math.Max(0,duration));
    }
    public void Seek(float seconds){if(duration>0)R.Set(clip,TimeKey,Mathf.Clamp(seconds,0,Math.Max(0,duration-0.0001f)));}
    public Track Info(){return new Track{layer=layer,title=title,time=LocalTime(),duration=duration};}
}
partial class Player {
    object owner;
    public SortedDictionary<int,Playback> tracks=new SortedDictionary<int,Playback>();
    object state;
    MethodInfo current;
    Array layers;
    public string engine="未识别";
    public void Clear(){foreach(var p in tracks.Values)p.Restore(); tracks.Clear();state=null;layers=null;current=null;owner=null;}
    public void Bind(object model){
        Clear();owner=model;
        var spine=R.OfType(model,typeof(SpineModelBase));
        if(spine!=null){
            engine=spine.GetType().Name.Replace("SpineModel","Spine ").Replace("_",".");
            var f=spine.GetType().GetFields(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).FirstOrDefault(x=>x.FieldType.Name=="SkeletonAnimation");
            if(f!=null){var sk=f.GetValue(spine); ConnectSpine(R.Get(sk,"state")??R.Get(sk,"AnimationState"));}
        } else {
            var c=R.OfType(model,typeof(Live2DAnimatorController));
            engine=c==null?"旧版模型":"Live2D";
            layers=R.Get(R.Get(c,"HBMNBJDMIOH"),"CIDOAOFDMOA") as Array;
        }
    }
    public void ConnectSpine(object s){state=s;if(s!=null)current=s.GetType().GetMethod("GetCurrent",new Type[]{typeof(int)});}
    public bool Ready {get{return current!=null||layers!=null;}}
    // The host stores the logical motion group separately from the low-level animation name.
    static object MotionAt(object owner,int layer){
        var managers=R.Get(owner,"LABCBKBCPEE") as IEnumerable;
        if(managers!=null)foreach(object item in managers)
            if(item!=null&&Equals(R.Get(item,"LCFOODHOPME"),layer))return item;
        return null;
    }
    public string Waiting(int layer,Live2DAudioSource audio,bool recover){
        int released=0;bool sound=false;string status="";
        foreach(var p in tracks.Values){
            if(layer>=0&&p.layer!=layer)continue;
            var m=MotionAt(owner,p.layer);
            if(m==null||p.title=="<empty>"||true.Equals(R.Get(m,"<KLDJLIKPFJC>k__BackingField")))continue;
            float sec=R.Num(m,"MHDNBNEFKAE");
            bool done=true.Equals(R.Get(m,"<KNILHIIDJNO>k__BackingField"))||
                (p.duration>0&&p.Position>=p.duration&&!(p.spine&&true.Equals(R.Get(p.clip,"Loop"))));
            if(!done)continue;
            if(sec>0){
                float left=sec-(Time.realtimeSinceStartup-R.Num(m,"AFBFGDPCMHJ"));
                if(left>0){
                    status="等待计时 "+left.ToString("0.0")+" s";
                    if(recover){R.Set(m,"AFBFGDPCMHJ",Time.realtimeSinceStartup-sec-.01f);released++;}
                }
            }else if(audio!=null){
                int ch=Convert.ToInt32(R.Get(m,"OMCDMNCGBCO"));
                if(ch>=0&&ch<=2&&audio.IsPlaying(ch)){sound=true;status="等待语音";}
            }
        }
        if(!recover)return status;
        if(sound){audio.Stop();released++;}
        return released>0?"已解除等待，交给模型接播":"已恢复原速，未发现等待";
    }
    public string End(BHNCAHBOMMP owner,Config cfg,int layer){
        int ended=0,failed=0; bool baseStopped=false,hasIdle=false;
        foreach(var p in tracks.Values.ToArray()){
            if(layer>=0&&p.layer!=layer)continue;
            if(p.title=="<empty>")continue;
            object manager=MotionAt(owner,p.layer);
            string group=Convert.ToString(R.Get(R.Get(manager,"EKIEMGHAJGO"),"JHOMGIMPMFI"));
            if(layer<0&&(group.Split('#')[0].Equals("idle",StringComparison.OrdinalIgnoreCase)||
                    (group==""&&p.title.Equals("idle",StringComparison.OrdinalIgnoreCase)))){
                hasIdle=true;continue;
            }
            try{
                p.Restore();
                if(manager!=null&&R.Get(manager,"MJPNJGNNBIJ")!=null){
                    owner.OJAAMBIANPA(p.layer);
                }else if(p.spine){
                    var host=R.OfType(owner,typeof(SpineModelBase)) as SpineModelBase;
                    if(host==null){failed++;continue;}
                    host.StopAnimation(p.layer);
                }else{
                    var live=R.OfType(owner,typeof(Live2DAnimatorController)) as Live2DAnimatorController;
                    if(live==null||String.IsNullOrEmpty(p.title)||live.GetClipData(p.title)==null){failed++;continue;}
                    live.Stop(p.title);
                }
                ended++;baseStopped|=p.layer==0;
            }catch(Exception ex){failed++;Debug.LogWarning("TouchLens stop: "+ex.GetBaseException().Message);}
        }
        if(ended==0)return failed>0?"该轨道暂不支持结束":hasIdle?"当前为待机":"没有可结束的动画";
        if(baseStopped&&cfg!=null&&cfg.motions!=null){
            var idle=cfg.motions.FirstOrDefault(k=>k.Key.Equals("idle",StringComparison.OrdinalIgnoreCase)&&
                k.Value!=null&&k.Value.Any(x=>x!=null&&x.enabled));
            if(idle.Key!=null)try{owner.JPCPIPNNFHM(idle.Key,2);}catch{Debug.LogWarning("TouchLens: idle unavailable");}
        }
        return failed>0?"已结束 "+ended+" 轨，另有 "+failed+" 轨未结束":"已结束 "+ended+" 条动画轨道";
    }
    public void Tick(int layer,float speed){
        int count=0;
        if(current!=null){
            object ts=R.Get(state,"Tracks")??R.Get(state,"tracks");
            count=ts==null?12:Math.Min(128,Convert.ToInt32(R.Get(ts,"Count")??R.Get(ts,"Length")??12));
        }else if(layers!=null)count=layers.Length;
        int top=tracks.Count==0?0:tracks.Keys.Last()+1;
        for(int i=0;i<Math.Max(count,top);i++){
            object clip=i>=count?null:current!=null?current.Invoke(state,new object[]{i}):R.Get(layers.GetValue(i),"KAKLIGEONON");
            Playback old;
            if(tracks.TryGetValue(i,out old)&&(!ReferenceEquals(clip,old.clip)||
                (old.spine&&!ReferenceEquals(old.animation,R.Get(clip,"Animation"))))){
                if(!old.spine||ReferenceEquals(old.animation,R.Get(old.clip,"Animation")))old.Restore();
                tracks.Remove(i);
            }
            if(clip==null)continue;
            Playback p;
            if(!tracks.TryGetValue(i,out p))tracks[i]=p=new Playback(clip,i,current!=null);
            float rate=layer<0||i==layer?speed:1;
            if(p.title=="<empty>")rate=1;
            if(rate>1&&p.duration>0&&p.Position>=p.duration&&(!p.spine||!true.Equals(R.Get(p.clip,"Loop"))))rate=1;
            if(rate!=1||p.last!=p.original)p.Sync(MotionAt(owner,i),Time.realtimeSinceStartup,rate);
            p.Rate(rate);
        }
    }
}
class Marker {
    public Collider box;
    public Renderer mesh;
    public Rect rect;
    public int index;
    public bool seen;
    public Rect Button(bool pressed){
        float size=pressed?26f:30f;
        return new Rect(rect.center.x-size/2,rect.center.y-size/2,size,size);
    }
    public bool ContainsButton(Vector2 mouse){
        return seen&&(mouse-rect.center).sqrMagnitude<=225;
    }
    public bool Locate(Camera cam,Ray ray,Vector2 mouse){
        seen=false; Bounds b;
        if(box!=null){if(!box.enabled||!box.gameObject.activeInHierarchy)return false;b=box.bounds;}
        else if(mesh!=null){if(!mesh.gameObject.activeInHierarchy)return false;b=mesh.bounds;}
        else return false;
        Vector3 p=cam.WorldToScreenPoint(b.min),q=cam.WorldToScreenPoint(b.max);
        if(p.z<0&&q.z<0)return false;
        rect=Rect.MinMaxRect(Mathf.Min(p.x,q.x),Screen.height-Mathf.Max(p.y,q.y),Mathf.Max(p.x,q.x),Screen.height-Mathf.Min(p.y,q.y));
        seen=rect.width>0&&rect.height>0;
        RaycastHit h;
        return box!=null?box.Raycast(ray,out h,100000):rect.Contains(mouse);
    }
    public static List<Marker> Find(object model,Hit[] hits){
        var ms=new List<Marker>(); if(hits==null)return ms;
        var pairs=R.Get(model,"HMIGHPHIBOH") as IEnumerable;
        if(pairs!=null)foreach(object p in pairs){
            var h=R.Get(p,"Key") as Hit;object v=R.Get(p,"Value");
            if(h==null||v==null)continue;
            int ix=Array.FindIndex(hits,x=>x==h||x!=null&&x.name==h.name&&x.id==h.id);
            if(ix<0)continue;
            var m=new Marker{index=ix,box=v as Collider};
            if(m.box==null){
                var cd=R.Get(v,"<ACPEDMCOHGE>k__BackingField") as Component;
                if(cd!=null)m.mesh=cd.GetComponent<Renderer>();
            }
            if(m.box!=null||m.mesh!=null)ms.Add(m);
        }
        return ms;
    }
}
partial class Lens : MonoBehaviour {
    Channel bus; Request cmd=new Request(); Snapshot snap=new Snapshot(); Player player=new Player();
    Stages stages=new Stages();
    int readVersion,remoteRevision;
    bool remote;
    Live2DModelProxy proxy; BHNCAHBOMMP model; Config config;
    Hit[] hits; List<Marker> markers=new List<Marker>();
    bool before,wasDown,dragged,edgePress; int start=-1,session,ack,token;Vector2 down;
    string pressTarget;
    float readAt,sendAt,rescanAt,lastGood,downAt; GUIStyle badge;
    static int Clock(){return unchecked((int)(DateTime.UtcNow.Ticks/10000));}
    void Awake(){
        try{
#if TEST
            bus=new Channel("SceneTest");
#else
            bus=new Channel();
#endif
            Debug.Log("TouchLens ready");
            snap.notice="扩展已加载，正在等待场景";Send();
        }catch(Exception e){Debug.LogWarning("TouchLens external panel unavailable: "+e.Message);if(bus!=null)bus.Dispose();bus=null;}
    }
    void ResetModel(){
        history.Clear();pressState=earlyState=null;historyId++;
        player.Clear();
        if(proxy!=null)try{Show(before);}catch{}
        proxy=null;model=null;config=null;markers.Clear();wasDown=false;start=-1;
        snap=new Snapshot();rescanAt=0;token++;stages=new Stages();page=0;pressedKey=-1;moving=false;
    }
    void Show(bool v){if(proxy.GNMEJEJPEKB==v)return;proxy.GNMEJEJPEKB=v;proxy.OnShowHitAreasChanged();}
    void OnDestroy(){ResetModel();if(bus!=null)bus.Dispose();if(sourceFont!=null)Destroy(sourceFont);}
    public void LateUpdate(){
        float now=Time.realtimeSinceStartup;
        try {
            if(readAt==0)Debug.Log("TouchLens update");
            if(bus!=null&&now>=readAt){
                readAt=now+0.032f;
                int version=bus.Version(true);
                string message=version==readVersion?null:bus.Read(true);
                if(message!=null){
                    readVersion=version;
                    Request r=JsonConvert.DeserializeObject<Request>(message);
                    if(r!=null&&r.pid>0&&Math.Abs((long)unchecked(Clock()-r.stamp))<2200){
                        if(session!=r.pid){
                            session=r.pid;ack=r.seq;remoteRevision=r.revision;
                            if(proxy==null)cmd=r;
                            else{cmd.seq=ack;cmd.revision=remoteRevision;}
                        }else if(r.revision!=remoteRevision||r.seq!=ack){cmd=r;remoteRevision=r.revision;}
                        remote=true;lastGood=now;
                    }else{remote=false;session=0;}
                }
            }
            if(remote&&now-lastGood>2.4f){remote=false;session=0;}
            if(now>=rescanAt||cmd.slot>=0&&cmd.slot!=snap.slot&&snap.slots.Contains(cmd.slot)){
                RefreshModel();rescanAt=now+(stages.Going>0?.14f:.32f);
            }
            if(proxy!=null&&model==proxy.BGFIEPDGCKO&&model!=null){
                Show(cmd.display==1);
                player.Tick(cmd.layer,cmd.paused?0:Mathf.Clamp(cmd.speed,25,400)/100f);
                bool overDock=DockInput(now);
                Pointing(now,overDock);
                earlyState=null;
                if(cmd.seq!=ack){ack=cmd.seq;if(cmd.token==snap.token)ActionRequest();}
                if(stages.Going>0&&now>=routeTick){
                    routeTick=now+.08f;
                    int oldFocus=stages.Focus;
                    bool transitioning=player.tracks.Values.Any(p=>p.duration>0&&p.Position<p.duration-.04f&&
                        p.title!="<empty>"&&!(p.spine&&true.Equals(R.Get(p.clip,"Loop"))));
                    var next=stages.Advance(snap.areas,now,cmd.paused,transitioning);
                    if(stages.Focus>=0&&oldFocus!=stages.Focus){cmd.selected=stages.Focus;if(cmd.display==2)cmd.display=0;}
                    if(next!=null){
                        try{model.JPCPIPNNFHM(next.action,2);}
                        catch{stages.Stop("动作不可用，已停止");}
                    }
                    if(stages.Going==0){Notify(stages.Status);cmd.selected=-1;}
                }
            }else if(model!=null)ResetModel();
            if(now>=sendAt){sendAt=now+0.085f;Send();}
        }catch(Exception e){
            try{ResetModel();snap.notice="扩展遇到问题  "+e.GetBaseException().Message;Send();}catch{Debug.LogWarning("TouchLens: "+e.Message);}
            rescanAt=readAt=now+1;cmd=new Request();
        }
    }
    void RefreshModel(){
        var mc=ModelController.Inst;
        var slots=new List<int>();
        if(mc!=null&&mc.appModelProxies!=null)for(int i=0;i<mc.appModelProxies.Length;i++){
            var x=mc.appModelProxies[i];
            if(x!=null&&x.BGFIEPDGCKO!=null&&x.BGFIEPDGCKO.FPDOAKBDEEB!=null)slots.Add(i);
        }
        if(slots.Count==0){if(model!=null){ResetModel();cmd.speed=100;cmd.paused=false;cmd.layer=-1;cmd.selected=-1;}snap.slots=slots;snap.notice="已连接，等待载入模型";return;}
        int ix=slots.Contains(cmd.slot)?cmd.slot:slots[0];
        var pr=mc.appModelProxies[ix];var m=pr.BGFIEPDGCKO;Config cfg=m.FPDOAKBDEEB;
        if(proxy!=pr||model!=m||config!=cfg){
            if(model!=null){cmd.speed=100;cmd.paused=false;cmd.selected=-1;cmd.layer=-1;}
            ResetModel();proxy=pr;before=pr.GNMEJEJPEKB;model=m;config=cfg;
            snap.slot=ix;snap.token=token;player.Bind(model);
        }
        if(!player.Ready)player.Bind(model);
        snap.engine=player.engine;snap.slots=slots;
        snap.title=(cfg.options==null?null:cfg.options.name);
        if(String.IsNullOrWhiteSpace(snap.title))snap.title=String.IsNullOrWhiteSpace(cfg.name)?"模型 "+(ix+1):cfg.name;
        hits=R.Get(m,"NAHPJMHNBOM") as Hit[];
        if(hits==null||hits.Length==0)hits=cfg.hit_areas;
        if(hits!=null)hits=hits.Where(x=>x!=null).ToArray();
        snap.areas=Catalog.Read(cfg,hits);
        stages.Scan(cfg,hits,snap.areas,Time.realtimeSinceStartup);snap.stage=stages.Current;
        markers=Marker.Find(m,hits);
        snap.notice=!player.Ready?"该模型暂无可控轨道":snap.areas.Count==0?"未读到已配置的触发区域":markers.Count==0?"无法定位中心，可切换区域框或使用列表":"";
    }
    void Pointing(float now,bool overDock){
        var cam=Camera.main;int pick=-1,button=-1;
        Vector2 pixel=CompatInput.BNADOLOEDFA;
        var mouse=new Vector2(pixel.x,Screen.height-pixel.y);
        if(cam!=null){
            var ray=cam.ScreenPointToRay(pixel);
            foreach(var marker in markers){
                var a=snap.areas[marker.index];
                bool over=marker.Locate(cam,ray,mouse);
                a.visible=marker.seen;
                if(a.active&&over&&(pick<0||a.order>snap.areas[pick].order))pick=marker.index;
                if(cmd.display==0&&a.active&&marker.ContainsButton(mouse)&&
                    (button<0||a.order>snap.areas[button].order))button=marker.index;
            }
        }
        if(overDock){pressState=null;wasDown=false;start=-1;snap.hover=-1;return;}
        // The host handles presses inside real colliders. Forward only the extra rim of
        // a small click target, so the same gesture cannot also replay a normal tap.
        bool rim=pick<0&&button>=0;
        if(rim)pick=button;
        snap.hover=pick;
        bool pressed=proxy.DBGLCGFABDA;
        if(pressed&&!wasDown){
            if(pick<0&&cam!=null&&proxy.modelCollider!=null&&snap.areas.Count>(hits==null?0:hits.Length)){
                RaycastHit hit;
                if(proxy.modelCollider.Raycast(cam.ScreenPointToRay(pixel),out hit,100000))pick=snap.areas.Count-1;
            }
            start=pick;downAt=now;down=pixel;dragged=false;edgePress=rim;
            BeginPress(start>=0?snap.areas[start]:null);
            pressTarget=start>=0?snap.areas[start].action:null;
            if(start>=0)stages.Note(snap.areas[start],now,true);
        }
        if((pressed||wasDown)&&(pixel-down).sqrMagnitude>64)dragged=true;
        if(!rim||pick!=start)edgePress=false;
        if(start>=0&&start<snap.areas.Count&&(pressed||wasDown)){
            var d=pixel-down;
            if(!pressed&&edgePress&&!dragged&&now-downAt<0.45f&&!String.IsNullOrEmpty(pressTarget)&&
                snap.areas[start].active&&snap.areas[start].action==pressTarget)model.JPCPIPNNFHM(pressTarget,2);
            string kind=dragged?(Mathf.Abs(d.x)>Mathf.Abs(d.y)?"横滑":"纵滑"):now-downAt>=0.45f?"长按":pressed?"按下":"点击";
            snap.gesture=snap.areas[start].name+"  ·  "+kind+(pressed?"中":"");
        }
        if(!pressed&&wasDown)ReleasePress(now);
        wasDown=pressed;
    }
    float routeTick;
    void ActionRequest(){
        if(cmd.op==9){snap.result=UndoClicks(cmd.value,cmd.historyId);Notify(snap.result);return;}
        if(stages.Going>0&&cmd.op>=1&&cmd.op<=5)stages.Stop("手动操作，已停止导航");
        if(cmd.op==7||cmd.op==8){
            snap.result=cmd.op==7?(cmd.paused?"请先继续播放":cmd.startStage!=stages.Current?"阶段已变化，请重新选择":stages.Begin(cmd.value,Time.realtimeSinceStartup)):stages.Stop("已取消导航");
            if(cmd.op==8)cmd.selected=-1;
            sendAt=0;return;
        }
        if(cmd.op==1){
            var a=snap.areas.FirstOrDefault(x=>x.index==cmd.value);
            if(a!=null&&a.active&&!String.IsNullOrEmpty(a.action)){
                var saved=SaveClick();
                stages.Note(a,Time.realtimeSinceStartup);
                model.JPCPIPNNFHM(a.action,2);snap.result="已请求  "+a.action;
                RememberClick(saved);
            } else snap.result="请在模型上操作这个区域";
        }else if(cmd.op==4){
            stages.Cancel();
            snap.result=player.End(model,config,cmd.value);
            sendAt=0;
        }else if(cmd.op==5){
            cmd.speed=100;cmd.paused=false;player.Tick(cmd.layer,1);
            snap.result=player.Waiting(cmd.layer,proxy.audioSource,true);sendAt=0;
        }else if(cmd.op==6){
            dockHidden=false;folded=false;dockPos=new Vector2(18,60);snap.result="已显示内置面板";
        }else if(cmd.op==2||cmd.op==3){
            var p=player.tracks.Values.FirstOrDefault(x=>cmd.layer<0||x.layer==cmd.layer);
            if(p!=null&&p.duration>0){
                p.Seek(cmd.op==2?Mathf.Clamp(cmd.value,0,1000)*p.duration/1000f:p.LocalTime()+Mathf.Clamp(cmd.value,-1000,1000)/1000f);
                snap.result="已定位  "+p.LocalTime().ToString("0.00")+" s";
            }else snap.result="当前轨道没有可定位的动作";
        }
    }
    void Send(){
        snap.clicks=history.Count;snap.historyId=historyId;
        snap.stamp=Clock();snap.seq=ack;snap.tracks=player.tracks.Values.Select(x=>x.Info()).ToList();
        snap.settings=cmd;
        snap.destinations=stages.Buttons;snap.going=stages.Going;snap.progress=stages.Status??"";
        if(proxy!=null)try{snap.wait=player.Waiting(cmd.layer,proxy.audioSource,false);}catch{snap.wait="";}
        if(bus!=null&&(remote||proxy==null&&readAt==0)){
            try{bus.Write(false,JsonConvert.SerializeObject(snap));}
            catch(Exception ex){Debug.LogWarning("TouchLens panel: "+ex.Message);remote=false;session=0;}
        }
    }
    static void Circle(Rect r,Color color){
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,1f,color,0f,r.width/2);
    }
    void DrawButton(Marker marker,Area a,bool focus,Color tint){
        bool held=wasDown&&start==a.index;
        var b=marker.Button(held);
        var rim=new Rect(b.x-1.5f,b.y-1.5f,b.width+3,b.height+3);
        GUI.color=Color.white;
        Circle(new Rect(rim.x-1,rim.y+1,rim.width+2,rim.height+2),new Color(.02f,.04f,.1f,.32f));
        Circle(rim,new Color(1,1,1,focus?1f:.80f));
        Circle(b,tint);
        GUI.Label(b,(a.index+1).ToString(),badge);
        if(a.direction!=0){
            Rect flag=new Rect(b.xMax-6,b.y-7,18,18);
            Circle(flag,a.direction==1?new Color(.02f,.42f,.25f):a.direction==-1?new Color(.73f,.28f,.08f):new Color(.18f,.25f,.39f));
            GUI.Label(flag,a.direction==1?">":a.direction==-1?"<":"?",badge);
        }
        if(a.drag){
            bool vert=a.kind.Contains("纵向"),horz=a.kind.Contains("横向");
            GUI.color=Color.white;
            if(vert)GUI.DrawTexture(new Rect(b.xMax-5,b.center.y-4,2,8),Texture2D.whiteTexture);
            if(horz)GUI.DrawTexture(new Rect(b.center.x-4,b.yMax-5,8,2),Texture2D.whiteTexture);
        }
    }
    void OnGUI(){
        if(cmd==null||proxy==null||Event.current.type!=EventType.Repaint)return;
        if(badge==null){badge=new GUIStyle(GUI.skin.label);badge.alignment=TextAnchor.MiddleCenter;badge.normal.textColor=Color.white;badge.fontStyle=FontStyle.Bold;badge.fontSize=13;badge.padding=new RectOffset(0,0,0,0);}
        var old=GUI.color;
        try{
            if(cmd.display!=2)for(int pass=0;pass<2;pass++)foreach(var m in markers){
                var a=snap.areas[m.index];if(!m.seen||!a.active)continue;
                var r=m.rect; bool focus=m.index==snap.hover||m.index==cmd.selected||(wasDown&&start==m.index);
                if(focus!=(pass==1))continue;
                var tint=focus?new Color(.91f,.34f,.08f,.98f):a.drag?new Color(.41f,.26f,.78f,.90f):a.tap?new Color(.01f,.42f,.43f,.90f):new Color(.24f,.31f,.42f,.87f);
                if(cmd.display==0){DrawButton(m,a,focus,tint);continue;}
                GUI.color=tint;
                Rect b=new Rect(r.xMin,r.yMin-17,42,18);
                GUI.DrawTexture(b,Texture2D.whiteTexture);
                if(focus){GUI.DrawTexture(new Rect(r.x,r.y,r.width,3),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(r.x,r.yMax,r.width,3),Texture2D.whiteTexture);}
                GUI.color=Color.white;
                GUI.Label(b,(m.index+1).ToString()+(a.drag?(a.tap?" C/S":" S"):a.tap?" C":""),badge);
            }
            GUI.color=Color.white;
            DrawDock();
        }finally{GUI.color=old;}
    }
}
}
