using System;
using System.Windows.Forms;
internal sealed class Probe : NativeWindow {
    internal string Result="NOT_TRIGGERED";
    protected override void WndProc(ref Message m) {
        if(m.Msg==0x312 && m.WParam.ToInt32()==9) {
            try {
                var s=Clip.Read(true);
                Result=Clip.Summary(s);
                try {Result+="\n"+Source.Parse(s).Summary;}
                catch(Exception){Result+="\nIncomplete source. No paste attempted.";}
            }
            catch(Exception e) {Result=e.Message;}
            Application.ExitThread();
        } else base.WndProc(ref m);
    }
    public static int Main(string[] args){
        Probe p=new Probe();p.CreateHandle(new CreateParams());
        if(!Clip.RegisterHotKey(p.Handle,9,0x4003,0x78)) { Console.WriteLine("Ctrl+Alt+F9 unavailable");return 1; }
        try {
            Console.WriteLine("Copy a test sample. Ctrl+Alt+F9 inspects formats ONCE (120 s). No content printed.");
            using(var t=new Timer()) {
                t.Interval=120000;t.Tick+=delegate { Application.ExitThread(); };t.Start();Application.Run();
            }
            Console.WriteLine(p.Result);
            return p.Result=="NOT_TRIGGERED"?2:0;
        } finally {Clip.UnregisterHotKey(p.Handle,9);p.DestroyHandle();}
    }
}
