using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Linq;

internal static partial class Clip {
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern uint RegisterClipboardFormat(string s);
    [DllImport("user32.dll")] static extern bool EmptyClipboard();
    [DllImport("user32.dll")] static extern IntPtr SetClipboardData(uint id,IntPtr p);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalAlloc(uint flags,UIntPtr size);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalFree(IntPtr p);
    [DllImport("user32.dll")] static extern IntPtr GetClipboardOwner();
    const string Secret="ExcludeClipboardContentFromMonitorProcessing";
    static readonly string[] Allowed={ "HTML Format","Rich Text Format","Rich Text Format Without Objects",
        "text/html","text/markdown","text/plain","UTF8_STRING","PNG","image/png","Csv","UniformResourceLocatorW",
        "UniformResourceLocator",Wire.Custom,"Chromium internal source RFH token","Chromium internal source URL",
        "Chromium Web Custom Format Map","CanIncludeInClipboardHistory","CanUploadToCloudClipboard",Secret };
    static uint Format(string s){
        uint n=RegisterClipboardFormat(s);
        if(n==0)throw new Exception("格式注册失败");
        return n;
    }
    sealed class Buffers:IDisposable {
        readonly Dictionary<uint,IntPtr> handles=new Dictionary<uint,IntPtr>();
        internal void Add(uint id,byte[] data) {
            if(data==null || data.Length==0)throw new Exception("剪贴板无法完整备份，停止");
            IntPtr h=GlobalAlloc(0x42,(UIntPtr)data.Length);
            if(h==IntPtr.Zero)throw new OutOfMemoryException();
            handles.Add(id,h);
            IntPtr p=GlobalLock(h);
            if(p==IntPtr.Zero)throw new Exception("剪贴板内存不足");
            try {Marshal.Copy(data,0,p,data.Length);}finally {GlobalUnlock(h);}
        }
        internal void Backup() {
            uint id=0;int total=0;
            while((id=EnumClipboardFormats(id))!=0){
                if(id!=1 && id!=7 && id!=13 && id!=16 && !Allowed.Contains(Name(id)))
                    throw new Exception("含不支持还原的剪贴板格式，停止。请复制纯文本或不带图片的段落。");
                byte[] bytes=Bytes(id);Add(id,bytes);
                if((total+=bytes.Length)>24*1024*1024)throw new Exception("剪贴板内容太大，停止");
            }
            if(!handles.ContainsKey(13))throw new Exception("缺少纯文本，停止");
        }
        internal bool Send(){
            bool ok=true;
            foreach(uint id in handles.Keys.ToArray()) {
                if(SetClipboardData(id,handles[id])==IntPtr.Zero)ok=false;
                else handles[id]=IntPtr.Zero;
            }
            return ok;
        }
        public void Dispose(){foreach(var h in handles.Values)if(h!=IntPtr.Zero)GlobalFree(h);}
    }
    static void Open(IntPtr owner,int attempts) {
        while(!OpenClipboard(owner)){
            if(--attempts<=0)throw new Exception("剪贴板正被占用");
            Thread.Sleep(15);
        }
    }
    // Allocate the originals and replacements before changing anything. Never
    // overwrite a later copy. The clipboard remains open throughout a swap.
    internal static string WithWire(IntPtr owner,Snapshot s,Wire w,Action paste) {
        using(var old=new Buffers())using(var temp=new Buffers()) {
            temp.Add(Format(Secret),new byte[4]);
            temp.Add(13,Encoding.Unicode.GetBytes(w.Plain.Replace("\n","\r\n")+"\0"));
            temp.Add(Format("HTML Format"),w.CFHtml());
            temp.Add(Format(Wire.Custom),w.Pack());
            Open(owner,16);
            try {
                if(s.Sequence!=GetClipboardSequenceNumber())throw new Exception("剪贴板已更新，停止");
                old.Backup();
                if(!EmptyClipboard())throw new Exception("无法切换剪贴板");
                if(!temp.Send()){
                    if(!EmptyClipboard() || !old.Send())throw new Exception("剪贴板恢复不完整，请重新复制");
                    throw new Exception("未能放置测试格式，已恢复");
                }
            } finally {CloseClipboard();}
            uint sent=GetClipboardSequenceNumber();
            string status="已发出一次粘贴，原剪贴板已恢复。请检查公式。";
            try {
                if(GetClipboardOwner()!=owner)throw new Exception("剪贴板已更换，停止");
                paste();
                Thread.Sleep(1050);
            } finally {
                Open(owner,200);
                try {
                    if(GetClipboardOwner()!=owner || GetClipboardSequenceNumber()!=sent)
                        status="剪贴板已变化，保留新内容。请检查插入结果。";
                    else if(!EmptyClipboard() || !old.Send())
                        throw new Exception("剪贴板恢复不完整，请重新复制");
                } finally { CloseClipboard(); }
            }
            return status;
        }
    }
}
