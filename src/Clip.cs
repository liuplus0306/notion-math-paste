using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

internal static partial class Clip {
    [DllImport("user32.dll")] internal static extern bool RegisterHotKey(IntPtr w,int id,uint mods,uint key);
    [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr w,int id);
    [DllImport("user32.dll")] internal static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] static extern bool OpenClipboard(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool CloseClipboard();
    [DllImport("user32.dll")] static extern uint EnumClipboardFormats(uint id);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClipboardFormatName(uint id,StringBuilder b,int n);
    [DllImport("user32.dll")] static extern IntPtr GetClipboardData(uint id);
    [DllImport("kernel32.dll")] static extern UIntPtr GlobalSize(IntPtr h);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr h);
    [DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr h);
    internal static string Name(uint id) {
        if (id==13) return "CF_UNICODETEXT";
        if (id==1) return "CF_TEXT";
        if (id==7) return "CF_OEMTEXT";
        if (id==16) return "CF_LOCALE";
        var b=new StringBuilder(160);
        return GetClipboardFormatName(id,b,b.Capacity)>0?b.ToString():"CF_"+id;
    }
    internal static byte[] Bytes(uint id) {
        IntPtr h=GetClipboardData(id);
        if(h==IntPtr.Zero) return null;
        ulong n=GlobalSize(h).ToUInt64();
        if(n==0 || n>8*1024*1024) return null;
        IntPtr p=GlobalLock(h);
        if(p==IntPtr.Zero) return null;
        try {byte[] b=new byte[n];Marshal.Copy(p,b,0,b.Length);return b;}
        finally { GlobalUnlock(h); }
    }
    internal static string Fragment(byte[] b) {
        string head=Encoding.ASCII.GetString(b,0,Math.Min(b.Length,2048));
        var match=Regex.Match(head,@"StartFragment:\s*(\d+)[\r\n]+\s*EndFragment:\s*(\d+)",RegexOptions.IgnoreCase);
        int a,z;
        if(match.Success && int.TryParse(match.Groups[1].Value,out a) && int.TryParse(match.Groups[2].Value,out z)
            && a>=0 && z>a && z<=b.Length) return Encoding.UTF8.GetString(b,a,z-a);
        string s=Encoding.UTF8.GetString(b).TrimEnd('\0');
        const string begin="<!--StartFragment-->",end="<!--EndFragment-->";
        int start=s.IndexOf(begin,StringComparison.OrdinalIgnoreCase),stop=s.IndexOf(end,StringComparison.OrdinalIgnoreCase);
        return start>=0 && stop>=start+begin.Length?s.Substring(start+begin.Length,stop-start-begin.Length):s;
    }
    internal sealed class Snapshot {
        public string Plain="",Html="";
        public uint Sequence;
        public List<string> Formats=new List<string>();
        public List<string> Meta=new List<string>();
    }
    internal static Snapshot Read(bool diagnostics) {
        int tries=10;
        while(!OpenClipboard(IntPtr.Zero)) { if(--tries==0) throw new Exception("剪贴板被占用"); Thread.Sleep(18); }
        try {
            Snapshot s=new Snapshot();
            uint id=0;
            while((id=EnumClipboardFormats(id))!=0) {
                string name=Name(id);
                s.Formats.Add(name);
                if(id==13 || name=="HTML Format") {
                    byte[] b=Bytes(id);
                    if(b==null) throw new Exception("数据超过 8 MiB 或无法读取");
                    if(id==13) s.Plain=Encoding.Unicode.GetString(b).Split('\0')[0];
                    else s.Html=Fragment(b);
                } else if(diagnostics && (name.Contains("Chromium Web Custom") || name.StartsWith("text/_notion"))) {
                    byte[] b=Bytes(id);
                    if(b==null) continue;
                    string data=Encoding.Unicode.GetString(b)+" "+Encoding.Unicode.GetString(b,1,b.Length-1)+" "+Encoding.UTF8.GetString(b);
                    s.Meta.Add(name+" bytes="+b.Length);
                    if(name.Contains("Chromium Web Custom")) DescribeCustom(b,s.Meta);
                    foreach(Match m in Regex.Matches(data,@"text/_notion[-a-z0-9_]{1,60}"))
                        if(!s.Meta.Contains(m.Value)) s.Meta.Add(m.Value);
                    foreach(string k in new[]{"version","blocks","blockIds","recordMap","spaceId","text","value","type","equation","e","data","content","title","copyId","annotations"})
                        if(data.Contains("\""+k+"\""))s.Meta.Add("field/token="+k);
                }
            }
            s.Sequence=GetClipboardSequenceNumber();return s;
        } finally {CloseClipboard();}
    }
    internal static string ReadString(byte[] b,ref int i) {
        int n=BitConverter.ToInt32(b,i); i+=4;
        if(n<0 || n>(b.Length-i)/2)throw new FormatException();
        string v=Encoding.Unicode.GetString(b,i,n*2);i+=((n*2+3)&~3);return v;
    }
    static void DescribeCustom(byte[] b,List<string> result) {
        try {
            int n=BitConverter.ToInt32(b,4),i=8;
            for(int j=0;j<n && j<20;j++){
                string k=ReadString(b,ref i),v=ReadString(b,ref i);
                if(!Regex.IsMatch(k,@"^text/_notion-[a-z0-9-]+$"))continue;
                result.Add(k+" chars="+v.Length);
            }
        } catch(Exception){result.Add("unrecognized custom container");}
    }
    internal static string Summary(Snapshot s) {
        var l=new List<string>();
        l.Add("Formats: "+String.Join(", ",s.Formats));l.AddRange(s.Meta);
        l.Add("text chars="+s.Plain.Length+"; HTML fragment chars="+s.Html.Length);
        foreach(string k in new[]{@"\(",@"\[","$","$$","|"})
            l.Add("text "+k+" = "+(s.Plain.Length-s.Plain.Replace(k,"").Length)/k.Length);
        foreach(string k in new[]{"notionvc:","katex","application/x-tex","<annotation","data-math","data-latex","data-tex","<math","<pre","<table","<img","equation","<figure","<span"})
            l.Add("HTML "+k+" = "+Regex.Matches(s.Html,Regex.Escape(k),RegexOptions.IgnoreCase).Count);
        return String.Join(Environment.NewLine,l);
    }
}
