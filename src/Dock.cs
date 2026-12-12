using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace TouchLens {
partial class Lens {
    // All controls are rendered by the viewer itself. Its desktop mode forwards its own mouse state.
    Vector2 dockPos=new Vector2(18,60),pointer,grab;
    bool dockHidden,folded,mouseHeld,moving,hotBefore,onlyLinks=true,navigation=true;
    int preview;
    int page,pressedKey=-1;
    float messageUntil;
    string message="";
    GUIStyle font,centerFont;
    Font sourceFont;
    readonly Color paper=new Color(.068f,.105f,.145f,.97f),tile=new Color(.155f,.203f,.261f,.99f),
        accent=new Color(.018f,.48f,.44f,1),alert=new Color(.68f,.28f,.12f,1),
        dim=new Color(.72f,.79f,.86f,1);
    const float W=350,H=451;
    const int PageSize=4;
    float Scale {get{return Mathf.Min(Mathf.Clamp(Screen.height/1000f,1,1.4f),Mathf.Max(.5f,Mathf.Min(Screen.width/(W+4f),Screen.height/(H+4f))));}}
    Vector2 Size {get{return folded?new Vector2(138,36):new Vector2(W,H);}}
    void ClampDock(){
        dockPos.x=Mathf.Clamp(dockPos.x,0,Mathf.Max(0,Screen.width/Scale-Size.x));
        dockPos.y=Mathf.Clamp(dockPos.y,0,Mathf.Max(0,Screen.height/Scale-Size.y));
    }
    void Notify(string s){message=s;messageUntil=Time.realtimeSinceStartup+3f;sendAt=0;}
    void LocalCommand(int op,int value){
        int oldOp=cmd.op,oldVal=cmd.value;
        cmd.op=op;cmd.value=value;
        if(op==7)cmd.startStage=stages.Current;
        if(op==9)cmd.historyId=historyId;
        if(op==4||op==5){cmd.speed=100;cmd.paused=false;}
        try{ActionRequest();Notify(snap.result);}
        finally{cmd.op=oldOp;cmd.value=oldVal;}
    }
    void NextModel(){
        if(snap.slots.Count<2){Notify("仅载入一个模型");return;}
        cmd.slot=snap.slots[(snap.slots.IndexOf(snap.slot)+1)%snap.slots.Count];rescanAt=0;
    }
    void NextLayer(){
        int next=-1;
        foreach(int i in player.tracks.Keys)if(i>cmd.layer){next=i;break;}
        cmd.layer=next;cmd.paused=false;cmd.speed=100;
    }
    void SelectArea(Area a){
        if(a==null||!a.active)return;
        cmd.selected=a.index;
        if(cmd.display==2)cmd.display=0;
        Notify(a.evidence==""?a.detail:a.evidence);
    }
    List<Area> Options(){
        return snap.areas.Where(a=>a.active&&a.visible&&(!onlyLinks||a.direction!=0))
            .OrderByDescending(a=>a.route.StartsWith("返回 S")||a.route.StartsWith("前往 S"))
            .ThenBy(a=>a.index).ToList();
    }
    bool DockInput(float now){
        bool hot=CompatInput.IsHotKeyDown('T',true,true,false);
        if(hot&&!hotBefore){dockHidden=!dockHidden;if(!dockHidden){folded=false;ClampDock();}}
        hotBefore=hot;
        bool held=proxy.DBGLCGFABDA;
        if(dockHidden){mouseHeld=held;moving=false;pressedKey=-1;return false;}
        ClampDock();
        Vector2 pixel=CompatInput.BNADOLOEDFA;
        Vector2 absolute=new Vector2(pixel.x,Screen.height-pixel.y)/Scale;
        pointer=absolute-dockPos;
        bool inside=new Rect(Vector2.zero,Size).Contains(pointer);
        bool captured=moving||pressedKey>=0;
        if(held&&!mouseHeld&&inside&&pointer.y<35&&pointer.x<Size.x-(folded?36:76)){
            moving=true;grab=pointer;
        }
        if(moving&&held){dockPos=absolute-grab;ClampDock();}
        if(!moving&&inside&&(held!=mouseHeld))LayoutDock(false,held);
        if(!held){moving=false;pressedKey=-1;}
        mouseHeld=held;
        return inside||captured||moving;
    }
    void DrawDock(){
        if(dockHidden)return;
        if(font==null){
            sourceFont=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Arial"},15);
            font=new GUIStyle(GUI.skin.label);
            if(sourceFont!=null)font.font=sourceFont;
            font.fontSize=14;font.normal.textColor=Color.white;font.alignment=TextAnchor.MiddleLeft;
            font.padding=new RectOffset(0,0,0,0);font.clipping=TextClipping.Clip;font.wordWrap=false;font.richText=false;
            centerFont=new GUIStyle(font);centerFont.alignment=TextAnchor.MiddleCenter;
        }
        var keep=GUI.matrix;int depth=GUI.depth;
        try{
            float sc=Scale;
            GUI.depth=-500;
            GUI.matrix=Matrix4x4.TRS(new Vector3(dockPos.x*sc,dockPos.y*sc,0),Quaternion.identity,new Vector3(sc,sc,1));
            LayoutDock(true,false);
        }finally{GUI.depth=depth;GUI.matrix=keep;GUI.color=Color.white;}
    }
    static void Fill(Rect r,Color color,float rounding){
        GUI.color=Color.white;
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,1f,color,0f,rounding);
    }
    void TextAt(Rect r,string s,Color color,bool center=false){
        GUI.color=color;GUI.Label(r,s??"",center?centerFont:font);GUI.color=Color.white;
    }
    bool Button(bool draw,bool down,int key,Rect r,string label,Color color){
        bool over=r.Contains(pointer);
        if(draw){
            Fill(r,over?Color.Lerp(color,Color.white,pressedKey==key?.27f:.11f):color,6);
            TextAt(r,label,Color.white,true);
        }else if(over){
            if(down)pressedKey=key;else return pressedKey==key;
        }
        return false;
    }
    static readonly int[] Speeds={25,50,100,150,200,300,400};
#if TEST
    public void TestClick(float x,float y){pointer=new Vector2(x,y);LayoutDock(false,true);LayoutDock(false,false);pressedKey=-1;}
#endif
    void LayoutDock(bool draw,bool down){
        var size=Size;
        if(draw){
            Fill(new Rect(0,0,size.x,size.y),paper,12);
            TextAt(new Rect(13,1,size.x-60,33),folded?"触点  S"+snap.stage:"TouchLens   ·   S"+snap.stage+"    "+snap.title,Color.white);
        }
        if(Button(draw,down,1,new Rect(size.x-(folded?32:68),5,27,25),folded?"+":"−",tile)){folded=!folded;ClampDock();return;}
        if(folded)return;
        if(Button(draw,down,2,new Rect(317,5,26,25),"×",tile)){dockHidden=true;return;}
        if(Button(draw,down,3,new Rect(10,40,78,28),"模型 "+(snap.slot+1),tile))NextModel();
        if(Button(draw,down,4,new Rect(93,40,86,28),cmd.layer<0?"全部轨道":"轨道 "+cmd.layer,tile))NextLayer();
        if(Button(draw,down,5,new Rect(184,40,86,28),cmd.display==0?"中心按钮":cmd.display==1?"区域框":"已隐藏",tile))cmd.display=(cmd.display+1)%3;
        if(Button(draw,down,6,new Rect(275,40,65,28),cmd.paused?"继续":"暂停",accent))cmd.paused=!cmd.paused;
        for(int i=0;i<Speeds.Length;i++){
            int v=Speeds[i];
            if(Button(draw,down,10+i,new Rect(10+i*48,75,43,29),(v/100f).ToString("0.##")+"×",cmd.speed==v?accent:tile)){
                cmd.speed=v;cmd.paused=false;
            }
        }
        var track=snap.tracks.FirstOrDefault(t=>cmd.layer<0||t.layer==cmd.layer);
        var bar=new Rect(10,128,330,18);
        if(draw){
            TextAt(new Rect(11,105,220,24),track==null?"等待动画":track.title,dim);
            TextAt(new Rect(232,105,112,24),track==null?"":track.time.ToString("0.0")+" / "+track.duration.ToString("0.0")+" s",dim,true);
            Fill(new Rect(10,135,330,5),tile,2);
            if(track!=null&&track.duration>0)Fill(new Rect(10,135,Mathf.Max(2,330*Mathf.Clamp01(track.time/track.duration)),5),accent,2);
        }else if(bar.Contains(pointer)){
            if(down)pressedKey=17;else if(pressedKey==17)LocalCommand(2,Mathf.RoundToInt((pointer.x-10)/330*1000));
        }
        if(Button(draw,down,18,new Rect(10,150,75,29),"重播",tile))LocalCommand(2,0);
        if(Button(draw,down,19,new Rect(90,150,75,29),"原速",tile)){cmd.speed=100;cmd.paused=false;}
        if(Button(draw,down,20,new Rect(170,150,81,29),"解卡",tile))LocalCommand(5,0);
        if(Button(draw,down,21,new Rect(256,150,84,29),"结束动画",alert))LocalCommand(4,cmd.layer);
        if(Button(draw,down,26,new Rect(10,189,76,28),"阶段导航",navigation?accent:tile)){navigation=true;page=0;}
        if(Button(draw,down,22,new Rect(90,189,55,28),"线索",!navigation&&onlyLinks?accent:tile)){onlyLinks=true;navigation=false;page=0;}
        if(Button(draw,down,23,new Rect(149,189,55,28),"触点",!navigation&&!onlyLinks?accent:tile)){onlyLinks=false;navigation=false;page=0;}
        if(draw)TextAt(new Rect(12,412,85,29),"记录 "+history.Count+" 次",dim);
        for(int n=1;n<=3;n++){
            var r=new Rect(95+(n-1)*83,412,79,29);
            string label="回退 "+n+" 次";
            if(history.Count<n||stages.Going!=0){
                if(draw)TextAt(r,label,dim,true);
            }else if(Button(draw,down,30+n,r,label,tile)){LocalCommand(9,n);return;}
        }
        if(navigation){ShowStages(draw,down);return;}
        var opts=Options();int pages=Math.Max(1,(opts.Count+PageSize-1)/PageSize);
        page=Mathf.Clamp(page,0,pages-1);
        if(draw)TextAt(new Rect(204,189,68,28),(page+1)+" / "+pages,dim,true);
        if(Button(draw,down,24,new Rect(272,189,32,28),"‹",tile))page=(page+pages-1)%pages;
        if(Button(draw,down,25,new Rect(308,189,32,28),"›",tile))page=(page+1)%pages;
        if(draw&&opts.Count==0){
            TextAt(new Rect(13,230,330,27),onlyLinks?"暂未识别阶段入口":"没有可用触点",dim);
            TextAt(new Rect(13,261,330,27),"可操作模型，观察可用触点是否变化。",dim);
        }
        for(int i=0;i<PageSize&&page*PageSize+i<opts.Count;i++){
            var a=opts[page*PageSize+i];int y=224+i*34;
            string tag=a.route!=""?a.route:a.kind;
            if(Button(draw,down,100+a.index*2,new Rect(10,y,258,29),(a.index+1)+"   "+Short(a.name,10)+"  ·  "+Short(tag,8),a.index==cmd.selected?accent:tile))SelectArea(a);
            if(Button(draw,down,101+a.index*2,new Rect(273,y,67,29),a.tap?"触发":"定位",a.tap?accent:tile)){
                SelectArea(a);if(a.tap)LocalCommand(1,a.index);
            }
        }
        if(draw){
            var sel=snap.areas.FirstOrDefault(a=>a.index==cmd.selected);
            string sub=sel==null?"点行查看依据，问号仅为候选":sel.name+"  "+sel.kind+"  "+(sel.evidence==""?sel.detail:sel.evidence);
            string bottom=Time.realtimeSinceStartup<messageUntil?message:snap.wait!=""?snap.wait:"拖动标题移动    Ctrl + Alt + T 显隐";
            TextAt(new Rect(12,360,327,24),sub,dim);
            TextAt(new Rect(12,383,327,24),bottom,Color.white);
        }
    }
    void ShowStages(bool draw,bool down){
        var list=stages.Buttons;
        int count=Math.Max(1,(list.Count+PageSize-1)/PageSize);
        page=Mathf.Clamp(page,0,count-1);
        if(draw)TextAt(new Rect(204,189,68,28),(page+1)+"/"+count,dim,true);
        if(Button(draw,down,24,new Rect(272,189,32,28),"‹",tile))page=(page+count-1)%count;
        if(Button(draw,down,25,new Rect(308,189,32,28),"›",tile))page=(page+1)%count;
        for(int i=0;i<PageSize&&page*PageSize+i<list.Count;i++){
            var d=list[page*PageSize+i];int y=224+i*34;
            bool here=d.id==snap.stage;
            string label="S"+d.id+"   "+Short(d.label,8);
            string tag=here?"当前":!d.available?"暂无路线":(d.predicted?"推测 ":"")+d.steps+" 步";
            if(Button(draw,down,10000+d.id*2,new Rect(10,y,230,29),label+"  ·  "+tag,here?accent:tile))preview=d.id;
            if(!d.available||stages.Going!=0){
                if(draw)TextAt(new Rect(244,y,96,29),here?"所在阶段":stages.Going==d.id?"导航中":"—",dim,true);
            }else if(Button(draw,down,10001+d.id*2,new Rect(244,y,96,29),d.manual?"引导前往":d.predicted?"尝试前往":"前往 S"+d.id,d.predicted?alert:accent)){
                preview=d.id;LocalCommand(7,d.id);
            }
        }
        if(list.Count<=1){
            if(draw)TextAt(new Rect(12,265,322,28),"暂无其他阶段，可从线索入口试一次",dim,true);
            if(Button(draw,down,27,new Rect(62,303,220,30),"查看阶段线索",tile)){navigation=false;onlyLinks=true;page=0;}
        }
        if(stages.Going!=0){
            if(draw)TextAt(new Rect(12,367,243,33),stages.Status,Color.white);
            if(Button(draw,down,28,new Rect(257,369,83,30),"取消导航",alert))LocalCommand(8,0);
        }else if(draw){
            var dest=list.FirstOrDefault(d=>d.id==preview);
            var info=dest==null?"点阶段名查看路线，橙色为推测":dest.path+(dest.available?"   经 "+dest.via:"");
            TextAt(new Rect(12,360,327,24),info,dim);
            TextAt(new Rect(12,383,327,24),Time.realtimeSinceStartup<messageUntil?message:snap.wait!=""?snap.wait:!String.IsNullOrEmpty(stages.Status)?stages.Status:"拖动标题移动    Ctrl + Alt + T 显隐",Color.white);
        }
    }
    static string Short(string s,int count){return String.IsNullOrEmpty(s)?"—":s.Length<=count?s:s.Substring(0,count-1)+"…";}
}
}
