using System;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Windows.Forms;
using System.Windows.Automation;
using System.Threading;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Drawing;

internal sealed class Paste : NativeWindow,IDisposable {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr w,out int id);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern uint SendInput(uint n,Input[] data,int size);
    [StructLayout(LayoutKind.Sequential)] struct Input {public uint type;public Union u;}
    [StructLayout(LayoutKind.Explicit)] struct Union {
        [FieldOffset(0)] public Key k;
        [FieldOffset(0)] public Mouse m;
    }
    [StructLayout(LayoutKind.Sequential)] struct Key {public ushort vk,scan;public uint flags,time;public IntPtr extra;}
    [StructLayout(LayoutKind.Sequential)] struct Mouse {public int x,y;public uint data,flags,time;public IntPtr extra;}
    static Input KeyEvent(ushort key,bool up) {
        return new Input{type=1,u=new Union{k=new Key{vk=key,flags=(uint)(up?2:0)}}};
    }
    readonly bool lab;
    static bool once;
    static bool codexSample;
    readonly NotifyIcon icon;
    readonly Icon trayIcon;
    uint letter;
    internal Paste(bool test){
        lab=test;
        var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"hotkey.txt");
        string key=File.Exists(path)?File.ReadAllText(path).Trim().ToUpperInvariant():"V";
        if(!Regex.IsMatch(key,"^[A-Z]$"))throw new Exception("hotkey.txt 请只填一个英文字母");
        letter=key[0];
        CreateHandle(new CreateParams());
        if(!Clip.RegisterHotKey(Handle,1,0x4003,letter))throw new Exception("Ctrl+Alt+"+key+" 被占用，请修改 hotkey.txt 或退出已运行的工具");
        var menu=new ContextMenuStrip();
        menu.Items.Add("退出 Notion Math Paste",null,delegate{Application.ExitThread();});
        using(var stream=typeof(Paste).Assembly.GetManifestResourceStream("NotionMathPaste.ico"))
            trayIcon=new Icon(stream,SystemInformation.SmallIconSize);
        icon=new NotifyIcon{Icon=trayIcon,ContextMenuStrip=menu,
            Text="Notion Math Paste "+(lab?"LAB ":"")+"Ctrl+Alt+"+key,Visible=true};
        Notice("已就绪  Ctrl+Alt+"+key+(lab?"  仅本地接收测试":"  仅 Notion 正文，先用测试页"));
    }
    void Notice(string msg){
        if(once)Console.WriteLine(msg);
        icon.ShowBalloonTip(1800,"Notion Math Paste",msg,ToolTipIcon.Info);
    }
    static bool Down(int key){return (GetAsyncKeyState(key)&0x8000)!=0;}
    bool Mod(){return Down(17)||Down(18)||Down(16)||Down((int)letter)||Down(91)||Down(92)||Down(1);}
    internal static bool Official(string raw){
        Uri uri;
        return Uri.TryCreate(raw,UriKind.Absolute,out uri) && uri.Scheme=="https" && uri.IsDefaultPort &&
            !Regex.IsMatch(uri.AbsolutePath,@"^/(?:login|signup|onboarding|settings|auth|oauth|reset-password)(?:/|$)",RegexOptions.IgnoreCase) &&
            (uri.Host=="notion.so"||uri.Host=="www.notion.so"||uri.Host=="notion.com"||uri.Host=="www.notion.com"||uri.Host=="app.notion.com");
    }
    string Check(IntPtr target) {
        if(target==IntPtr.Zero || target!=GetForegroundWindow())throw new Exception("窗口已改变");
        int pid;GetWindowThreadProcessId(target,out pid);
        string app,title;
        using(var p=Process.GetProcessById(pid)){app=p.ProcessName.ToLowerInvariant();title=p.MainWindowTitle;}
        bool desktop=app=="notion";
        if(lab && !title.StartsWith("NMP Local Receiver"))throw new Exception("测试模式仅支持本地接收页");
        if(!desktop && app!="chrome" && app!="msedge")throw new Exception("请在 Notion 正文内使用");
        var focus=AutomationElement.FocusedElement;
        if(focus==null || !focus.Current.HasKeyboardFocus || !focus.Current.IsEnabled || focus.Current.IsPassword)
            throw new Exception("无法确认键盘焦点");
        var type=focus.Current.ControlType;
        if(once)Console.WriteLine("focus="+type.ProgrammaticName);
        if(type!=ControlType.Edit)throw new Exception("请点击可编辑的正文");
        object pat;
        if(focus.TryGetCurrentPattern(ValuePattern.Pattern,out pat) && ((ValuePattern)pat).Current.IsReadOnly)
            throw new Exception("目标只读");
        if(!focus.TryGetCurrentPattern(TextPattern.Pattern,out pat))throw new Exception("无法确认是否有选区");
        var sel=((TextPattern)pat).GetSelection();
        if(sel.Length!=1 || sel[0].CompareEndpoints(System.Windows.Automation.Text.TextPatternRangeEndpoint.Start,sel[0],System.Windows.Automation.Text.TextPatternRangeEndpoint.End)!=0)
            throw new Exception("请只放置光标，不要选中文字");
        string url="";bool doc=false;bool validRoot=false;
        for(var el=focus;el!=null;el=TreeWalker.ControlViewWalker.GetParent(el)){
            if(!doc && el.Current.ControlType==ControlType.Document) {
                doc=true;
                if(el.TryGetCurrentPattern(ValuePattern.Pattern,out pat))url=((ValuePattern)pat).Current.Value;
            }
            if(el.Current.NativeWindowHandle==target.ToInt32()){validRoot=true;break;}
        }
        if(!validRoot || !doc)throw new Exception("焦点不在目标文档里");
        if(lab) {
            Uri file;
            if(!Uri.TryCreate(url,UriKind.Absolute,out file)||!file.IsFile ||
                !String.Equals(file.LocalPath,Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"tests","receiver.html"),StringComparison.OrdinalIgnoreCase))
                throw new Exception("未确认本地测试地址");
        } else if(!Official(url))throw new Exception("无法确认 Notion 域名");
        if(GetForegroundWindow()!=target)throw new Exception("焦点改变");
        return String.Join(".",focus.GetRuntimeId())+"|"+url;
    }
    void Trigger() {
        IntPtr target=GetForegroundWindow();
        uint before=Clip.GetClipboardSequenceNumber();
        for(int i=0;i<120 && Mod();i++)Thread.Sleep(15);
        if(Mod())throw new Exception("请先松开按键");
        string token=Check(target);
        if(before!=Clip.GetClipboardSequenceNumber())throw new Exception("剪贴板已改变，停止");
        Clip.Snapshot s=Clip.Read(false);
        var plan=Source.Parse(s);
        if(codexSample && (plan.Count!=1||plan.Inlines!=3||
            !Regex.IsMatch(Regex.Replace(plan.Plain,@"\s",""),@"^给定\$B\$和\$N\$，计算\$L_(?:T|\{T\})\$。?$")))
            throw new Exception("剪贴板与限定的 Codex 验收句不符，未执行粘贴");
        if(plan.Count==0)throw new Exception("没有可转换内容");
        var wire=new Wire(plan);
        if(once)Console.WriteLine(plan.Summary);
        if(token!=Check(target) || Mod())throw new Exception("焦点已变，停止");
        string status=Clip.WithWire(Handle,s,wire,delegate {
            if(token!=Check(target) || Mod() || Down(27))throw new Exception("目标改变，已取消");
            Input[] keys={KeyEvent(17,false),KeyEvent(86,false),KeyEvent(86,true),KeyEvent(17,true)};
            if(GetForegroundWindow()!=target || SendInput(4,keys,Marshal.SizeOf(typeof(Input)))!=4)
                throw new Exception("未成功发送 Ctrl+V");
        });
        Notice(status);
    }
    protected override void WndProc(ref Message msg){
        if(msg.Msg==0x0312 && msg.WParam.ToInt32()==1) {
            try {Trigger();}
            catch(Exception e) {Notice(e is FormatException||e.GetType()==typeof(Exception)?e.Message:"操作已停止，请检查编辑器与剪贴板。");if(once)Console.WriteLine(e.GetType().Name);}
            if(once)Application.ExitThread();
        } else base.WndProc(ref msg);
    }
    public void Dispose(){Clip.UnregisterHotKey(Handle,1);icon.Visible=false;icon.Dispose();trayIcon.Dispose();DestroyHandle();}
    [STAThread] internal static int Main(string[] args) {
        bool lab=args.Contains("--lab");
        codexSample=args.Contains("--codex-sample");
        once=lab||codexSample||args.Contains("--once");
        try {
            using(var p=new Paste(lab))using(var t=new System.Windows.Forms.Timer()){
                if(once){t.Interval=150000;t.Tick+=delegate{Application.ExitThread();};t.Start();}
                Application.Run();
            }
            return 0;
        } catch(Exception e){if(lab)Console.WriteLine(e.Message);else MessageBox.Show(e.Message,"Notion Math Paste");return 1;}
    }
}
