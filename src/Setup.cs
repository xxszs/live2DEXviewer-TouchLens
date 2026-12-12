using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
namespace TouchLens {
static class Setup {
    public const string Default=@"C:\Program Files (x86)\Steam\steamapps\common\Live2DViewerEX";
    public static string Root=Default;
    static string Data {get{return Path.Combine(Root,@"bin\lw\lw_Data");}}
    static string Dll {get{return Path.Combine(Data,@"Managed\TouchLens.dll");}}
    static string[] Files {get{return new[]{Path.Combine(Data,"ScriptingAssemblies.json"),Path.Combine(Data,"RuntimeInitializeOnLoads.json")};}}
    static string Hash(string path){using(var sha=SHA256.Create())using(var f=File.OpenRead(path))return BitConverter.ToString(sha.ComputeHash(f)).Replace("-","");}
    public static bool Compatible(){
        string host=Path.Combine(Data,@"Managed\Assembly-CSharp.dll");
        return File.Exists(host)&&Hash(host)=="D5EBBEC9B7E14D8D408FE092D5E4B5C58876AB910A148D9C315828EF51A508CB";
    }
    const string V1="649EE40F69BCFDFCC1807995CA0E6A9706F7BAEF7B5AAC6B9F17CDD4274FB147";
    const string V11="9F3B00CBD1FBA705B85BA5561022CB930F3FE7B212E4EBCDE95195097D896E50";
    const string V12="A3FF4B5EABAC0C326687E14AE04EFD51A36B9E955BF5D3619DA50112D8AEAA51";
    const string V13="0FCF75E7B8CBC871CEB9E13FB3252AF944BE927519E46FB730F4E750D77C8CB2";
    const string V14="CC5F5034C261D119D8898F7568B81FA683339D2E4C7DA64D31BD464538E37D3B";
    public static bool Previous(){if(!File.Exists(Dll))return false;string h=Hash(Dll);return h==V1||h==V11||h==V12||h==V13||h==V14;}
    public static bool Installed(){return File.Exists(Dll)&&File.ReadAllBytes(Dll).SequenceEqual(Bytes())&&Files.All(f=>File.Exists(f)&&File.ReadAllText(f).Contains("TouchLens"));}
    public static bool Any(){return File.Exists(Dll)||Files.Any(f=>File.Exists(f)&&File.ReadAllText(f).Contains("TouchLens"));}
    static byte[] Bytes(){
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("TouchLens.dll"))
        using(var b=new MemoryStream()){s.CopyTo(b);return b.ToArray();}
    }
    static void Write(string file,byte[] bytes){
        if(bytes==null){if(File.Exists(file))File.Delete(file);return;}
        var temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{File.WriteAllBytes(temp,bytes);if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);}
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
    internal static byte[] Modify(byte[] input,int idx,bool install){
        var js=new JavaScriptSerializer();
        var d=js.Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(input).TrimStart('\ufeff'));
        if(idx==0){
            var names=(ArrayList)d["names"];var types=(ArrayList)d["types"];
            if(names.Count!=types.Count)throw new Exception("程序集清单不匹配");
            int i=names.IndexOf("TouchLens.dll");
            if(i>=0){names.RemoveAt(i);types.RemoveAt(i);}
            else if(!install)return input;
            if(install){names.Add("TouchLens.dll");types.Add(16);}
        }else{
            var root=(ArrayList)d["root"];
            int i=root.Count;
            for(int n=i-1;n>=0;n--)if((string)((Dictionary<string,object>)root[n])["assemblyName"]=="TouchLens")root.RemoveAt(n);
            if(install)root.Add(new {assemblyName="TouchLens",nameSpace="TouchLens",className="Entry",methodName="Boot",loadTypes=1,isUnityClass=false});
            else if(root.Count==i)return input;
        }
        return Encoding.UTF8.GetBytes(js.Serialize(d));
    }
    public static void Change(bool install){
        if(Process.GetProcessesByName("lw").Length>0)throw new Exception("请从托盘完全退出 Live2DViewerEX 后再操作。");
        if(!File.Exists(Path.Combine(Data,@"..\lw.exe"))||!Files.All(File.Exists))throw new Exception("请选中 Live2DViewerEX 的安装根目录。");
        if(install&&!Compatible())throw new Exception("此扩展只适配已测试的 2026.11.20 程序文件，当前版本有差异，已停止安装。");
        var paths=Files.Concat(new[]{Dll}).ToArray();
        var old=paths.Select(f=>File.Exists(f)?File.ReadAllBytes(f):null).ToArray();
        byte[] payload=Bytes();
        if(old[2]!=null&&!old[2].SequenceEqual(payload)&&!Previous())throw new Exception("发现未识别的同名扩展，请先用原版本移除。");
        var next=new byte[3][];next[2]=install?payload:null;
        for(int i=0;i<2;i++){
            next[i]=Modify(old[i],i,install);
            var backup=paths[i]+".TouchLens.bak";
            if(!install&&File.Exists(backup)){
                byte[] original=File.ReadAllBytes(backup);
                if(Modify(original,i,true).SequenceEqual(old[i]))next[i]=original;
            }
        }
        var changed=new List<int>();
        try {
            if(install)for(int i=0;i<2;i++)if(!Encoding.UTF8.GetString(old[i]).Contains("TouchLens"))
                Write(paths[i]+".TouchLens.bak",old[i]);
            foreach(int i in install?new[]{2,0,1}:new[]{1,0,2}){
                if(next[i]==old[i]||next[i]!=null&&old[i]!=null&&next[i].SequenceEqual(old[i]))continue;
                Write(paths[i],next[i]);changed.Add(i);
            }
            if(install?!Installed():Any())throw new Exception("清单写入检查失败");
        }catch{changed.Reverse();foreach(int i in changed)Write(paths[i],old[i]);throw;}
        if(!install)for(int i=0;i<2;i++){
            var backup=paths[i]+".TouchLens.bak";
            if(File.Exists(backup)&&File.ReadAllBytes(backup).SequenceEqual(next[i]))try{File.Delete(backup);}catch(IOException){}
        }
    }
}
}
