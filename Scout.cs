using System;
using System.Drawing;
using System.Windows.Forms;
using System.Net;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.Win32;

class Scout : Form {
    const string Key=@"Software\AoE2Scout";
    const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Api="https://data.aoe2companion.com/api/";
    NotifyIcon tray=new NotifyIcon();
    Timer clock=new Timer();
    Session session=new Session();
    Label status,map,left,right,me,them;
    TextBox profile=new TextBox();
    CheckBox startup=new CheckBox();
    string saved="",steam="",resolved="",screen="";
    int failures,revision;
    bool demo,quit;
    protected override bool ShowWithoutActivation { get {return true;} }
    static Color ink=Color.FromArgb(17,26,39), mint=Color.FromArgb(111,226,192),
        gold=Color.FromArgb(255,201,119), muted=Color.FromArgb(173,190,209);
    Label TextAt(string text,int x,int y,int w,int h,float size,Color color) {
        var l=new Label { Text=text,Bounds=new Rectangle(x,y,w,h),ForeColor=color,
            Font=new Font("Segoe UI",size,size>=16?FontStyle.Bold:FontStyle.Regular),
            AutoEllipsis=true,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft };
        Controls.Add(l); return l;
    }
    void ButtonAt(string text,int x,int y,int w,Action action) {
        var b=new Button { Text=text,Bounds=new Rectangle(x,y,w,32),FlatStyle=FlatStyle.Flat,
            BackColor=Color.FromArgb(36,52,71),ForeColor=Color.White };
        b.FlatAppearance.BorderSize=0;
        b.Click+=(s,e)=>action(); Controls.Add(b);
    }
    void Position() {
        var target=Screen.AllScreens.FirstOrDefault(s=>s.DeviceName==screen)
            ?? Screen.AllScreens.FirstOrDefault(s=>!s.Primary) ?? Screen.PrimaryScreen;
        var a=target.WorkingArea;
        Location=new Point(a.Left+Math.Max(0,(a.Width-Width)/2),a.Top+Math.Max(0,(a.Height-Height)/2));
    }
    void Reveal() {
        if(!Visible) { Position(); Show(); }
        if(WindowState==FormWindowState.Minimized) WindowState=FormWindowState.Normal;
    }
    void PaintMatch(Match m) {
        left.Text=m==null?"—":m.You; right.Text=m==null?"—":m.Enemy;
        me.Text=m==null?"":m.YourName; them.Text=m==null?"":m.EnemyName;
        map.Text=m==null?"Waiting for a 1v1":m.Map+"   ·   #"+m.Id;
    }
    Scout(bool hidden) {
        Text="Scout  /  AoE II DE"; Font=new Font("Segoe UI",10);
        BackColor=ink; ClientSize=new Size(760,414);
        FormBorderStyle=FormBorderStyle.FixedSingle; MaximizeBox=false;
        StartPosition=FormStartPosition.Manual;
        using(var k=Registry.CurrentUser.CreateSubKey(Key)) {
            saved=(string)k.GetValue("Profile",""); screen=(string)k.GetValue("Screen","");
        }
        Position();
        ResizeEnd+=(s,e)=>{
            screen=Screen.FromControl(this).DeviceName;
            using(var k=Registry.CurrentUser.CreateSubKey(Key)) k.SetValue("Screen",screen);
        };
        TextAt("SCOUT    /    AGE OF EMPIRES II",28,16,355,28,11,mint);
        map=TextAt("",390,16,344,28,11,muted);
        TextAt("YOU",28,78,330,24,11,mint);
        TextAt("OPPONENT",390,78,330,24,11,gold);
        left=TextAt("",25,102,352,60,27,Color.White);
        right=TextAt("",387,102,352,60,27,Color.White);
        me=TextAt("",28,162,330,28,13,muted);
        them=TextAt("",390,162,330,28,13,muted);
        status=TextAt("Checking for Age of Empires II…",28,215,705,39,11,mint);
        TextAt("AoE profile ID   /   Leave blank for Steam",28,269,400,26,10,muted);
        profile.Bounds=new Rectangle(28,303,188,29); profile.Text=saved;
        Controls.Add(profile);
        ButtonAt("Save",225,299,78,SaveProfile);
        ButtonAt("Preview",317,299,95,Preview);
        startup.SetBounds(443,300,175,30); startup.ForeColor=Color.White;
        startup.Text="Start with Windows";
        using(var k=Registry.CurrentUser.CreateSubKey(RunKey))
            startup.Checked=k.GetValue("AoE2Scout")!=null;
        startup.CheckedChanged+=(s,e)=>{
            using(var k=Registry.CurrentUser.CreateSubKey(RunKey)) {
                if(startup.Checked) k.SetValue("AoE2Scout","\""+Application.ExecutablePath+"\" /tray");
                else k.DeleteValue("AoE2Scout",false);
            }
        };
        Controls.Add(startup);
        ButtonAt("Hide to tray",615,299,118,Hide);
        TextAt("Uses AoE2 Companion for Steam and profile lookups while the game runs.",28,360,705,28,10,muted);
        var menu=new ContextMenuStrip();
        menu.Items.Add("Show Scout",null,(s,e)=>{Reveal(); Activate();});
        menu.Items.Add("Hide",null,(s,e)=>Hide());
        menu.Items.Add("Quit",null,(s,e)=>{quit=true; tray.Dispose(); Application.Exit();});
        tray.Text="Scout · AoE II DE"; tray.Icon=SystemIcons.Information;
        tray.ContextMenuStrip=menu; tray.DoubleClick+=(s,e)=>{Reveal(); Activate();}; tray.Visible=true;
        FormClosing+=(s,e)=>{if(!quit && e.CloseReason==CloseReason.UserClosing){e.Cancel=true; Hide();}};
        PaintMatch(null);
        if(!hidden) Reveal();
        clock.Tick+=async (s,e)=>await Poll();
        clock.Interval=500; clock.Start();
    }
    void SaveProfile() {
        string p=profile.Text.Trim();
        uint id;
        if(p!="" && (!uint.TryParse(p,out id)||id==0)) {status.Text="Enter a numeric AoE profile ID or leave blank for Steam.";return;}
        using(var k=Registry.CurrentUser.CreateSubKey(Key)) k.SetValue("Profile",p);
        saved=p; revision++; steam=resolved=""; session=new Session();
        demo=false; PaintMatch(null); status.Text="Saved. Checking on next refresh…";
        clock.Interval=500;
    }
    void Preview() {
        if(session.Current!=null) return;
        demo=!demo;
        PaintMatch(demo?new Match {You="Britons",Enemy="Franks",YourName="You",EnemyName="Opponent",Map="Arabia",Id="DEMO"}:null);
        status.Text=demo?"Preview only   ·   A live match replaces this example.":"Watching for a match…";
    }
    static string Get(string path) {
        var request=(HttpWebRequest)WebRequest.Create(Api+path);
        request.Timeout=request.ReadWriteTimeout=9000;
        request.UserAgent="AoE2Scout/0.1";
        using(var response=request.GetResponse())
        using(var reader=new System.IO.StreamReader(response.GetResponseStream())) return reader.ReadToEnd();
    }
    static bool Running() {
        var list=Process.GetProcessesByName("AoE2DE_s");
        foreach(var p in list) p.Dispose();
        return list.Length>0;
    }
    async Task Poll() {
        clock.Stop();
        int version=revision, delay=5;
        try {
            if(!Running()) {
                if(session.Current!=null) {PaintMatch(null);Hide();}
                session=new Session();
                if(!demo) status.Text="Waiting for Age of Empires II DE   ·   Watching from the tray";
                return;
            }
            delay=15;
            string id=saved;
            if(id=="") {
                int active=Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam\ActiveProcess","ActiveUser",0));
                if(active==0) {status.Text="Steam unavailable. Enter your AoE profile ID below.";return;}
                string sid=(76561197960265728L+(uint)active).ToString();
                if(sid!=steam) {
                    session=new Session(); PaintMatch(null); demo=false;
                    string found=await Task.Run(()=>Match.Profile(Get("profiles?steam_id="+sid)));
                    uint parsed;
                    if(version!=revision)return;
                    if(!uint.TryParse(found,out parsed)||parsed==0)throw new FormatException();
                    steam=sid; resolved=found;
                }
                id=resolved;
            }
            var m=await Task.Run(()=>Match.Read(Get("matches?profile_ids="+Uri.EscapeDataString(id)+"&limit=1"),id,DateTime.UtcNow));
            if(version!=revision || !Running())return;
            failures=0;
            bool had=session.Current!=null;
            bool open=session.Apply(m);
            if(m!=null) demo=false;
            if(demo)return;
            PaintMatch(session.Current);
            if(open) Reveal();
            if(had && m==null) Hide();
            status.Text=(m==null?"Watching for a 1v1":m.Pending?"Waiting for civilization picks":"Live 1v1")+
                "   ·   Profile "+id+"   ·   Checked "+DateTime.Now.ToString("HH:mm:ss");
        } catch(Exception ex) {
            delay=Math.Min(240,15 << Math.Min(4,++failures));
            var web=ex as WebException;
            if(web!=null && web.Response!=null) {
                int seconds;
                if(int.TryParse(web.Response.Headers["Retry-After"],out seconds)) delay=Math.Max(delay,Math.Min(seconds,86400));
                web.Response.Close();
            }
            status.Text="Lookup failed   ·   Data may be stale   ·   Retrying in "+delay+"s";
        } finally {
            if(!quit){clock.Interval=version==revision?delay*1000:500; clock.Start();}
        }
    }
    [STAThread] static void Main(string[] args) {
        bool first;
        using(var mutex=new System.Threading.Mutex(true,@"Local\AoE2Scout_v1",out first)) {
            if(!first){MessageBox.Show("Scout is running. Double-click its tray icon to open it.");return;}
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            Application.EnableVisualStyles();
            using(var window=new Scout(args.Contains("/tray"))) Application.Run();
        }
    }
}
