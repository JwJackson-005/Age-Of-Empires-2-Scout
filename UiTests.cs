using System;
using System.Windows.Forms;
using System.Drawing;

partial class Scout {
    void CaptureWindow(Bitmap img) {
        Refresh();
        Application.DoEvents();
        using(var g=Graphics.FromImage(img))g.CopyFromScreen(PointToScreen(Point.Empty),Point.Empty,ClientSize);
    }
    void CheckPair(string x,string y) {
        Application.DoEvents();
        if(left.Text!=x || right.Text!=y || board.LeftCard!=data.Find(x) || board.RightCard!=data.Find(y))
            throw new Exception("Unexpected selection or cards for "+x+" / "+y);
    }
    public static void VerifyWindow() {
        using(var w=new Scout(true)) {
            w.clock.Stop();
            w.Reveal();
            if(w.FormBorderStyle!=FormBorderStyle.None || w.Icon.Width!=32 || w.tray.Icon.Width!=16)
                throw new Exception("title bar and icons");
            w.closeToTray.PerformClick();
            if(w.Visible || w.IsDisposed || !w.tray.Visible)throw new Exception("close to tray");
            w.Reveal();
            if(!w.Visible || w.minimize.AccessibleName!="Minimize")throw new Exception("restore");
            Console.WriteLine("PASS title bar, icons, close to tray and restore");
            w.example.PerformClick();
            w.CheckPair("Britons","Franks");
            w.left.SelectedItem="Japanese"; w.right.SelectedItem="Mongols";
            for(int i=0;i<4;i++) {
                (w.details?w.overview:w.tab).PerformClick();
                w.CheckPair("Japanese","Mongols");
                w.example.PerformClick();
                w.AcceptMatch(null);
                w.CheckPair("Japanese","Mongols");
            }
            w.Resume();
            w.right.SelectedItem="Spanish";
            w.example.PerformClick();
            w.CheckPair("Choose civilization","Spanish");
            w.Hide();
            var m=new Match { Id="100", Start=DateTime.UtcNow, You="Pending",Enemy="Turks",Map="Arabia" };
            w.AcceptMatch(m);
            Application.DoEvents();
            if(!w.Visible || w.left.SelectedIndex!=0 || w.right.Text!="Turks") throw new Exception("pending");
            var resolved=Match.Read(@"{'matches':[{'matchId':100,'started':'2026-01-01T12:00:00Z',
                'finished':null,'teams':[{'players':[{'profileId':7,'civ':'mayans','civName':'Maya'}]},
                {'players':[{'profileId':8,'civ':'incas','civName':'Inca'}]}]}]}".Replace('\'','"'),
                "7",new DateTime(2026,1,1,12,1,0,DateTimeKind.Utc));
            resolved.Start=m.Start;
            w.AcceptMatch(resolved);
            w.CheckPair("Mayans","Incas");
            if(w.yours.Civ!="Mayans" || w.theirs.Civ!="Incas")throw new Exception("Maya / Inca trees");
            Console.WriteLine("PASS pending to Maya / Inca cards and trees");
            m.You="Goths"; w.AcceptMatch(m);
            if(w.left.Text!="Goths") throw new Exception("pick");
            w.left.SelectedItem="Celts";w.AcceptMatch(m);
            if(w.left.Text!="Celts")throw new Exception("manual");
            w.Resume();
            if(w.left.Text!="Goths")throw new Exception("resume");
            w.Hide();w.AcceptMatch(m);
            if(w.Visible)throw new Exception("dismissal");
            w.left.SelectedItem="Celts";
            w.AcceptMatch(new Match { Id="101",Start=m.Start.AddMinutes(1),Map="Arabia",YourName="Player 1",EnemyName="Player 2",You="Persians",Enemy="Poles" });
            if(!w.Visible || w.left.Text!="Persians" || w.right.Text!="Poles")throw new Exception("new match");
            (w.details?w.overview:w.tab).PerformClick();
            Application.DoEvents();
            w.example.PerformClick();
            w.CheckPair("Persians","Poles");
            if(!w.details)throw new Exception("unit lines");
            if(Environment.GetEnvironmentVariable("SCOUT_CAPTURE")!=null) {
                using(var img=new Bitmap(w.ClientSize.Width,w.ClientSize.Height)) {
                    w.CaptureWindow(img);
                    img.Save("lines.png");
                    (w.details?w.overview:w.tab).PerformClick();
                    w.AcceptMatch(null);w.Reveal();w.example.PerformClick();
                    Application.DoEvents();
                    w.CaptureWindow(img);
                    img.Save("overview.png");
                    (w.details?w.overview:w.tab).PerformClick();
                }
            }
            w.left.SelectedItem="Armenians";w.right.SelectedItem="Franks";
            w.yourTab.PerformClick();
            w.yours.SelectPage(1);
            w.theirTab.PerformClick();
            w.theirs.SelectPage(4);
            w.yourTab.PerformClick();
            if(w.yours.Page.Title!="Barracks" || w.theirs.Page.Title!="Blacksmith") throw new Exception("building selection");
            w.CheckPair("Armenians","Franks");
            if(!w.yours.Visible || w.theirs.Visible || w.board.Visible)throw new Exception("wrong panel");
            Application.DoEvents();
            if(Environment.GetEnvironmentVariable("SCOUT_CAPTURE")!=null) {
                using(var img=new Bitmap(w.ClientSize.Width,w.ClientSize.Height)) {
                    w.CaptureWindow(img);
                    img.Save("tree.png");
                }
            }
            w.yours.previous.PerformClick();
            if(w.yours.previous.Enabled || w.yours.Page.Title!="Archery Range")throw new Exception("first building");
            w.yours.next.PerformClick();
            if(w.yours.Page.Title!="Barracks")throw new Exception("next building");
            w.yours.SelectPage(6);
            w.yours.forward.PerformClick();
            if(w.yours.FirstColumn!=1 || !w.yours.back.Enabled) throw new Exception("pan right");
            w.theirTab.PerformClick();
            w.theirs.SelectPage(6);
            w.theirs.forward.PerformClick();w.theirs.forward.PerformClick();
            w.yourTab.PerformClick();
            if(w.yours.FirstColumn!=1 || w.theirs.FirstColumn!=2)throw new Exception("independent positions");
            if(Environment.GetEnvironmentVariable("SCOUT_CAPTURE")!=null) {
                using(var img=new Bitmap(w.ClientSize.Width,w.ClientSize.Height)) {
                    w.CaptureWindow(img);img.Save("navigation.png");
                }
            }
            w.yours.back.PerformClick();
            if(w.yours.FirstColumn!=0 || w.yours.back.Enabled)throw new Exception("pan left");
            int total=0,wide=0;
            foreach(var pair in Branch.Load()) {
                w.left.SelectedItem=pair.Key;
                w.right.SelectedItem=pair.Key;
                if(w.yours.Civ!=pair.Key || w.theirs.Civ!=pair.Key)throw new Exception("tree mismatch");
                for(int j=0;j<pair.Value.Length;j++){
                    w.yours.SelectPage(j);
                    if(w.yours.Page.Title!=pair.Value[j].Title)throw new Exception("page mismatch");
                    if(w.yours.forward.Visible) {
                        wide++;
                        int steps=0;
                        while(w.yours.forward.Enabled && ++steps<=30)w.yours.forward.PerformClick();
                        int columns=0;
                        foreach(var n in w.yours.Page.Nodes)columns=Math.Max(columns,n.X+1);
                        if(steps!=columns-6 || w.yours.FirstColumn!=steps)throw new Exception("last column");
                    }
                    total+=w.yours.Page.Nodes.Length;
                }
            }
            Console.WriteLine("PASS left/right, building navigation, independent positions and "+wide+" wide branches");
            if(wide==0 || total!=9738)throw new Exception("tree coverage");
            Console.WriteLine("PASS both trees for 56 civilizations and "+total+" entries");
            w.tab.PerformClick();
            w.board.Height=340;
            Application.DoEvents(); w.board.Refresh();
            if(!w.board.VerticalScroll.Visible)throw new Exception("scrollbar");
            w.board.AutoScrollPosition=new Point(0,180);
            if(w.board.AutoScrollPosition.Y>=0)throw new Exception("scroll");
            w.right.SelectedItem="Incas";
            foreach(string name in w.data.Cards.Keys) {
                w.left.SelectedItem=name;
                w.board.Refresh();
                (w.details?w.overview:w.tab).PerformClick();
                w.CheckPair(name,"Incas");
                w.board.Refresh();
            }
            w.Resume();w.AcceptMatch(new Match {Id="102",Start=m.Start.AddMinutes(2),You="Turks",Enemy="Celts"});
            w.AcceptMatch(null);
            if(w.Visible || w.left.SelectedIndex!=0)throw new Exception("end");
            w.tray.Dispose();
            Console.WriteLine("PASS simulated match lifecycle, manual override, both views for 56 civs, scroll");
        }
    }
}
class UiTests {
    [STAThread] static void Main() {
        Application.EnableVisualStyles();
        Scout.VerifyWindow();
    }
}
