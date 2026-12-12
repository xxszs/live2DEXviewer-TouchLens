using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
namespace TouchLens {
class Window:Form {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    static readonly Color paper=Color.FromArgb(244,247,248), ink=Color.FromArgb(27,43,55), muted=Color.FromArgb(83,103,117),
        green=Color.FromArgb(0,113,110),violet=Color.FromArgb(97,69,171);
    Channel channel;Request req=new Request();Snapshot snap;
    JavaScriptSerializer js=new JavaScriptSerializer();
    System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
    Label status,summary,note,last,detail,track,clock,toast,path;
    ComboBox slots,layers;
    Button[] modes=new Button[3];
    ListView list;Button trigger,pause,setup,remove,reset,finish;
    TrackBar seek;bool filling,dragging,online,ok,installed;
    List<Button> rates=new List<Button>();
    List<int> slotIds=new List<int>(), trackIds=new List<int>();
    TextBox search; CheckBox only; string sent="";
    ToolTip hint=new ToolTip{AutoPopDelay=15000,InitialDelay=250};
    readonly Button[] goals=new Button[4];
    readonly Button[] undo=new Button[3];
    Label historyLabel;
    Button previousPage,nextPage,cancelRoute;
    Label routeLine,stagePage;
    int page;
    string stageKey="";
    string listKey="";long messageUntil;
    static int Stamp(){return unchecked((int)(DateTime.UtcNow.Ticks/10000));}
    static long Now(){return DateTime.UtcNow.Ticks/10000;}
    [STAThread]public static void Main(string[] args){
        SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        bool first;using(var mutex=new Mutex(true,@"Local\TouchLens.Panel.3"
#if TEST
            +".test"
#endif
            ,out first)){
            if(!first){
#if TEST
                throw new Exception("Panel checks already running.");
#else
                MessageBox.Show("控制台已在运行。");return;
#endif
            }
            try{
#if TEST
                PanelChecks.Run();
                using(var w=new Window()){w.Sample();}
#else
                Application.Run(new Window());
#endif
            }catch(Exception e){
#if TEST
                Console.WriteLine(e); Environment.ExitCode=1;
#else
                MessageBox.Show(e.Message,"TouchLens");
#endif
            }
        }
    }
    T Make<T>(string text,int x,int y,int w,int h) where T:Control,new(){
        T c=new T{Text=text,Bounds=new Rectangle(x,y,w,h),ForeColor=ink,Margin=Padding.Empty};
        Controls.Add(c);return c;
    }
    Label L(string t,int x,int y,int w,int h,float size,Color color,bool bold=false){
        var l=Make<Label>(t,x,y,w,h);l.Font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        l.AutoEllipsis=true;l.ForeColor=color;l.TextAlign=ContentAlignment.MiddleLeft;l.UseMnemonic=false;return l;
    }
    Button B(string s,int x,int y,int w,int h,Action action){
        var b=Make<Button>(s,x,y,w,h);b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;
        b.BackColor=Color.White;b.Cursor=Cursors.Hand;b.Click+=delegate{try{action();}catch(Exception e){MessageBox.Show(this,e.Message,"TouchLens");}};return b;
    }
    void Accent(Button b,bool yes){b.BackColor=yes?green:Color.White;b.ForeColor=yes?Color.White:ink;}
    ComboBox C(int x,int y,int w){
        var c=Make<ComboBox>("",x,y,w,27);c.DropDownStyle=ComboBoxStyle.DropDownList;c.FlatStyle=FlatStyle.Flat;return c;
    }
    Window(){
        channel=new Channel(
#if TEST
            "UITest"
#endif
        );
        req.pid=Process.GetCurrentProcess().Id;
        AutoScaleMode=AutoScaleMode.None;Font=new Font("Microsoft YaHei UI",14,GraphicsUnit.Pixel);
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor=paper;Text="触点控制台   /   TouchLens 1.4";StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;ClientSize=new Size(524,839);
        L("触点控制台",18,12,160,34,23,ink,true);
        status=L("正在检查",184,16,222,27,13,green,true);
        var top=Make<CheckBox>("置顶",442,14,70,30);top.CheckedChanged+=delegate{TopMost=top.Checked;};
        slots=C(18,58,104);slots.Items.Add("自动选择");slots.SelectedIndex=0;
        slots.SelectedIndexChanged+=delegate{if(!filling){req.slot=slots.SelectedIndex<=0?-1:slotIds[slots.SelectedIndex-1];Normal();req.layer=-1;trackIds.Clear();}};
        summary=L("等待 Live2DViewerEX",135,55,246,28,14,ink,true);
        B("显示内置面板",383,54,123,30,()=>Command(6,0));
        L("触点显示",18,92,91,30,14,ink,true);
        modes[0]=B("中心按钮",117,91,134,32,()=>Mode(0));
        modes[1]=B("区域框",254,91,124,32,()=>Mode(1));
        modes[2]=B("隐藏",381,91,125,32,()=>Mode(2));
        Mode(0);
        L("检索",18,127,42,28,13,ink);
        search=Make<TextBox>("",62,130,158,26);
        hint.SetToolTip(search,"可输入区域名、动作名、前进、返回、S1 等");
        only=Make<CheckBox>("阶段线索",233,128,101,27);
        note=L("",338,127,170,28,13,muted);
        list=Make<ListView>("",18,157,488,159);list.BorderStyle=BorderStyle.None;list.View=View.Details;
        list.ShowItemToolTips=true;
        list.GridLines=false;list.FullRowSelect=true;list.MultiSelect=false;list.HideSelection=false;list.HeaderStyle=ColumnHeaderStyle.Nonclickable;
        list.Columns.Add("编号",48);list.Columns.Add("触发区域",131);list.Columns.Add("操作方式",161);list.Columns.Add("阶段去向",121);
        list.SelectedIndexChanged+=delegate{if(!filling)Details();};
        list.DoubleClick+=delegate{if(trigger.Enabled)Command(1,req.selected);};
        detail=L("选择区域查看动作",18,322,371,44,13,muted);
        trigger=B("触发点击",396,326,110,34,()=>Command(1,req.selected));trigger.Enabled=false;
        last=L("C 点击    S 滑动或抚摸    橙色为悬停或选中",18,368,490,23,13,green);
        L("动画播放",18,402,84,26,16,ink,true);
        layers=C(100,402,118);layers.Items.Add("全部轨道");layers.SelectedIndex=0;
        layers.SelectedIndexChanged+=delegate{if(!filling){req.layer=layers.SelectedIndex<=0?-1:trackIds[layers.SelectedIndex-1];UpdatePlayback();}};
        pause=B("暂停",227,398,72,32,()=>{req.paused=!req.paused;PaintSpeed();});Accent(pause,true);
        reset=B("恢复原速",306,398,93,32,Normal);
        finish=B("结束动画",406,398,100,32,EndMotion);
        finish.BackColor=Color.FromArgb(255,228,217);finish.ForeColor=Color.FromArgb(157,54,24);
        int i=0;
        foreach(int v in new[]{25,50,100,150,200,300,400}){
            int val=v;Button b=B((v/100.0).ToString("0.##")+"×",18+i*71,440,62,32,()=>{req.speed=val;req.paused=false;PaintSpeed();});b.Tag=val;rates.Add(b);i++;
        }
        track=L("等待动画",18,481,311,25,13,ink,true);
        clock=L("—",332,481,174,25,13,muted);clock.TextAlign=ContentAlignment.MiddleRight;
        seek=Make<TrackBar>("",13,508,498,37);seek.Maximum=1000;seek.TickStyle=TickStyle.None;seek.AutoSize=false;
        seek.MouseDown+=delegate{dragging=true;};seek.MouseUp+=delegate{dragging=false;Command(2,seek.Value);};
        seek.KeyUp+=delegate{Command(2,seek.Value);};
        B("回开头",18,547,74,31,()=>Command(2,0));
        B("− 0.1 s",98,547,65,31,()=>Command(3,-100));B("+ 0.1 s",169,547,65,31,()=>Command(3,100));
        hint.SetToolTip(B("解卡",240,547,66,31,()=>{Normal();Command(5,0);}),"恢复原速。若动作已经结束，释放剩余计时或停止正在阻塞的模型语音。");
        toast=L("定位作用于首条轨道",309,546,197,32,12,muted);toast.TextAlign=ContentAlignment.MiddleRight;
        path=L("",18,588,488,24,12,muted);
        setup=B("安装扩展",18,621,119,37,()=>Install(true));Accent(setup,true);
        B("启动桌宠",145,621,117,37,()=>Process.Start(new ProcessStartInfo("steam://rungameid/616720"){UseShellExecute=true}));
        B("选择目录",270,621,113,37,Choose);
        remove=B("移除扩展",391,621,115,37,()=>Install(false));
        foreach(Control ctrl in Controls)if(ctrl.Top>=127)ctrl.Top+=155;
        L("阶段导航",18,131,90,26,16,ink,true);
        stagePage=L("",114,131,188,26,13,muted);
        cancelRoute=B("取消导航",313,130,101,27,()=>Command(8,0));
        previousPage=B("‹",422,130,39,27,()=>{page--;ShowGoals();});
        nextPage=B("›",466,130,40,27,()=>{page++;ShowGoals();});
        for(int j=0;j<4;j++){
            int idx=j;goals[j]=B("",18+j*124,163,116,50,()=>Go(idx));goals[j].UseMnemonic=false;
        }
        routeLine=L("",18,215,488,23,13,muted);
        historyLabel=L("",18,241,159,32,14,ink,true);
        for(int j=0;j<3;j++){
            int n=j+1;
            undo[j]=B("回退 "+n+" 次",178+111*j,241,106,32,()=>Command(9,n));
            hint.SetToolTip(undo[j],"恢复到倒数第 "+n+" 次点击之前的触点和动画。脚本、声音与存档不回退。");
        }
        PaintSpeed();CheckInstall();Offline();
        FormClosing+=delegate{req.pid=0;channel.Write(true,js.Serialize(req));timer.Stop();channel.Dispose();};
        timer.Interval=95;timer.Tick+=delegate{Pulse();};timer.Start();
        using(var g=CreateGraphics()){
            var screen=Screen.FromControl(this).WorkingArea;
            float factor=Math.Min(g.DpiX/96f,Math.Min((screen.Height-65)/839f,(screen.Width-25)/524f));
            if(Math.Abs(factor-1)>0.025f){
                Scale(new SizeF(factor,factor));
                foreach(Control ctrl in Controls)ctrl.Font=new Font(ctrl.Font.FontFamily,ctrl.Font.Size*factor,ctrl.Font.Style,GraphicsUnit.Pixel);
                int[] widths={48,131,161,121};for(int k=0;k<4;k++)list.Columns[k].Width=(int)(widths[k]*factor);
            }
        }
    }
    void Go(int idx){
        var d=goals[idx].Tag as Destination;
        if(d!=null&&d.available&&snap!=null&&snap.going==0)Command(7,d.id);
    }
    void ShowGoals(){
        int count=snap==null?0:snap.clicks;
        historyLabel.Text="点击记录    "+count+" 次";
        for(int i=0;i<3;i++){
            undo[i].Enabled=count>i&&snap.going==0&&req.seq==snap.seq;
            Accent(undo[i],undo[i].Enabled);
        }
        var all=snap==null?new List<Destination>():snap.destinations;
        int pages=Math.Max(1,(all.Count+3)/4);
        page=Math.Min(pages-1,Math.Max(0,page));
        bool busy=snap!=null&&snap.going!=0;
        string key=page+"|"+(snap==null?"":snap.stage+"|"+snap.going)+"|"+String.Join("|",all.Select(d=>d.id+d.label+d.path+d.predicted+d.manual+d.available));
        if(stageKey!=key){
            stageKey=key;
            previousPage.Enabled=page>0;nextPage.Enabled=page+1<pages;
            cancelRoute.Enabled=busy;cancelRoute.BackColor=busy?Color.MistyRose:Color.White;
            stagePage.Text=all.Count==0?"等待模型":"当前 S"+snap.stage+"    "+all.Count+" 个阶段    "+(page+1)+"/"+pages;
            for(int i=0;i<4;i++){
                var b=goals[i];int j=page*4+i;
                if(j>=all.Count){b.Visible=false;b.Tag=null;continue;}
                var d=all[j];string name=d.label??"";
                b.Visible=true;b.Tag=d;
                string head=d.id==snap.stage?"当前 S"+d.id:d.id==snap.going?"目标 S"+d.id:d.available?"前往 S"+d.id:"S"+d.id;
                string sub=d.id==snap.stage?(name.Length>7?name.Substring(0,6)+"…":name):
                    !d.available?"暂无路线":(d.predicted?"推测":d.manual?"手势引导":"已走过")+" · "+d.steps+" 步";
                b.Text=head+"\n"+sub;
                b.Enabled=d.available&&!busy;
                b.BackColor=!d.available?Color.FromArgb(226,234,237):d.predicted?Color.FromArgb(255,235,205):green;
                b.ForeColor=!d.available?ink:d.predicted?Color.FromArgb(126,67,12):Color.White;
                hint.SetToolTip(b,d.path+"  "+name+(d.available?"\n首个入口  "+d.via:"")+(d.manual?"  需要配合手势":""));
            }
        }
        routeLine.Text=snap==null?"载入模型后会在这里列出目标阶段。":!String.IsNullOrEmpty(snap.progress)?snap.progress:
            all.Count<2?"暂未发现其他阶段，可先操作下方触点。":"悬停查看路线，橙色按钮为配置推测。";
        routeLine.ForeColor=busy?green:muted;
    }
    void Mode(int mode){req.display=mode;for(int i=0;i<modes.Length;i++)Accent(modes[i],i==mode);}
    void EndMotion(){
        int target=req.layer;
        Normal();
        Command(4,target);
    }
    void Normal(){req.paused=false;req.speed=100;PaintSpeed();}
    void PaintSpeed(){foreach(Button b in rates)Accent(b,req.speed==(int)b.Tag);pause.Text=req.paused?"继续":"暂停";}
    void CheckInstall(){
        ok=Setup.Compatible();installed=Setup.Installed();
        path.Text=(ok?"2026.11.20   ·   ":"版本不匹配   ·   ")+Setup.Root;
        remove.Enabled=Setup.Any();setup.Enabled=ok&&!installed;setup.Text=installed?"已安装":Setup.Previous()?"升级扩展":"安装扩展";Accent(setup,!installed);
    }
    void Choose(){
        using(var d=new FolderBrowserDialog{Description="选择包含 bin 的 Live2DViewerEX 文件夹",SelectedPath=Setup.Root,ShowNewFolderButton=false})
            if(d.ShowDialog()==DialogResult.OK){Setup.Root=d.SelectedPath;CheckInstall();if(!online)Offline();}
    }
    void Install(bool on){
        try{Setup.Change(on);CheckInstall();Offline();}
        catch(UnauthorizedAccessException){MessageBox.Show("没有该目录的写入权限。可退出面板，右键以管理员身份运行一次，完成安装或移除。平时请用普通权限运行。");}
    }
    void Offline(){
        online=false;snap=null;list.Items.Clear();listKey="";detail.Text="选择区域查看动作";trigger.Enabled=false;
        status.Text=installed?"等待连接":"尚未安装";summary.Text=ok?"Live2DViewerEX":"请检查安装目录";
        finish.Enabled=false;
        note.Text=!ok?"请选择适配版本的安装目录。":installed?"请启动桌宠。若已在运行，请从托盘退出后重启。":"从托盘退出桌宠，安装扩展后点「启动桌宠」。";
        if(ok&&Setup.Previous()){status.Text="可升级至 1.4";note.Text="请退出旧控制台和桌宠，点「升级扩展」，再启动桌宠。";}
        page=0;ShowGoals();
        last.Text=note.Text;note.Text="等待连接";
        track.Text="等待动画";clock.Text="—";seek.Enabled=false;seek.Value=0;
        req.selected=-1;req.token=0;Normal();
    }
    void Publish(){
        if(sent!=req.Key()){sent=req.Key();req.revision++;}
        req.stamp=Stamp();channel.Write(true,js.Serialize(req));
    }
    void Pulse(){
        try{
            Publish();
            string s=channel.Read(false);if(s==null)return;
            var data=js.Deserialize<Snapshot>(s);
            if(data==null||Math.Abs((long)unchecked(Stamp()-data.stamp))>2500){if(online)Offline();return;}
            Render(data);
        }catch(Exception e){note.Text=e.Message;}
    }
    void Command(int op,int val){
        if(!online||snap==null||snap.slot<0){Say("尚未连接模型");return;}
        if((op==2||op==3)&&!seek.Enabled){Say("当前没有可定位的动作");return;}
        req.op=op;req.value=val;req.startStage=snap.stage;req.historyId=snap.historyId;req.seq++;Publish();
        foreach(var b in undo)b.Enabled=false;
    }
    void Say(string v){toast.Text=v;messageUntil=Now()+2600;}
    void Details(){
        req.selected=list.SelectedItems.Count==0?-1:(int)list.SelectedItems[0].Tag;
        Area a=req.selected<0||snap==null||req.selected>=snap.areas.Count?null:snap.areas[req.selected];
        trigger.Enabled=a!=null&&a.active&&a.tap;
        detail.Text=a==null?"选择区域查看动作和阶段依据":a.evidence==""?a.detail:a.evidence+"  /  "+a.detail;
        hint.SetToolTip(detail,detail.Text);
    }
    void Render(Snapshot s){
        online=true;
        if(snap!=null&&s.seq!=snap.seq&&s.result!="")Say(s.result);
        if(snap!=null&&(s.token!=snap.token||s.slot!=snap.slot)){Normal();req.layer=-1;trackIds.Clear();listKey="";list.Items.Clear();Details();}
        if(req.token!=s.token){page=0;stageKey="";}
        req.token=s.token;snap=s;ShowGoals();
        status.Text="●  已连接    "+s.engine;summary.Text=s.slot<0?"等待模型":"#"+(s.slot+1)+"   "+s.title;
        filling=true;
        try{
            if(s.settings!=null&&s.settings.revision==req.revision&&s.seq==req.seq&&req.Key()==sent){
                var v=s.settings;
                req.layer=v.layer;req.slot=v.slot;req.speed=v.speed;req.paused=v.paused;
                req.selected=v.selected;Mode(v.display);PaintSpeed();sent=req.Key();
            }
            if(!slotIds.SequenceEqual(s.slots)){
                slotIds=s.slots;slots.Items.Clear();slots.Items.Add("自动选择");foreach(int n in slotIds)slots.Items.Add("模型 "+(n+1));
                slots.SelectedIndex=slotIds.IndexOf(req.slot)+1;if(slots.SelectedIndex==0)req.slot=-1;
            }
            var ids=s.tracks.Select(x=>x.layer).ToList();
            if(!trackIds.SequenceEqual(ids)||layers.Items.Count!=ids.Count+1){
                trackIds=ids;layers.Items.Clear();layers.Items.Add("全部轨道");
                foreach(int n in ids)layers.Items.Add("轨道 "+n);
                layers.SelectedIndex=ids.IndexOf(req.layer)+1;
                if(layers.SelectedIndex==0){if(req.layer>=0)Normal();req.layer=-1;}
            }
            if(!slots.DroppedDown)slots.SelectedIndex=slotIds.IndexOf(req.slot)+1;
            if(!layers.DroppedDown)layers.SelectedIndex=trackIds.IndexOf(req.layer)+1;
            string query=search.Text.Trim();
            string key=query+only.Checked+string.Join("|",s.areas.Select(a=>a.name+a.kind+a.active+a.visible+a.detail+a.route+a.evidence));
            if(key!=listKey){
                int prev=req.selected;listKey=key;list.BeginUpdate();list.Items.Clear();
                foreach(var a in s.areas){
                    if(only.Checked&&(!a.active||a.direction==0))continue;
                    string hay=a.name+" "+a.kind+" "+a.detail+" "+a.route+" "+a.evidence+(a.direction==1?" 前进":"");
                    if(query!=""&&hay.IndexOf(query,StringComparison.OrdinalIgnoreCase)<0)continue;
                    string kind=!a.active?"已禁用":!a.visible?"未显示  "+a.kind:a.kind;
                    var row=new ListViewItem(new[]{(a.index+1).ToString("00"),a.name,kind,a.route});
                    row.Tag=a.index;row.ToolTipText=hay;
                    row.ForeColor=!a.active||!a.visible?Color.Gray:a.drag?violet:a.tap?green:ink;
                    list.Items.Add(row);if(a.index==prev)row.Selected=true;
                }
                list.EndUpdate();Details();
            }
            foreach(ListViewItem row in list.Items){
                row.BackColor=(int)row.Tag==s.hover?Color.FromArgb(255,227,195):Color.White;
                if(row.Selected!=((int)row.Tag==req.selected)){row.Selected=(int)row.Tag==req.selected;if(row.Selected)Details();}
            }
        }finally{filling=false;}
        var hot=s.areas.FirstOrDefault(a=>a.index==s.hover);
        note.Text="S"+s.stage+"   ·   "+list.Items.Count+" 项   "+(hot==null?"":hot.name);
        last.Text=s.gesture==""?"可直接在按钮上点击或沿白线方向滑动":"最近手势    "+s.gesture;
        if(s.gesture==""&&req.display!=0)last.Text="按模型支持的方式操作，最近手势将显示在这里";
        if(s.notice!="")last.Text=s.notice;
        if(hot!=null)last.Text="指向   "+hot.name+"   ·   "+hot.kind+"   "+hot.route;
        if(!String.IsNullOrEmpty(s.wait))last.Text=s.wait+"    ·    可点「解卡」释放等待";
        UpdatePlayback();
    }
    void UpdatePlayback(){
        if(snap==null)return;
        var t=snap.tracks.FirstOrDefault(x=>req.layer<0||x.layer==req.layer);
        track.Text=t==null?"等待动画":"轨道 "+t.layer+"   "+t.title;
        seek.Enabled=t!=null&&t.duration>0;finish.Enabled=t!=null;
        clock.Text=seek.Enabled?t.time.ToString("0.00")+"  /  "+t.duration.ToString("0.00")+" s":"—";
        if(!dragging)seek.Value=seek.Enabled?Math.Max(0,Math.Min(1000,(int)(1000*t.time/t.duration))):0;
        if(Now()>messageUntil)toast.Text=req.layer<0?"定位首轨 · 结束全部动作":"仅控制选中轨道";
    }
#if TEST
    void Sample(){
        timer.Stop();var h=Handle;foreach(Control c in Controls){var child=c.Handle;}
        var s=new Snapshot{slot=0,slots=new List<int>{0},title="示例模型",engine="Spine 4.1",token=1,stamp=Stamp(),hover=1,gesture="头发  ·  横滑"};
        s.areas.Add(new Area{index=0,name="头部",kind="点击",active=true,tap=true,detail="点击 TapHead"});
        s.stage=2;s.areas.Add(new Area{index=1,name="头发",kind="横向滑动 · 点击",active=true,drag=true,tap=true,detail="点击 TapHair    /    开始 Drag",direction=-1,route="返回 S1",evidence="曾到 S1"});
        s.destinations.Add(new Destination{id=1,available=true,steps=1,label="初始阶段",via="返回",path="S2 → S1"});
        s.destinations.Add(new Destination{id=2,label="弹奏",path="当前阶段"});
        s.destinations.Add(new Destination{id=3,available=true,steps=1,label="互动",manual=true,via="右手",path="S2 → S3"});
        s.destinations.Add(new Destination{id=4,available=true,predicted=true,steps=2,label="结尾",via="右手",path="S2 → S3 → S4"});
        s.tracks.Add(new Track{layer=0,title="Motion_01",duration=4,time=1.5f});
        channel.Write(false,js.Serialize(s));Pulse();list.Items[1].Selected=true;Details();
        if(!online||list.Items.Count!=2||seek.Value!=375||!trigger.Enabled)throw new Exception("UI state "+note.Text);
        Command(2,500);if(js.Deserialize<Request>(channel.Read(true)).value!=500)throw new Exception("command");
        if(req.display!=0)throw new Exception("default mode");
        for(int i=2;i>=0;i--){Mode(i);Pulse();if(js.Deserialize<Request>(channel.Read(true)).display!=i)throw new Exception("mode");}
        req.paused=true;req.speed=150;EndMotion();
        var end=js.Deserialize<Request>(channel.Read(true));
        if(end.op!=4||end.value!=-1||end.paused||end.speed!=100)throw new Exception("end command");
        only.Checked=true;search.Text="返回";Pulse();if(list.Items.Count!=1||(int)list.Items[0].Tag!=1)throw new Exception("filter");list.Items[0].Selected=true;Details();if(req.selected!=1)throw new Exception("wrong target");
        search.Text="";only.Checked=false;Pulse();
        Console.WriteLine("PASS filter, original index, display modes and end request");
        Go(3);var jump=js.Deserialize<Request>(channel.Read(true));
        if(jump.op!=7||jump.value!=4||goals[1].Enabled)throw new Exception("jump");
        s.going=4;Render(s);if(!cancelRoute.Enabled||goals[0].Enabled)throw new Exception("cancel");
        s.going=0;Render(s);Console.WriteLine("PASS stage buttons and cancellation");
        s.clicks=2;s.historyId=71;s.seq=req.seq;Render(s);
        if(!undo[1].Enabled||undo[2].Enabled)throw new Exception("undo limit");
        Command(9,2);var u=js.Deserialize<Request>(channel.Read(true));
        if(u.historyId!=71||u.op!=9||u.value!=2||undo[0].Enabled)throw new Exception("undo request");
        s.seq=req.seq;s.clicks=3;s.going=4;Render(s);
        if(undo[0].Enabled)throw new Exception("undo during route");
        s.going=0;Render(s);
        if(!undo[2].Enabled)throw new Exception("undo button");
        Console.WriteLine("PASS undo buttons, limit, navigation lock and request");
        path.Text="TouchLens 1.4    ·    示例数据    /    Sample session";
        status.Text="●  示例    Spine 4.1";setup.Text="已安装";setup.Enabled=false;Accent(setup,false);
        // WinForms DrawToBitmap omits the text of native dropdowns on some desktops.
        foreach(var combo in new[]{slots,layers}){
            combo.Hide();var text=L(combo==slots?" 自动选择  ▾":" 全部轨道  ▾",combo.Left,combo.Top,combo.Width,combo.Height,13,ink);
            text.BackColor=Color.White;text.Font=combo.Font;text.BringToFront();var labelHandle=text.Handle;
        }
        using(var bitmap=new Bitmap(Width,Height)){DrawToBitmap(bitmap,new Rectangle(0,0,Width,Height));bitmap.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"panel.png"),System.Drawing.Imaging.ImageFormat.Png);}
        Console.WriteLine("PASS panel and command");
    }
#endif
}
}
