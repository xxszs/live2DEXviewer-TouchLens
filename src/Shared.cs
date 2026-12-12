using System;
using System.Collections.Generic;
using System.Text;
using System.Runtime.InteropServices;
using System.Threading;
namespace TouchLens {
public class Request {
    public int pid, stamp, slot=-1, layer=-1, speed=100, seq, op, value, token, selected=-1;
    public int display, revision,startStage,historyId; // 0 center buttons, 1 native bounds, 2 hidden
    public string Key(){return speed+"/"+paused+"/"+layer+"/"+display+"/"+slot+"/"+selected;}
    public bool paused;
}
public class Area {
    public string name="", kind="", detail="", action="";
    public string route="", evidence="";
    public int direction;
    public bool active, visible=true, drag, tap;
    public int order, index;
}
public class Track {
    public int layer;
    public string title="";
    public float time, duration;
}
public class Destination {
    public int id,steps;
    public bool predicted,manual,available;
    public string label="",via="",path="";
}
public class Snapshot {
    public int stamp,slot=-1,token,hover=-1,seq;
    public int stage;
    public int going,historyId,clicks;
    public string progress="";
    public List<Destination> destinations=new List<Destination>();
    public Request settings;
    public string wait="";
    public string engine="",title="",notice="",gesture="",result="";
    public List<int> slots=new List<int>();
    public List<Area> areas=new List<Area>();
    public List<Track> tracks=new List<Track>();
}
// One writer per half. A sequence counter prevents partial reads across processes.
public sealed class Channel : IDisposable {
    const int Size=524288;
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern IntPtr CreateFileMapping(IntPtr f,IntPtr a,uint p,uint hi,uint lo,string name);
    [DllImport("kernel32.dll",SetLastError=true)] static extern IntPtr MapViewOfFile(IntPtr m,uint a,uint hi,uint lo,UIntPtr count);
    [DllImport("kernel32.dll")] static extern bool UnmapViewOfFile(IntPtr p);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    IntPtr handle,ptr;
    public Channel(string suffix="") {
        handle=CreateFileMapping(new IntPtr(-1),IntPtr.Zero,4,0,Size,@"Local\Live2DViewerEX.TouchLens.7"+suffix);
        if(handle!=IntPtr.Zero) ptr=MapViewOfFile(handle,6,0,0,new UIntPtr(Size));
        if(ptr==IntPtr.Zero){int e=Marshal.GetLastWin32Error(); Dispose(); throw new Exception("共享通道不可用 "+e);}
    }
    public void Write(bool panel,string json) {
        var bytes=Encoding.UTF8.GetBytes(json);
        int off=panel?0:16384;
        if(bytes.Length>(panel?16384:Size-16384)-8)throw new Exception("区域信息过多");
        int seq=(Marshal.ReadInt32(ptr,off)&~1)+1;
        Marshal.WriteInt32(ptr,off,seq); Thread.MemoryBarrier();
        Marshal.WriteInt32(ptr,off+4,bytes.Length);
        Marshal.Copy(bytes,0,IntPtr.Add(ptr,off+8),bytes.Length);
        Thread.MemoryBarrier(); Marshal.WriteInt32(ptr,off,seq+1);
    }
    public int Version(bool panel){return Marshal.ReadInt32(ptr,panel?0:16384);}
    public string Read(bool panel) {
        int off=panel?0:16384;
        int seq=Marshal.ReadInt32(ptr,off);
        if((seq&1)!=0 || seq==0)return null;
        Thread.MemoryBarrier();
        int len=Marshal.ReadInt32(ptr,off+4);
        if(len<1||len>(panel?16384:Size-16384)-8)return null;
        byte[] bytes=new byte[len];
        Marshal.Copy(IntPtr.Add(ptr,off+8),bytes,0,len);
        Thread.MemoryBarrier();
        return seq==Marshal.ReadInt32(ptr,off)?Encoding.UTF8.GetString(bytes):null;
    }
    public void Dispose(){if(ptr!=IntPtr.Zero)UnmapViewOfFile(ptr);if(handle!=IntPtr.Zero)CloseHandle(handle);ptr=handle=IntPtr.Zero;}
}
}
