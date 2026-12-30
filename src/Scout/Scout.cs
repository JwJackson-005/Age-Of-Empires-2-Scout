using System;
using System.Drawing;
using System.Windows.Forms;
using System.Net.Http;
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
    static readonly HttpClient companionHttpClient = CreateCompanionHttpClient();
    readonly NotifyIcon trayIcon=new NotifyIcon();
    readonly Timer pollTimer=new Timer();
    Session matchSession=new Session();
    Label statusLabel,matchSummaryLabel,localPlayerCaption,opponentCaption;
    readonly Catalog catalog=Catalog.Load();
    ComboBox localCivilizationPicker,opponentCivilizationPicker;
    Comparison comparisonPanel;
    bool isUpdatingSelectors,showUnitLines;
    Button unitLinesButton,exampleButton,overviewButton,localTreeButton,opponentTreeButton;
    readonly TechTree localTechTree=new TechTree(), opponentTechTree=new TechTree();

    void SelectView(int selectedViewIndex) {

        showUnitLines=selectedViewIndex==1;
        comparisonPanel.Visible=selectedViewIndex<2;
        localTechTree.Visible=selectedViewIndex==2;
        opponentTechTree.Visible=selectedViewIndex==3;
        var viewButtons=new[]{overviewButton,unitLinesButton,localTreeButton,opponentTreeButton};
        for(int viewIndex=0;viewIndex<viewButtons.Length;viewIndex++){
            viewButtons[viewIndex].BackColor=viewIndex==selectedViewIndex?(viewIndex==3?gold:mint):Color.FromArgb(36,52,71);
            viewButtons[viewIndex].ForeColor=viewIndex==selectedViewIndex?ink:Color.White;
        }
        RefreshCards();
    }
    string manualMatchId;
    readonly TextBox profileIdTextBox=new TextBox();
    readonly CheckBox startupCheckBox=new CheckBox();
    string savedProfileId="",steamAccountId="",resolvedProfileId="",savedScreenName="";
    int consecutiveFailures,profileRevision;
    bool isManualComparison,isQuitting;
    protected override bool ShowWithoutActivation { get {return true;} }
    static Color ink=Color.FromArgb(17,26,39), mint=Color.FromArgb(111,226,192),
        gold=Color.FromArgb(255,201,119), muted=Color.FromArgb(173,190,209);
    Label TextAt(string text,int leftPixels,int topPixels,int widthPixels,int heightPixels,float fontSize,Color color) {
        var label=new Label { Text=text,Bounds=new Rectangle(leftPixels,topPixels,widthPixels,heightPixels),ForeColor=color,
            Font=new Font("Segoe UI",fontSize,fontSize>=16?FontStyle.Bold:FontStyle.Regular),
            AutoEllipsis=true,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft };
        Controls.Add(label); return label;
    }
    Button ButtonAt(string text,int leftPixels,int topPixels,int widthPixels,Action action) {
        var button=new Button { Text=text,Bounds=new Rectangle(leftPixels,topPixels,widthPixels,32),FlatStyle=FlatStyle.Flat,
            BackColor=Color.FromArgb(36,52,71),ForeColor=Color.White };
        button.FlatAppearance.BorderSize=0;
        button.Click+=(sender,eventArgs)=>action(); Controls.Add(button);return button;
    }
    void Position() {
        var targetScreen=Screen.AllScreens.FirstOrDefault(screen=>screen.DeviceName==savedScreenName)
            ?? Screen.AllScreens.FirstOrDefault(screen=>!screen.Primary) ?? Screen.PrimaryScreen;
        var workingArea=targetScreen.WorkingArea;
        Location=new Point(workingArea.Left+Math.Max(0,(workingArea.Width-Width)/2),workingArea.Top+Math.Max(0,(workingArea.Height-Height)/2));
    }
    void Reveal() {
        if(!Visible) { Position(); Show(); }
        if(WindowState==FormWindowState.Minimized) WindowState=FormWindowState.Normal;
    }
    ComboBox Picker(int leftPixels) {
        var civilizationPicker=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,
            Font=new Font("Segoe UI",15,FontStyle.Bold),MaxDropDownItems=15};
        civilizationPicker.SetBounds(leftPixels,72,418,38);
        civilizationPicker.Items.Add("Choose civilization");
        civilizationPicker.Items.AddRange(catalog.Cards.Keys.OrderBy(civilizationName=>civilizationName).ToArray());
        civilizationPicker.SelectedIndex=0;
        civilizationPicker.SelectedIndexChanged+=(sender,eventArgs)=>{
            if (isUpdatingSelectors) {
                return;
            }

            isManualComparison = true;
            manualMatchId = matchSession.Current == null ? null : matchSession.Current.Id;
            PaintMatch(matchSession.Current);
        };
        Controls.Add(civilizationPicker); return civilizationPicker;
    }
    void Side(ComboBox picker, Label caption, string civilization, string playerName) {
        string catalogCivilizationName = catalog.Name(civilization);
        if (!isManualComparison) {
            picker.SelectedIndex = catalogCivilizationName == null ? 0 : picker.Items.IndexOf(catalogCivilizationName);
        }

        var card = catalog.Find(picker.SelectedItem as string);
        if (card != null) {
            string playerPrefix = isManualComparison || String.IsNullOrEmpty(playerName) ? "" : playerName + "   ·   ";
            caption.Text = playerPrefix + card.Role;
        } else if (String.IsNullOrEmpty(civilization) || isManualComparison) {
            caption.Text = "Select a civilization";
        } else {
            caption.Text = playerName + "   ·   " + civilization + "   ·   No data yet";
        }
    }

    void PaintMatch(Match match) {
        isUpdatingSelectors = true;
        Side(localCivilizationPicker, localPlayerCaption, match == null ? null : match.You, match == null ? "" : match.YourName);
        Side(opponentCivilizationPicker, opponentCaption, match == null ? null : match.Enemy, match == null ? "" : match.EnemyName);
        isUpdatingSelectors = false;

        exampleButton.Enabled = match == null && localCivilizationPicker.SelectedIndex == 0 && opponentCivilizationPicker.SelectedIndex == 0;
        RefreshCards();

        if (isManualComparison) {
            matchSummaryLabel.Text = "Manual comparison";
        } else if (match == null) {
            matchSummaryLabel.Text = "Waiting for a 1v1";
        } else {
            string mapPrefix = String.IsNullOrEmpty(match.Map) ? "" : match.Map + "   ·   ";
            matchSummaryLabel.Text = mapPrefix + "#" + match.Id;
        }
    }

    void RefreshCards() {
        string localCivilization = catalog.Name(localCivilizationPicker.SelectedItem as string);
        string opponentCivilization = catalog.Name(opponentCivilizationPicker.SelectedItem as string);
        comparisonPanel.Display(localCivilization, opponentCivilization, showUnitLines);
        localTreeButton.Text = "Your tree   /   " + (localCivilization ?? "Choose civ");
        opponentTreeButton.Text = "Opponent tree   /   " + (opponentCivilization ?? "Choose civ");
        localTechTree.SetCiv(localCivilization);
        opponentTechTree.SetCiv(opponentCivilization);
    }
    void Resume() {
        isManualComparison = false;
        manualMatchId = null;
        PaintMatch(matchSession.Current);
    }
    void Preview() {
        if (matchSession.Current != null || localCivilizationPicker.SelectedIndex != 0 || opponentCivilizationPicker.SelectedIndex != 0) {
            return;
        }

        isUpdatingSelectors = true;
        localCivilizationPicker.SelectedItem = "Britons";
        opponentCivilizationPicker.SelectedItem = "Franks";
        isUpdatingSelectors = false;
        isManualComparison = true;
        manualMatchId = matchSession.Current == null ? null : matchSession.Current.Id;
        PaintMatch(matchSession.Current);
    }
    Scout(bool startHidden) {
        Text="Scout  /  AoE II DE"; Font=new Font("Segoe UI",10);
        BackColor=ink; ClientSize=new Size(920,Math.Max(510,Math.Min(860,Screen.AllScreens.Min(screen=>screen.WorkingArea.Height)-65)));
        FormBorderStyle=FormBorderStyle.None; MaximizeBox=false;
        StartPosition=FormStartPosition.Manual;
        using(var registryKey=Registry.CurrentUser.CreateSubKey(Key)) {
            savedProfileId=(string)registryKey.GetValue("Profile",""); savedScreenName=(string)registryKey.GetValue("Screen","");
        }
        Position();
        ResizeEnd+=(sender,eventArgs)=>{
            savedScreenName=Screen.FromControl(this).DeviceName;
            using(var registryKey=Registry.CurrentUser.CreateSubKey(Key)) registryKey.SetValue("Screen",savedScreenName);
        };
        BuildTitle();
        overviewButton=ButtonAt("Overview",8,144,145,()=>SelectView(0));
        unitLinesButton=ButtonAt("Unit lines",158,144,145,()=>SelectView(1));
        localTreeButton=ButtonAt("Your tree",308,144,293,()=>SelectView(2));
        opponentTreeButton=ButtonAt("Opponent tree",606,144,306,()=>SelectView(3));
        TextAt("YOU",22,46,400,23,10,mint);
        TextAt("OPPONENT",468,46,400,23,10,gold);
        localCivilizationPicker=Picker(22);opponentCivilizationPicker=Picker(468);
        localPlayerCaption=TextAt("",22,110,425,28,10,muted);
        opponentCaption=TextAt("",468,110,425,28,10,muted);
        int footerTop=ClientSize.Height-96;
        comparisonPanel=new Comparison(catalog);
        foreach(Control panel in new Control[]{comparisonPanel,localTechTree,opponentTechTree}) {
            panel.SetBounds(8,181,904,footerTop-183);
            Controls.Add(panel);
        }
        SelectView(0);
        statusLabel=TextAt("Checking for Age of Empires II…",20,footerTop,885,35,10,mint);
        TextAt("AoE profile ID   /   blank for Steam",20,footerTop+36,227,32,10,muted);
        profileIdTextBox.Bounds=new Rectangle(252,footerTop+39,125,29); profileIdTextBox.Text=savedProfileId;
        Controls.Add(profileIdTextBox);
        ButtonAt("Save",385,footerTop+35,72,SaveProfile);
        startupCheckBox.SetBounds(490,footerTop+36,201,30); startupCheckBox.ForeColor=Color.White;
        startupCheckBox.Text="Start with Windows";
        using(var registryKey=Registry.CurrentUser.CreateSubKey(RunKey))
            startupCheckBox.Checked=(string)registryKey.GetValue("AoE2Scout")=="\""+Application.ExecutablePath+"\" /tray";
        startupCheckBox.CheckedChanged+=(sender,eventArgs)=>{
            using(var registryKey=Registry.CurrentUser.CreateSubKey(RunKey)) {
                if(startupCheckBox.Checked) registryKey.SetValue("AoE2Scout","\""+Application.ExecutablePath+"\" /tray");
                else registryKey.DeleteValue("AoE2Scout",false);
            }
        };
        Controls.Add(startupCheckBox);
        ButtonAt("Hide to tray",769,footerTop+35,128,Hide);
        TextAt("AoE2 Companion lookup while playing   ·   Standard tech tree  /  Siege Engineers  e56728e   ·   Availability only",20,footerTop+70,875,24,9,muted);
        var trayMenu=new ContextMenuStrip();
        trayMenu.Items.Add("Show Scout",null,(sender,eventArgs)=>{Reveal(); Activate();});
        trayMenu.Items.Add("Hide",null,(sender,eventArgs)=>Hide());
        trayMenu.Items.Add("Quit",null,(sender,eventArgs)=>{isQuitting=true; trayIcon.Dispose(); Application.Exit();});
        trayIcon.Text="Scout · AoE II DE"; trayIcon.Icon=Crest(16);
        trayIcon.ContextMenuStrip=trayMenu; trayIcon.DoubleClick+=(sender,eventArgs)=>{Reveal(); Activate();}; trayIcon.Visible=true;
        FormClosing+=(sender,eventArgs)=>{if(!isQuitting && eventArgs.CloseReason==CloseReason.UserClosing){eventArgs.Cancel=true; Hide();}};
        PaintMatch(null);
        if(!startHidden) Reveal();
        pollTimer.Tick+=async (sender,eventArgs)=>await PollAsync();
        pollTimer.Interval=InitialPollIntervalMilliseconds; pollTimer.Start();
    }
    void SaveProfile() {
        string enteredProfileId = profileIdTextBox.Text.Trim();
        uint numericProfileId;
        if (enteredProfileId != "" && (!uint.TryParse(enteredProfileId, out numericProfileId) || numericProfileId == 0)) {
            statusLabel.Text = "Enter a numeric AoE profile ID or leave blank for Steam.";
            return;
        }

        using (var settings = Registry.CurrentUser.CreateSubKey(Key)) {
            settings.SetValue("Profile", enteredProfileId);
        }

        // Invalidate any in-flight lookup and clear the Steam mapping for the next poll.
        savedProfileId = enteredProfileId;
        profileRevision++;
        steamAccountId = resolvedProfileId = "";
        matchSession = new Session();
        isManualComparison = false;
        PaintMatch(null);
        statusLabel.Text = "Saved. Checking on next refresh…";
        pollTimer.Interval = InitialPollIntervalMilliseconds;
    }
    static HttpClient CreateCompanionHttpClient() {
        var client = new HttpClient {
            BaseAddress = new Uri(Api),
            Timeout = TimeSpan.FromMilliseconds(RequestTimeoutMilliseconds)
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("AoE2Scout/0.1");
        return client;
    }

    static async Task<string> GetAsync(string path) {
        using var response = await companionHttpClient.GetAsync(path).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode) {
            int? retryAfterSeconds = null;
            if (response.Headers.TryGetValues("Retry-After", out var values) &&
                int.TryParse(String.Join(",", values), out int seconds)) {
                retryAfterSeconds = seconds;
            }

            throw new CompanionHttpException(response, retryAfterSeconds);
        }
        return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
    }

    // Keep retry metadata after disposing the HTTP response.
    sealed class CompanionHttpException : HttpRequestException {
        public int? RetryAfterSeconds { get; }

        public CompanionHttpException(HttpResponseMessage response, int? retryAfterSeconds)
            : base("Companion lookup failed: " + response.StatusCode, null, response.StatusCode) {
            RetryAfterSeconds = retryAfterSeconds;
        }
    }
    static bool Running() {
        var gameProcesses=Process.GetProcessesByName("AoE2DE_s");
        foreach(var gameProcess in gameProcesses) gameProcess.Dispose();
        return gameProcesses.Length>0;
    }
    void AcceptMatch(Match match) {
        bool hadMatch = matchSession.Current != null;
        bool shouldOpen = matchSession.Apply(match);
        if (shouldOpen && match.Id != manualMatchId) {
            isManualComparison = false;
        }

        PaintMatch(matchSession.Current);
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
        pollTimer.Stop();
        int requestedRevision = profileRevision;
        int delaySeconds = IdlePollIntervalSeconds;
        try {
            if (!Running()) {
                if (matchSession.Current != null && !isManualComparison) {
                    PaintMatch(null);
                    Hide();
                }
                matchSession = new Session();
                statusLabel.Text = "Waiting for Age of Empires II DE   ·   Watching from the tray";
                return;
            }

            delaySeconds = LivePollIntervalSeconds;
            string profileId = savedProfileId;
            if (profileId == "") {
                int activeAccount = Convert.ToInt32(Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Valve\Steam\ActiveProcess", "ActiveUser", 0));
                if (activeAccount == 0) {
                    statusLabel.Text = "Steam unavailable. Enter your AoE profile ID below.";
                    return;
                }

                string currentSteamId = (SteamIdBase + (uint)activeAccount).ToString();
                if (currentSteamId != steamAccountId) {
                    matchSession = new Session();
                    PaintMatch(null);
                    string foundProfileId = await Task.Run(async () => Match.Profile(await GetAsync("profiles?steam_id=" + currentSteamId)));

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

            var match = await Task.Run(async () => Match.Read(
                await GetAsync("matches?profile_ids=" + Uri.EscapeDataString(profileId) + "&limit=1"), profileId, DateTime.UtcNow));
            if (requestedRevision != profileRevision || !Running()) {
                return;
            }

            consecutiveFailures = 0;
            AcceptMatch(match);
            string matchStatus = match == null ? "Watching for a 1v1" :
                match.Pending ? "Waiting for civilization picks" : "Live 1v1";
            statusLabel.Text = matchStatus + "   ·   Profile " + profileId + "   ·   Checked " + DateTime.Now.ToString("HH:mm:ss");
        } catch (Exception exception) {
            delaySeconds = Math.Min(MaximumBackoffSeconds, LivePollIntervalSeconds << Math.Min(4, ++consecutiveFailures));
            if (exception is CompanionHttpException httpException && httpException.RetryAfterSeconds.HasValue) {
                delaySeconds = Math.Max(delaySeconds,
                    Math.Min(httpException.RetryAfterSeconds.Value, MaximumRetryAfterSeconds));
            }
            statusLabel.Text = "Lookup failed   ·   Data may be stale   ·   Retrying in " + delaySeconds + "s";
        } finally {
            if (!isQuitting) {
                pollTimer.Interval = requestedRevision == profileRevision
                    ? delaySeconds * 1000 : InitialPollIntervalMilliseconds;
                pollTimer.Start();
            }
        }
    }

    [STAThread] static void Main(string[] arguments) {
        bool isFirstInstance;
        using(var mutex=new System.Threading.Mutex(true,@"Local\AoE2Scout_v1",out isFirstInstance)) {
            if(!isFirstInstance){MessageBox.Show("Scout is running. Double-click its tray icon to open it.");return;}
            Application.EnableVisualStyles();
            using(var window=new Scout(arguments.Contains("/tray"))) Application.Run();
        }
    }
}
