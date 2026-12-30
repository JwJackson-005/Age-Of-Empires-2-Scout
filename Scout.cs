using System;
using System.Drawing;
using System.Windows.Forms;
using System.Net;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.Win32;

partial class Scout : Form {
    const string Key=@"Software\AoE2Scout";
    const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Api="https://data.aoe2companion.com/api/";
    NotifyIcon tray=new NotifyIcon();
    Timer clock=new Timer();
    Session session=new Session();
    Label status,map,me,them;
    Catalog data=Catalog.Load();
    ComboBox left,right;
    Comparison board;
    bool syncing,details;
    Button tab,example,overview,yourTab,theirTab;
    TechTree yours=new TechTree(), theirs=new TechTree();

    void SelectView(int view) {

        details=view==1;
        board.Visible=view<2;
        yours.Visible=view==2;
        theirs.Visible=view==3;
        var buttons=new[]{overview,tab,yourTab,theirTab};
        for(int i=0;i<buttons.Length;i++){
            buttons[i].BackColor=i==view?(i==3?gold:mint):Color.FromArgb(36,52,71);
            buttons[i].ForeColor=i==view?ink:Color.White;
        }
        RefreshCards();
    }
    string manualId;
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
    Button ButtonAt(string text,int x,int y,int w,Action action) {
        var b=new Button { Text=text,Bounds=new Rectangle(x,y,w,32),FlatStyle=FlatStyle.Flat,
            BackColor=Color.FromArgb(36,52,71),ForeColor=Color.White };
        b.FlatAppearance.BorderSize=0;
        b.Click+=(s,e)=>action(); Controls.Add(b);return b;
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
    ComboBox Picker(int x) {
        var box=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,
            Font=new Font("Segoe UI",15,FontStyle.Bold),MaxDropDownItems=15};
        box.SetBounds(x,72,418,38);
        box.Items.Add("Choose civilization");
        box.Items.AddRange(data.Cards.Keys.OrderBy(k=>k).ToArray());
        box.SelectedIndex=0;
        box.SelectedIndexChanged+=(s,e)=>{
            if(syncing)return;
            demo=true; manualId=session.Current==null?null:session.Current.Id;
            PaintMatch(session.Current);
        };
        Controls.Add(box); return box;
    }
    void Side(ComboBox box, Label caption,string civ,string player) {
        string name=data.Name(civ);
        if(!demo)box.SelectedIndex=name==null?0:box.Items.IndexOf(name);
        var card=data.Find(box.SelectedItem as string);
        caption.Text=card!=null ? (demo?"":String.IsNullOrEmpty(player)?"":player+"   ·   ")+card.Role :
            (String.IsNullOrEmpty(civ) || demo?"Select a civilization":player+"   ·   "+civ+"   ·   No data yet");
    }
    void PaintMatch(Match m) {
        syncing=true;
        Side(left,me,m==null?null:m.You,m==null?"":m.YourName);
        Side(right,them,m==null?null:m.Enemy,m==null?"":m.EnemyName);
        syncing=false;
        example.Enabled=m==null && left.SelectedIndex==0 && right.SelectedIndex==0;
        RefreshCards();
        map.Text=demo?"Manual comparison":m==null?"Waiting for a 1v1":(String.IsNullOrEmpty(m.Map)?"":m.Map+"   ·   ")+"#"+m.Id;
    }
    void RefreshCards() {
        string x=data.Name(left.SelectedItem as string),y=data.Name(right.SelectedItem as string);
        board.Display(x,y,details);
        yourTab.Text="Your tree   /   "+(x??"Choose civ");
        theirTab.Text="Opponent tree   /   "+(y??"Choose civ");
        yours.SetCiv(x);
        theirs.SetCiv(y);
    }
    void Resume() {
        demo=false; manualId=null; PaintMatch(session.Current);
    }
    void Preview() {
        if(session.Current!=null || left.SelectedIndex!=0 || right.SelectedIndex!=0)return;
        syncing=true;left.SelectedItem="Britons";right.SelectedItem="Franks";syncing=false;
        demo=true;manualId=session.Current==null?null:session.Current.Id;
        PaintMatch(session.Current);
    }
    Scout(bool hidden) {
        Text="Scout  /  AoE II DE"; Font=new Font("Segoe UI",10);
        BackColor=ink; ClientSize=new Size(920,Math.Max(510,Math.Min(860,Screen.AllScreens.Min(a=>a.WorkingArea.Height)-65)));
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
        TextAt("SCOUT    /    AGE OF EMPIRES II",20,8,270,30,10,mint);
        map=TextAt("",300,8,268,30,10,muted);
        overview=ButtonAt("Overview",8,144,145,()=>SelectView(0));
        tab=ButtonAt("Unit lines",158,144,145,()=>SelectView(1));
        yourTab=ButtonAt("Your tree",308,144,293,()=>SelectView(2));
        theirTab=ButtonAt("Opponent tree",606,144,306,()=>SelectView(3));
        example=ButtonAt("Example",688,8,94,Preview);
        ButtonAt("Use live",790,8,107,Resume);
        TextAt("YOU",22,46,400,23,10,mint);
        TextAt("OPPONENT",468,46,400,23,10,gold);
        left=Picker(22);right=Picker(468);
        me=TextAt("",22,110,425,28,10,muted);
        them=TextAt("",468,110,425,28,10,muted);
        int foot=ClientSize.Height-96;
        board=new Comparison(data);
        foreach(Control panel in new Control[]{board,yours,theirs}) {
            panel.SetBounds(8,181,904,foot-183);
            Controls.Add(panel);
        }
        SelectView(0);
        status=TextAt("Checking for Age of Empires II…",20,foot,885,35,10,mint);
        TextAt("AoE profile ID   /   blank for Steam",20,foot+36,227,32,10,muted);
        profile.Bounds=new Rectangle(252,foot+39,125,29); profile.Text=saved;
        Controls.Add(profile);
        ButtonAt("Save",385,foot+35,72,SaveProfile);
        startup.SetBounds(490,foot+36,201,30); startup.ForeColor=Color.White;
        startup.Text="Start with Windows";
        using(var k=Registry.CurrentUser.CreateSubKey(RunKey))
            startup.Checked=(string)k.GetValue("AoE2Scout")=="\""+Application.ExecutablePath+"\" /tray";
        startup.CheckedChanged+=(s,e)=>{
            using(var k=Registry.CurrentUser.CreateSubKey(RunKey)) {
                if(startup.Checked) k.SetValue("AoE2Scout","\""+Application.ExecutablePath+"\" /tray");
                else k.DeleteValue("AoE2Scout",false);
            }
        };
        Controls.Add(startup);
        ButtonAt("Hide to tray",769,foot+35,128,Hide);
        TextAt("AoE2 Companion lookup while playing   ·   Standard tech tree  /  Siege Engineers  e56728e   ·   Availability only",20,foot+70,875,24,9,muted);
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
    void AcceptMatch(Match m) {
        bool had=session.Current!=null;
        bool open=session.Apply(m);
        if(open && m.Id!=manualId)demo=false;
        PaintMatch(session.Current);
        if(open) Reveal();
        if(had && m==null && !demo) Hide();
    }
    async Task Poll() {
        clock.Stop();
        int version=revision, delay=5;
        try {
            if(!Running()) {
                if(session.Current!=null && !demo) {PaintMatch(null);Hide();}
                session=new Session();
                status.Text="Waiting for Age of Empires II DE   ·   Watching from the tray";
                return;
            }
            delay=15;
            string id=saved;
            if(id=="") {
                int active=Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam\ActiveProcess","ActiveUser",0));
                if(active==0) {status.Text="Steam unavailable. Enter your AoE profile ID below.";return;}
                string sid=(76561197960265728L+(uint)active).ToString();
                if(sid!=steam) {
                    session=new Session(); PaintMatch(null);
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
            AcceptMatch(m);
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
