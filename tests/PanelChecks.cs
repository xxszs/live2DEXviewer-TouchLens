using System;
using System.IO;
using System.Text;

namespace TouchLens {
static class PanelChecks {
    // Use synthetic manifests in memory. Never point the installer at an actual viewer.
    internal static void Run(){
        Setup.Root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"sample-viewer");
        var data=new[]{@"{""names"":[""Example.dll""],""types"":[16]}",@"{""root"":[]}"};
        for(int i=0;i<data.Length;i++){
            var original=Encoding.UTF8.GetBytes(data[i]);
            var installed=Setup.Modify(original,i,true);
            if(!Encoding.UTF8.GetString(installed).Contains("TouchLens"))throw new Exception("entry missing");
            var repeated=Setup.Modify(installed,i,true);
            if(Encoding.UTF8.GetString(repeated)!=Encoding.UTF8.GetString(installed))throw new Exception("duplicate entry");
            if(Encoding.UTF8.GetString(Setup.Modify(repeated,i,false))!=data[i])throw new Exception("manifest round trip");
        }
        Console.WriteLine("PASS synthetic manifest install, repeat and removal");
    }
}
}
