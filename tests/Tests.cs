using System;
using UnityEngine;
using Newtonsoft.Json;
using Config=ModelConfigData;
namespace TouchLens {
partial class Lens {
    public void SimulateTap(bool drag=false,float duration=.1f,int index=0){
        BeginPress(snap.areas[index]);dragged=drag;downAt=0;ReleasePress(duration);
    }
    public void ClearTest(){ResetModel();}
}
static class Tests {
    static void Field(object o,Type owner,string name,object val){
        owner.GetField(name,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance).SetValue(o,val);
    }
    static void Check(bool ok,string title){if(!ok)throw new Exception("Failed "+title);Debug.Log("PASS "+title);}
    static void TestStages(){
        var c=new Config();c.motions=new System.Collections.Generic.Dictionary<string,Config.Motion[]>();
        c.motions["Open"]=new []{new Config.Motion{enabled=true,name="a",next_mtn="Other",post_command="hit_areas enable Back"}};
        c.motions["Other"]=new []{new Config.Motion{enabled=true,name="b",next_mtn="Open"}};
        var right=new Config.HitArea{name="right",motion="Open:a",enabled=true};
        var back=new Config.HitArea{name="返回",motion="Prev",enabled=false};
        c.hit_areas=new[]{right,back};var nav=new Stages();
        Func<float,System.Collections.Generic.List<Area>> scan=delegate(float t){
            var rows=Catalog.Read(c,c.hit_areas);nav.Scan(c,c.hit_areas,rows,t);return rows;
        };
        var r=scan(0);Check(nav.Current==1&&r[0].direction==2&&r[0].evidence.Contains("开启区域")&&r[0].evidence.Contains("接播"),"bounded chain, separate link evidence");
        nav.Note(r[0],.1f);right.enabled=false;scan(.15f);scan(.40f);
        Check(nav.Current==1,"ignore temporary lockout during action");
        back.enabled=true;scan(.44f);r=scan(.69f);
        Check(nav.Current==2&&r[1].direction==-1&&r[1].route.Contains("?"),"back name is only a hint");
        nav.Note(r[1],.7f);right.enabled=true;back.enabled=false;scan(.8f);r=scan(1.2f);
        Check(nav.Current==1&&r[0].route=="前往 S2","learn forward edge");
        nav.Note(r[0],1.3f);right.enabled=false;back.enabled=true;scan(1.4f);r=scan(1.8f);
        Check(nav.Current==2&&r[1].route=="返回 S1","learn return edge");
        nav.Note(r[1],1.9f);right.enabled=true;back.enabled=false;scan(2);r=scan(2.4f);
        nav.Note(r[0],2.5f);back.enabled=true;scan(2.6f);scan(3);back.enabled=false;scan(3.1f);r=scan(3.5f);
        Check(r[0].route=="多个去向","do not claim a unique target for branching");
        Check(!nav.Buttons.Exists(x=>x.available),"no automatic button for observed random branch");
    }
    static void TestNavigation(){
        Config c=new Config();
        c.hit_areas=new []{new Config.HitArea{name="A",motion="Open",enabled=true},new Config.HitArea{name="B",motion="More",enabled=false},new Config.HitArea{name="C",motion="Home",enabled=false}};
        c.motions=new System.Collections.Generic.Dictionary<string,Config.Motion[]>();
        c.motions["Open"]=new []{new Config.Motion{enabled=true,command="hit_areas disable A;hit_areas enable B"}};
        c.motions["More"]=new []{new Config.Motion{enabled=true,post_command="hit_areas enable C; hit_areas disable B"}};
        c.motions["Home"]=new []{new Config.Motion{enabled=true,post_command="hit_areas disable C; hit_areas enable A"}};
        Stages nav=new Stages();
        Func<int,float,System.Collections.Generic.List<Area>> scan=delegate(int n,float time){
            for(int i=0;i<3;i++)c.hit_areas[i].enabled=i==n-1;
            var rows=Catalog.Read(c,c.hit_areas);nav.Scan(c,c.hit_areas,rows,time);nav.Scan(c,c.hit_areas,rows,time+.30f);return rows;
        };
        var r=scan(1,0);
        Check(nav.Current==1&&nav.Buttons.Count==3&&nav.Buttons[2].steps==2&&nav.Buttons[2].predicted,"discover 3 destinations from literal configuration including cycle");
        nav.Begin(3,1);Check(nav.Advance(r,1,false).action=="Open"&&nav.Advance(r,1.2f,false)==null,"send first action once");
        r=scan(2,1.5f);Check(nav.Advance(r,1.9f,false)==null&&nav.Advance(r,2,false)==null,"wait for confirmed intermediate state");
        Check(nav.Advance(r,2.7f,false).action=="More","dispatch second action");
        r=scan(3,3);nav.Advance(r,3.4f,false);
        Check(nav.Going==0&&nav.Current==3&&nav.Status.Contains("已到达"),"arrive at stage 3");
        nav.Begin(1,4);Check(nav.Advance(r,4,false).action=="Home","back to initial stage");
        r=scan(1,4.2f);nav.Advance(r,4.6f,false);
        Check(nav.Current==1&&!nav.Buttons[2].predicted&&nav.Buttons[2].steps==2,"confirmed multistep route replaces prediction");
        nav.Begin(3,5);nav.Advance(r,5,false);nav.Stop("cancel");
        Check(nav.Going==0&&nav.Advance(r,6,false)==null,"cancel no next step");
        nav.Begin(3,7);nav.Advance(r,7,false);nav.Advance(r,20,false);
        Check(nav.Going==0&&nav.Status.Contains("超时"),"timeout without retries");
        nav.Begin(3,21);nav.Advance(r,21,false);r=scan(3,22);nav.Advance(r,22.4f,false);
        Check(nav.Going==0&&nav.Status.Contains("有变"),"wrong branch aborts route");
        nav=new Stages();c.motions.Clear();
        c.hit_areas[0].motion=null;
        c.controllers=new Config.Controller{param_hit=new Config.ParamHitController{enabled=true,items=new[]{new Config.HitParam{hit_area="A",enabled=true,type=0,axis=0}}}};
        nav=new Stages();r=scan(1,24);nav.Note(r[0],24.4f,true);r=scan(2,25);nav.Note(r[1],25.5f);r=scan(1,26);
        nav.Begin(2,27);Check(nav.Buttons[1].manual&&nav.Advance(r,27,false)==null&&nav.Focus==0,"guide a required swipe, no simulated tap");
        nav.Note(r[0],27.3f,true);r=scan(2,28);nav.Advance(r,28.5f,false);
        Check(nav.Going==0&&nav.Current==2,"manual step arrives");
    }
    public static void Run(){
        TestStages();TestNavigation();
        var c=new Config();
        c.controllers=new Config.Controller{param_hit=new Config.ParamHitController{enabled=true,items=new[]{
            new Config.HitParam{enabled=true,hit_area="Hair",axis=1,type=0},
            new Config.HitParam{enabled=true,hit_area="Face",axis=0,type=1},
            new Config.HitParam{enabled=true,hit_area="Face",type=2}
        }}};
        c.hit_areas=new[]{new Config.HitArea{name="Hair",id="A",motion="TapHead",enabled=true},new Config.HitArea{name="Face",id="B",enabled=true},new Config.HitArea{name="Other",enabled=false}};
        var a=Catalog.Read(c,c.hit_areas);
        Check(a.Count==3&&a[0].tap&&a[0].drag&&a[0].kind.Contains("纵向滑动")&&a[1].kind.Contains("横向抚摸")&&a[1].kind.Contains("长按")&&!a[2].active,"gesture mapping");
        var pl=new Player();
        var st=new Spine4_1.AnimationState(new Spine4_1.AnimationStateData(new Spine4_1.SkeletonData()));
        var an=new Spine4_1.Animation("Motion",new Spine4_1.ExposedList<Spine4_1.Timeline>(),4f);
        var entry=st.SetAnimation(0,an,true);entry.TimeScale=.8f;
        st.SetAnimation(1,an,true);
        pl.ConnectSpine(st);pl.Tick(0,2);st.Update(1f);
        Check(pl.tracks.Count==2&&Math.Abs(entry.TrackTime-1.6f)<.001f&&st.GetCurrent(1).TrackTime==1f,"4.1 x2, isolated track");
        pl.Tick(0,0);st.Update(1f); Check(Math.Abs(entry.TrackTime-1.6f)<.001f,"pause");
        pl.tracks[0].Seek(2f);Check(entry.TrackTime==2f,"seek");
        pl.Clear();Check(Math.Abs(entry.TimeScale-.8f)<.001f,"restore authored speed");
        var b=new Spine3_8.AnimationState(new Spine3_8.AnimationStateData(new Spine3_8.SkeletonData()));
        var an2=new Spine3_8.Animation("Motion2",new Spine3_8.ExposedList<Spine3_8.Timeline>(),2f);
        b.SetAnimation(2,an2,true);pl.ConnectSpine(b);pl.Tick(-1,3);b.Update(.5f);
        Check(pl.tracks.Count==1&&pl.tracks[2].LocalTime()==1.5f,"3.8 x3, sparse layers");
        var ob=new GameObject("test");
        var live=new EOIJFFCJOPM(ob.transform);
        R.Set(live,"<MNGANPJADDI>k__BackingField",3);
        live.FIHLNLBDHGC=1;
        var pp=new Playback(live,0,false);pp.Rate(2);pp.Seek(1.2f);Check(live.FIHLNLBDHGC==2&&Math.Abs(pp.LocalTime()-1.2)<.001,"Live2D clip fields");
        pp.Restore();
        var livePlayer=new Player();
        Field(livePlayer,typeof(Player),"layers",new[]{new {KAKLIGEONON=live}});
        livePlayer.Tick(-1,2);
        var liveFrames=livePlayer.Capture();
        pp.Seek(2.4f);Check(livePlayer.RestoreFrames(liveFrames)&&Math.Abs(pp.Position-1.2f)<.001,"Live2D undo seeks back inside a motion");
        livePlayer.Clear();
        var box=ob.AddComponent<BoxCollider>();
        var map=new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<Config.HitArea,BoxCollider>>();
        map.Add(new System.Collections.Generic.KeyValuePair<Config.HitArea,BoxCollider>(c.hit_areas[0],box));
        Check(Marker.Find(new {HMIGHPHIBOH=map},c.hit_areas).Count==1,"collider lookup");
        var center=new Marker{seen=true,rect=new Rect(20,40,60,150)};
        Check(center.Button(false).center==new Vector2(50,115)&&center.Button(true).center==center.Button(false).center&&
            center.ContainsButton(new Vector2(50,115))&&!center.ContainsButton(new Vector2(66,115)),"center, press and radius");
        center.rect=new Rect(100,200,30,20);
        Check(center.Button(false).center==new Vector2(115,210),"moving center follows bounds");
        using(var bus=new Channel("Test"))using(var client=new Channel("Test")){
            client.Write(true,JsonConvert.SerializeObject(new Request{speed=250}));
            var rq=JsonConvert.DeserializeObject<Request>(bus.Read(true));Check(rq.speed==250,"commands");
            bus.Write(false,JsonConvert.SerializeObject(new Snapshot{areas=a}));Check(client.Read(false).Contains("纵向滑动"),"shared response");
        }
        var rig=new GameObject("TouchLens integration");rig.SetActive(false);
        var mc=rig.AddComponent<ModelController>();var pr=rig.AddComponent<Live2DModelProxy>();
        var old=ModelController.Inst;
        try{
            // Scene services are unavailable in a headless player. Supply only the test model's fields.
            var m=(IEJFLMGGNHD)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(IEJFLMGGNHD));
            var sp=rig.AddComponent<SpineModel4_1>();
            var anim=rig.AddComponent<Spine4_1.Unity.SkeletonAnimation>();
            Field(anim,anim.GetType(),"state",st);Field(sp,sp.GetType(),"HEDNNFBIAHJ",anim);
            Field(m,m.GetType(),"<HMAMOEKMKOA>k__BackingField",sp);
            Field(m,m.GetType(),"HMIGHPHIBOH",map);
            Field(m,typeof(BHNCAHBOMMP),"<NIJMCCBGEHF>k__BackingField",c);
            Field(pr,typeof(Live2DModelProxyBase),"<HMAMOEKMKOA>k__BackingField",m);
            mc.appModelProxies=new []{pr};ModelController.Inst=mc;
            using(var ctl=new Channel("SceneTest")){
                ctl.Write(true,JsonConvert.SerializeObject(new Request{speed=200,pid=123,stamp=unchecked((int)(DateTime.UtcNow.Ticks/10000))}));
                var lens=ob.AddComponent<Lens>();lens.LateUpdate();
                var msg=ctl.Read(false);Debug.Log(msg);
                var snap=JsonConvert.DeserializeObject<Snapshot>(msg);
                Check(snap.areas.Count==3&&snap.tracks.Count==2&&snap.slot==0&&entry.TimeScale==1.6f,"running proxy, controller, track and channel");
                Check(!pr.GNMEJEJPEKB,"no native boxes by default");
                var request=new Request{pid=123,token=snap.token,paused=true,layer=1,display=1};
                Action step=delegate{
                    request.revision++;
                    request.stamp=unchecked((int)(DateTime.UtcNow.Ticks/10000));
                    ctl.Write(true,JsonConvert.SerializeObject(request));
                    Field(lens,typeof(Lens),"readAt",0f);Field(lens,typeof(Lens),"sendAt",0f);
                    lens.LateUpdate();snap=JsonConvert.DeserializeObject<Snapshot>(ctl.Read(false));
                };
                step();Check(pr.GNMEJEJPEKB&&st.GetCurrent(1).TimeScale==0&&entry.TimeScale==.8f,"frame mode, paused secondary layer");
                var mgr=new NGPODAICHON(sp);mgr.LCFOODHOPME=1;
                var timed=new Playback(entry,0,true);
                mgr.MHDNBNEFKAE=4;mgr.AFBFGDPCMHJ=10;
                timed.Sync(mgr,10,4);
                for(int i=1;i<=10;i++)timed.Sync(mgr,10+i*.1f,4);
                Check(Math.Abs(11-mgr.AFBFGDPCMHJ-4)<.001f,"4x timed action advances 4 seconds per second");
                mgr.AFBFGDPCMHJ=11;timed.Sync(mgr,11,0);timed.Sync(mgr,11.2f,0);
                Check(Math.Abs(11.2f-mgr.AFBFGDPCMHJ)<.001f,"pause holds timed action");
                mgr.AFBFGDPCMHJ=11.3f;timed.Sync(mgr,11.3f,1);
                Check(mgr.AFBFGDPCMHJ==11.3f,"new motion clock untouched");mgr.MHDNBNEFKAE=0;
                Field(mgr,typeof(NGPODAICHON),"MJPNJGNNBIJ","Motion");
                Field(m,typeof(IEJFLMGGNHD),"LABCBKBCPEE",new System.Collections.Generic.List<NGPODAICHON>{mgr});
                mgr.MHDNBNEFKAE=10;mgr.AFBFGDPCMHJ=Time.realtimeSinceStartup;
                request.op=5;request.seq=10;step();
                Check(snap.result.Contains("已解除")&&Time.realtimeSinceStartup-mgr.AFBFGDPCMHJ>=10,"manual recovery releases blocked timer");
                mgr.MHDNBNEFKAE=0;
                request.display=2;request.op=4;request.value=1;request.seq=1;request.paused=false;step();
                Debug.Log(snap.result+" / "+snap.notice);
                Check(!pr.GNMEJEJPEKB&&st.GetCurrent(1).Animation.Name=="<empty>"&&st.GetCurrent(0)==entry&&snap.result.Contains("已结束"),"end paused layer with native stop, keep base");
                request.display=0;request.value=-1;request.seq=2;step();
                Check(st.GetCurrent(0).Animation.Name=="<empty>","end all remaining layers");
                var e2=st.SetAnimation(0,an,true);e2.TimeScale=.8f;request.layer=0;request.speed=200;step();
                Check(st.GetCurrent(0)==e2&&e2.TimeScale==1.6f,"one-shot stop never ends a new animation");
                lens.SimulateTap(true);lens.SimulateTap(false,.5f);lens.SimulateTap(false,.1f,1);step();
                Check(snap.clicks==0,"skip drag, hold and non-tap hotspot");
                for(int i=0;i<3;i++){e2.TrackTime=.25f+i;lens.SimulateTap();}
                e2.TrackTime=3.5f;step();
                Check(snap.clicks==3,"three presses inside the same stage");
                request.historyId=snap.historyId;request.seq++;request.op=9;request.value=2;step();
                Check(snap.clicks==1&&e2.TrackTime==1.25f&&e2.TimeScale==1.6f,"external undo two positions and keep speed");
                request.seq++;request.value=1;step();
                Check(snap.clicks==1&&snap.result.Contains("已变"),"reject stale external undo");
                lens.TestClick(306,425);step();Check(snap.clicks==1,"insufficient history does not consume records");
                lens.TestClick(121,425);step();
                Check(snap.clicks==0&&e2.TrackTime==.25f,"internal undo one after undo two");
                lens.SimulateTap();c.hit_areas[1].enabled=false;
                c.controllers.param_hit.items[0].enabled=false;
                lens.SimulateTap();lens.SimulateTap();e2.TrackTime=2;
                lens.TestClick(301,425);step();
                Check(snap.clicks==0&&snap.areas[1].active&&snap.areas[0].drag&&e2.TrackTime==.25f,"internal undo three restores hit and param switches");
                lens.PreparePress();c.hit_areas[1].enabled=false;e2.TrackTime=2.8f;
                lens.SimulateTap();lens.TestClick(120,425);step();
                Check(c.hit_areas[1].enabled&&e2.TrackTime==.25f,"capture before button-down side effects");
                request.pid=0;step();
                Check(e2.TimeScale==1.6f&&!(bool)R.Get(lens,"remote"),"no external panel required");
                lens.TestClick(161,90);step();
                Check(e2.TimeScale==1.2f,"standalone internal speed button");
                lens.TestClick(300,49);step();Check(e2.TimeScale==0,"standalone pause");
                lens.TestClick(123,163);step();Check(e2.TimeScale==.8f,"standalone normal");
                lens.TestClick(220,49);step();Check(pr.GNMEJEJPEKB,"standalone switch to bounds");
                var nav=(Stages)R.Get(lens,"stages");
                var rows=Catalog.Read(c,c.hit_areas);
                nav.Note(rows[0],10);c.hit_areas[1].enabled=false;
                rows=Catalog.Read(c,c.hit_areas);nav.Scan(c,c.hit_areas,rows,10.3f);nav.Scan(c,c.hit_areas,rows,10.6f);
                nav.Note(rows[0],11);c.hit_areas[1].enabled=true;
                rows=Catalog.Read(c,c.hit_areas);nav.Scan(c,c.hit_areas,rows,11.3f);nav.Scan(c,c.hit_areas,rows,11.6f);
                lens.TestClick(293,268);Check(nav.Going==2,"embedded destination button starts requested route");
                lens.TestClick(290,384);Check(nav.Going==0,"embedded cancel button stops route");
                lens.SimulateTap();c.hit_areas[1].enabled=false;
                rows=Catalog.Read(c,c.hit_areas);nav.Scan(c,c.hit_areas,rows,12);nav.Scan(c,c.hit_areas,rows,12.4f);
                Check(nav.Current==2,"before undo stage switch");
                lens.TestClick(134,424);
                rows=Catalog.Read(c,c.hit_areas);nav.Scan(c,c.hit_areas,rows,13);nav.Scan(c,c.hit_areas,rows,13.4f);
                Check(nav.Current==1&&rows[1].active,"undo restores earlier stage without navigation");
                lens.TestClick(161,90);step();
                UnityEngine.Object.DestroyImmediate(lens);
                Check(e2.TimeScale==.8f,"close restores speed");
                var lens2=ob.AddComponent<Lens>();lens2.LateUpdate();
                var skel=st.Data.SkeletonData;
                skel.Animations.Add(an);
                var other=new Spine4_1.Animation("Second",new Spine4_1.ExposedList<Spine4_1.Timeline>(),5f);
                skel.Animations.Add(other);
                var names=(System.Collections.Generic.Dictionary<string,string>)R.Get(sp,"GNPLLBGAPHC");
                names["X"]="Motion";names["Y"]="Second";
                var table=typeof(SpineModelBase).GetField("BGICDCLINPJ",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
                table.SetValue(sp,Activator.CreateInstance(table.FieldType));
                mgr.NMCPKDFCEKF("X",new HIGLDCAMPGP{LCFOODHOPME=1,FIHLNLBDHGC=1,DJHPCCNFPMC=1});
                st.GetCurrent(1).TrackTime=1.25f;mgr.MHDNBNEFKAE=7;mgr.AFBFGDPCMHJ=Time.realtimeSinceStartup-1;
                lens2.LateUpdate();lens2.SimulateTap();
                mgr.NMCPKDFCEKF("Y",new HIGLDCAMPGP{LCFOODHOPME=1,FIHLNLBDHGC=1,DJHPCCNFPMC=1});
                mgr.MHDNBNEFKAE=12;st.SetAnimation(2,other,true);
                lens2.LateUpdate();lens2.TestClick(130,425);
                Debug.Log("Undo test: "+R.Get(lens2,"message"));
                Check(st.GetCurrent(1).Animation==an&&st.GetCurrent(1).TrackTime==1.25f&&mgr.MHDNBNEFKAE==7&&st.GetCurrent(2)==null,"restore managed motion, clock and added track");
                for(int i=0;i<30;i++)lens2.SimulateTap();
                Check(((System.Collections.IList)R.Get(lens2,"history")).Count==24,"history bound");
                lens2.ClearTest();
                Check(((System.Collections.IList)R.Get(lens2,"history")).Count==0,"new model discards history");
                UnityEngine.Object.DestroyImmediate(lens2);
                var s38=rig.AddComponent<SpineModel3_8>();var a38=rig.AddComponent<Spine3_8.Unity.SkeletonAnimation>();
                Field(a38,a38.GetType(),"state",b);Field(s38,s38.GetType(),"HEDNNFBIAHJ",a38);
                Field(m,m.GetType(),"<HMAMOEKMKOA>k__BackingField",s38);
                pl.End(m,c,2);Check(b.GetCurrent(2).Animation.Name=="<empty>","3.8 stops looping animation");
            }
        }finally{ModelController.Inst=old;}
        Debug.Log("TOUCHLENS_TESTS_OK");Application.Quit();
    }
}
}
