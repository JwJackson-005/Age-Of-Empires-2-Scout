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
    const int InitialPollIntervalMilliseconds = 500;
    const int IdlePollIntervalSeconds = 5;
    const int LivePollIntervalSeconds = 15;
    const int MaximumBackoffSeconds = 240;
    const int MaximumRetryAfterSeconds = 86400;
    const int RequestTimeoutMilliseconds = 9000;
    const long SteamIdBase = 76561197960265728L;
    const string Api="https://data.aoe2companion.com/api/";
    readonly NotifyIcon tray=new NotifyIcon();
    readonly Timer clock=new Timer();
    Session session=new Session();
    Label status,map,me,them;
    readonly Catalog data=Catalog.Load();
    ComboBox left,right;
    Comparison board;
    bool isUpdatingSelectors,details;
    Button tab,example,overview,yourTab,theirTab;
    readonly TechTree yours=new TechTree(), theirs=new TechTree();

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
    string manualMatchId;
    readonly TextBox profile=new TextBox();
    readonly CheckBox startup=new CheckBox();
    string savedProfileId="",steamAccountId="",resolvedProfileId="",savedScreenName="";
    int consecutiveFailures,profileRevision;
    bool isManualComparison,isQuitting;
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
        var target=Screen.AllScreens.FirstOrDefault(s=>s.DeviceName==savedScreenName)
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
            if (isUpdatingSelectors) {
                return;
            }

            isManualComparison = true;
            manualMatchId = session.Current == null ? null : session.Current.Id;
            PaintMatch(session.Current);
        };
        Controls.Add(box); return box;
    }
    void Side(ComboBox picker, Label caption, string civ, string player) {
        string name = data.Name(civ);
        if (!isManualComparison) {
            picker.SelectedIndex = name == null ? 0 : picker.Items.IndexOf(name);
        }

        var card = data.Find(picker.SelectedItem as string);
        if (card != null) {
            string playerPrefix = isManualComparison || String.IsNullOrEmpty(player) ? "" : player + "   ·   ";
            caption.Text = playerPrefix + card.Role;
        } else if (String.IsNullOrEmpty(civ) || isManualComparison) {
            caption.Text = "Select a civilization";
        } else {
            caption.Text = player + "   ·   " + civ + "   ·   No data yet";
        }
    }

    void PaintMatch(Match match) {
        isUpdatingSelectors = true;
        Side(left, me, match == null ? null : match.You, match == null ? "" : match.YourName);
        Side(right, them, match == null ? null : match.Enemy, match == null ? "" : match.EnemyName);
        isUpdatingSelectors = false;

        example.Enabled = match == null && left.SelectedIndex == 0 && right.SelectedIndex == 0;
        RefreshCards();

        if (isManualComparison) {
            map.Text = "Manual comparison";
        } else if (match == null) {
            map.Text = "Waiting for a 1v1";
        } else {
            string mapPrefix = String.IsNullOrEmpty(match.Map) ? "" : match.Map + "   ·   ";
            map.Text = mapPrefix + "#" + match.Id;
        }
    }

    void RefreshCards() {
        string localCivilization = data.Name(left.SelectedItem as string);
        string opponentCivilization = data.Name(right.SelectedItem as string);
        board.Display(localCivilization, opponentCivilization, details);
        yourTab.Text = "Your tree   /   " + (localCivilization ?? "Choose civ");
        theirTab.Text = "Opponent tree   /   " + (opponentCivilization ?? "Choose civ");
        yours.SetCiv(localCivilization);
        theirs.SetCiv(opponentCivilization);
    }
    void Resume() {
        isManualComparison = false;
        manualMatchId = null;
        PaintMatch(session.Current);
    }
    void Preview() {
        if (session.Current != null || left.SelectedIndex != 0 || right.SelectedIndex != 0) {
            return;
        }

        isUpdatingSelectors = true;
        left.SelectedItem = "Britons";
        right.SelectedItem = "Franks";
        isUpdatingSelectors = false;
        isManualComparison = true;
        manualMatchId = session.Current == null ? null : session.Current.Id;
        PaintMatch(session.Current);
    }
    Scout(bool hidden) {
        Text="Scout  /  AoE II DE"; Font=new Font("Segoe UI",10);
        BackColor=ink; ClientSize=new Size(920,Math.Max(510,Math.Min(860,Screen.AllScreens.Min(a=>a.WorkingArea.Height)-65)));
        FormBorderStyle=FormBorderStyle.None; MaximizeBox=false;
        StartPosition=FormStartPosition.Manual;
        using(var k=Registry.CurrentUser.CreateSubKey(Key)) {
            savedProfileId=(string)k.GetValue("Profile",""); savedScreenName=(string)k.GetValue("Screen","");
        }
        Position();
        ResizeEnd+=(s,e)=>{
            savedScreenName=Screen.FromControl(this).DeviceName;
            using(var k=Registry.CurrentUser.CreateSubKey(Key)) k.SetValue("Screen",savedScreenName);
        };
        BuildTitle();
        overview=ButtonAt("Overview",8,144,145,()=>SelectView(0));
        tab=ButtonAt("Unit lines",158,144,145,()=>SelectView(1));
        yourTab=ButtonAt("Your tree",308,144,293,()=>SelectView(2));
        theirTab=ButtonAt("Opponent tree",606,144,306,()=>SelectView(3));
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
        profile.Bounds=new Rectangle(252,foot+39,125,29); profile.Text=savedProfileId;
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
        menu.Items.Add("Quit",null,(s,e)=>{isQuitting=true; tray.Dispose(); Application.Exit();});
        tray.Text="Scout · AoE II DE"; tray.Icon=Crest(16);
        tray.ContextMenuStrip=menu; tray.DoubleClick+=(s,e)=>{Reveal(); Activate();}; tray.Visible=true;
        FormClosing+=(s,e)=>{if(!isQuitting && e.CloseReason==CloseReason.UserClosing){e.Cancel=true; Hide();}};
        PaintMatch(null);
        if(!hidden) Reveal();
        clock.Tick+=async (s,e)=>await PollAsync();
        clock.Interval=InitialPollIntervalMilliseconds; clock.Start();
    }
    void SaveProfile() {
        string enteredProfileId = profile.Text.Trim();
        uint numericProfileId;
        if (enteredProfileId != "" && (!uint.TryParse(enteredProfileId, out numericProfileId) || numericProfileId == 0)) {
            status.Text = "Enter a numeric AoE profile ID or leave blank for Steam.";
            return;
        }

        using (var settings = Registry.CurrentUser.CreateSubKey(Key)) {
            settings.SetValue("Profile", enteredProfileId);
        }

        // Invalidate any in-flight lookup and clear the Steam mapping for the next poll.
        savedProfileId = enteredProfileId;
        profileRevision++;
        steamAccountId = resolvedProfileId = "";
        session = new Session();
        isManualComparison = false;
        PaintMatch(null);
        status.Text = "Saved. Checking on next refresh…";
        clock.Interval = InitialPollIntervalMilliseconds;
    }
    static string Get(string path) {
        var request=(HttpWebRequest)WebRequest.Create(Api+path);
        request.Timeout = request.ReadWriteTimeout = RequestTimeoutMilliseconds;
        request.UserAgent="AoE2Scout/0.1";
        using(var response=request.GetResponse())
        using(var reader=new System.IO.StreamReader(response.GetResponseStream())) return reader.ReadToEnd();
    }
    static bool Running() {
        var list=Process.GetProcessesByName("AoE2DE_s");
        foreach(var p in list) p.Dispose();
        return list.Length>0;
    }
    void AcceptMatch(Match match) {
        bool hadMatch = session.Current != null;
        bool shouldOpen = session.Apply(match);
        if (shouldOpen && match.Id != manualMatchId) {
            isManualComparison = false;
        }

        PaintMatch(session.Current);
        if (shouldOpen) {
            Reveal();
        }
        if (hadMatch && match == null && !isManualComparison) {
            Hide();
        }
    }

    async Task PollAsync() {
        // Stop the timer while a request is in flight. Its next interval is set
        // in finally, even when we return early or the lookup fails.
        clock.Stop();
        int requestedRevision = profileRevision;
        int delaySeconds = IdlePollIntervalSeconds;
        try {
            if (!Running()) {
                if (session.Current != null && !isManualComparison) {
                    PaintMatch(null);
                    Hide();
                }
                session = new Session();
                status.Text = "Waiting for Age of Empires II DE   ·   Watching from the tray";
                return;
            }

            delaySeconds = LivePollIntervalSeconds;
            string profileId = savedProfileId;
            if (profileId == "") {
                int activeAccount = Convert.ToInt32(Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Valve\Steam\ActiveProcess", "ActiveUser", 0));
                if (activeAccount == 0) {
                    status.Text = "Steam unavailable. Enter your AoE profile ID below.";
                    return;
                }

                string currentSteamId = (SteamIdBase + (uint)activeAccount).ToString();
                if (currentSteamId != steamAccountId) {
                    session = new Session();
                    PaintMatch(null);
                    string foundProfileId = await Task.Run(() => Match.Profile(Get("profiles?steam_id=" + currentSteamId)));

                    // Saving a different profile while the lookup is running invalidates this response.
                    if (requestedRevision != profileRevision) {
                        return;
                    }
                    uint parsedProfileId;
                    if (!uint.TryParse(foundProfileId, out parsedProfileId) || parsedProfileId == 0) {
                        throw new FormatException();
                    }
                    steamAccountId = currentSteamId;
                    resolvedProfileId = foundProfileId;
                }
                profileId = resolvedProfileId;
            }

            var match = await Task.Run(() => Match.Read(
                Get("matches?profile_ids=" + Uri.EscapeDataString(profileId) + "&limit=1"), profileId, DateTime.UtcNow));
            if (requestedRevision != profileRevision || !Running()) {
                return;
            }

            consecutiveFailures = 0;
            AcceptMatch(match);
            string matchStatus = match == null ? "Watching for a 1v1" :
                match.Pending ? "Waiting for civilization picks" : "Live 1v1";
            status.Text = matchStatus + "   ·   Profile " + profileId + "   ·   Checked " + DateTime.Now.ToString("HH:mm:ss");
        } catch (Exception exception) {
            delaySeconds = Math.Min(MaximumBackoffSeconds, LivePollIntervalSeconds << Math.Min(4, ++consecutiveFailures));
            var webException = exception as WebException;
            if (webException != null && webException.Response != null) {
                int retryAfterSeconds;
                if (int.TryParse(webException.Response.Headers["Retry-After"], out retryAfterSeconds)) {
                    delaySeconds = Math.Max(delaySeconds, Math.Min(retryAfterSeconds, MaximumRetryAfterSeconds));
                }
                webException.Response.Close();
            }
            status.Text = "Lookup failed   ·   Data may be stale   ·   Retrying in " + delaySeconds + "s";
        } finally {
            if (!isQuitting) {
                clock.Interval = requestedRevision == profileRevision
                    ? delaySeconds * 1000 : InitialPollIntervalMilliseconds;
                clock.Start();
            }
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
