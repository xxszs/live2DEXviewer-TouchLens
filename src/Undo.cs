using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Config=ModelConfigData;

namespace TouchLens {
// Snapshot before the viewer handles button-down actions when its input is available early.
[DefaultExecutionOrder(-10000)]
sealed class EarlyClick : MonoBehaviour {
    internal Lens lens=null;
    void Update(){
        if(lens!=null&&CompatInput.GetMouseButtonDownEx(0,false))lens.PreparePress();
    }
}
// Retain values, never the viewer's pooled track entries. A click can affect several layers.
partial class Player {
    internal sealed class Frame {
        public string title,key;
        public object animation;
        public float position,rate,elapsed,limit,alpha;
        public bool loop,finished,inactive;
        public HIGLDCAMPGP motion;
    }
    public Dictionary<int,Frame> Capture(){
        var map=new Dictionary<int,Frame>();
        foreach(var p in tracks.Values){
            if(p.title=="<empty>")continue;
            var f=new Frame{title=p.title,animation=p.spine?p.animation:null,position=p.Position,
                rate=p.original,loop=true.Equals(R.Get(p.clip,"Loop")),alpha=R.Num(p.clip,"Alpha")};
            var m=MotionAt(owner,p.layer);
            var opts=R.Get(m,"EKIEMGHAJGO") as HIGLDCAMPGP;
            string key=R.Get(m,"MJPNJGNNBIJ") as string;
            if(opts!=null&&!String.IsNullOrEmpty(key)){
                f.key=key;
                f.motion=new HIGLDCAMPGP{LCFOODHOPME=p.layer,DHDFMJKOMIP=opts.DHDFMJKOMIP,
                    BOKADAAIEAO=opts.BOKADAAIEAO,FIHLNLBDHGC=p.original,BJOGDDOBKCM=opts.BJOGDDOBKCM,
                    GLIMHBEPLKK=opts.GLIMHBEPLKK,DJHPCCNFPMC=opts.DJHPCCNFPMC,JHOMGIMPMFI=opts.JHOMGIMPMFI,
                    NGJKMKEMOLJ=opts.NGJKMKEMOLJ,MNBBJBEIDAO=opts.MNBBJBEIDAO};
                f.elapsed=Time.realtimeSinceStartup-R.Num(m,"AFBFGDPCMHJ");
                f.limit=R.Num(m,"MHDNBNEFKAE");
                f.finished=true.Equals(R.Get(m,"<KNILHIIDJNO>k__BackingField"));
                f.inactive=true.Equals(R.Get(m,"<KLDJLIKPFJC>k__BackingField"));
            }
            map[p.layer]=f;
        }
        return map;
    }
    bool RestoreLayer(int i,Frame f){
        var m=MotionAt(owner,i);
        var sp=m as NGPODAICHON;var live=m as GGMENMIHKCD;
        Playback p;tracks.TryGetValue(i,out p);
        if(p!=null)p.Restore();
        if(f==null){
            if(p==null||p.title=="<empty>")return true;
            if(m!=null&&R.Get(m,"MJPNJGNNBIJ")!=null)((BHNCAHBOMMP)owner).OJAAMBIANPA(i);
            else if(p.spine)state.GetType().GetMethod("ClearTrack",new[]{typeof(int)}).Invoke(state,new object[]{i});
            else {
                var animator=R.OfType(owner,typeof(Live2DAnimatorController)) as Live2DAnimatorController;
                if(animator==null||animator.GetClipData(p.title)==null)return false;
                animator.Stop(p.title);
            }
            return true;
        }
        bool same=p!=null&&p.title==f.title&&(f.animation==null||ReferenceEquals(f.animation,p.animation));
        // Use the low-level playback API, never replay the original tap commands.
        if(f.motion!=null&&(sp!=null||live!=null)){
            if(sp!=null){
                sp.NMCPKDFCEKF(f.key,f.motion);
                sp.AFBFGDPCMHJ=Time.realtimeSinceStartup-f.elapsed;sp.MHDNBNEFKAE=f.limit;
            }else{
                live.NMCPKDFCEKF(f.key,f.motion);
                live.AFBFGDPCMHJ=Time.realtimeSinceStartup-f.elapsed;live.MHDNBNEFKAE=f.limit;
            }
            R.Assign(m,"<KLDJLIKPFJC>k__BackingField",f.inactive);
            R.Assign(m,"<KNILHIIDJNO>k__BackingField",f.finished);
        }else if(!same){
            if(state==null||f.animation==null)return false;
            if(m!=null&&R.Get(m,"MJPNJGNNBIJ")!=null)((BHNCAHBOMMP)owner).OJAAMBIANPA(i);
            state.GetType().GetMethod("SetAnimation",new[]{typeof(int),f.animation.GetType(),typeof(bool)})
                .Invoke(state,new object[]{i,f.animation,f.loop});
        }
        object clip=current!=null?current.Invoke(state,new object[]{i}):R.Get(layers.GetValue(i),"KAKLIGEONON");
        if(clip==null)return false;
        p=new Playback(clip,i,current!=null);
        if(p.title!=f.title)return false;
        if(p.spine){
            R.Set(clip,"Alpha",f.alpha);
            R.Set(clip,"MixDuration",0f);
            if(R.Get(clip,"AnimationLast")!=null)R.Set(clip,"AnimationLast",f.position);
        }
        R.Set(clip,p.SpeedKey,f.rate);
        R.Set(clip,p.TimeKey,f.position);
        tracks[i]=new Playback(clip,i,current!=null);
        return true;
    }
    public bool RestoreFrames(Dictionary<int,Frame> frames){
        bool ok=true;
        foreach(int i in frames.Keys.Union(tracks.Keys).ToArray()){
            Frame f;frames.TryGetValue(i,out f);
            try{if(!RestoreLayer(i,f))ok=false;}
            catch(Exception e){ok=false;Debug.LogWarning("TouchLens undo layer "+i+": "+e.GetBaseException().Message);}
        }
        return ok;
    }
}

partial class Lens {
    sealed class ClickState {
        public Dictionary<int,Player.Frame> frames;
        public readonly List<Action> switches=new List<Action>();
        public void Remember(Config.HitArea h){if(h!=null){bool enabled=h.enabled;switches.Add(()=>h.enabled=enabled);}}
        public void Remember(Config.HitParam h){if(h!=null){bool enabled=h.enabled;switches.Add(()=>h.enabled=enabled);}}
        public void Remember(Config.Motion h){if(h!=null){bool enabled=h.enabled;switches.Add(()=>h.enabled=enabled);}}
    }
    readonly List<ClickState> history=new List<ClickState>();
    ClickState pressState,earlyState;
    int earlyFrame=-1;
    internal void PreparePress(){
        if(model==null||config==null||proxy==null||proxy.BGFIEPDGCKO!=model)return;
        earlyFrame=Time.frameCount;earlyState=SaveClick();
    }
    int historyId;
    ClickState SaveClick(){
        try{
            var s=new ClickState{frames=player.Capture()};
            if(hits!=null)foreach(var h in hits)s.Remember(h);
            if(config.hit_areas!=null)foreach(var h in config.hit_areas)s.Remember(h);
            if(config.hit_params!=null)foreach(var h in config.hit_params)s.Remember(h);
            var pc=config.controllers==null?null:config.controllers.param_hit;
            if(pc!=null){
                bool enabled=pc.enabled;s.switches.Add(()=>pc.enabled=enabled);
                if(pc.items!=null)foreach(var h in pc.items)s.Remember(h);
            }
            if(config.motions!=null)foreach(var group in config.motions.Values)
                if(group!=null)foreach(var motion in group)s.Remember(motion);
            return s;
        }catch(Exception e){Debug.LogWarning("TouchLens snapshot: "+e.GetBaseException().Message);return null;}
    }
    void RememberClick(ClickState state){
        if(state==null)return;
        if(history.Count>=24)history.RemoveAt(0);
        history.Add(state);historyId++;rescanAt=sendAt=0;
    }
    void BeginPress(Area a){
        bool click=a!=null&&a.active&&(a.tap||a.kind.Contains("按下")||a.kind.Contains("松开"));
        pressState=click?((earlyFrame==Time.frameCount?earlyState:null)??SaveClick()):null;
        earlyState=null;
    }
    void ReleasePress(float now){
        if(!dragged&&now-downAt<.45f)RememberClick(pressState);
        pressState=null;
    }
    string UndoClicks(int n,int expected){
        if(stages.Going!=0)return "请先取消导航";
        if(expected!=historyId)return "点击记录已变，请重试";
        if(n<1||n>3||n>history.Count)return "可回退次数不足";
        if(wasDown||pressState!=null)return "请先松开鼠标";
        var s=history[history.Count-n];
        stages.Stop("");cmd.selected=-1;
        bool ok=player.RestoreFrames(s.frames);
        foreach(var restore in s.switches)restore();
        player.Tick(cmd.layer,cmd.paused?0:Mathf.Clamp(cmd.speed,25,400)/100f);
        rescanAt=sendAt=0;
        if(!ok)return "部分轨道未恢复，保留记录";
        history.RemoveRange(history.Count-n,n);historyId++;
        snap.gesture=s.frames.Count==0&&!player.Ready?"已回退 "+n+" 次，仅恢复开关":"已回退 "+n+" 次点击";
        return snap.gesture;
    }
}
}
