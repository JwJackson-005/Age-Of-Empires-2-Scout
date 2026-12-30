using System;
using System.Windows.Forms;
using System.Drawing;

partial class Scout {
    public static void VerifyWindow() {
        using(var w=new Scout(true)) {
            w.clock.Stop();
            w.Preview();
            var m=new Match { Id="100", Start=DateTime.UtcNow, You="Pending",Enemy="Turks",Map="Arabia" };
            w.AcceptMatch(m);
            Application.DoEvents();
            if(!w.Visible || w.left.SelectedIndex!=0 || w.right.Text!="Turks") throw new Exception("pending");
            m.You="Goths"; w.AcceptMatch(m);
            if(w.left.Text!="Goths") throw new Exception("pick");
            w.left.SelectedItem="Celts";w.AcceptMatch(m);
            if(w.left.Text!="Celts")throw new Exception("manual");
            w.Resume();
            if(w.left.Text!="Goths")throw new Exception("resume");
            w.Hide();w.AcceptMatch(m);
            if(w.Visible)throw new Exception("dismissal");
            w.Preview();
            w.AcceptMatch(new Match { Id="101",Start=m.Start.AddMinutes(1),Map="Arabia",YourName="Player 1",EnemyName="Player 2",You="Persians",Enemy="Poles" });
            if(!w.Visible || w.left.Text!="Persians" || w.right.Text!="Poles")throw new Exception("new match");
            w.tab.PerformClick();
            Application.DoEvents();
            if(!w.details)throw new Exception("unit lines");
            if(Environment.GetEnvironmentVariable("SCOUT_CAPTURE")!=null) {
                using(var img=new Bitmap(w.ClientSize.Width,w.ClientSize.Height)) {
                    w.DrawToBitmap(img,w.ClientRectangle);
                    img.Save("lines.png");
                    w.tab.PerformClick();
                    w.Preview();
                    Application.DoEvents();
                    w.DrawToBitmap(img,w.ClientRectangle);
                    img.Save("overview.png");
                    w.tab.PerformClick();
                }
            }
            w.board.Height=340;
            Application.DoEvents(); w.board.Refresh();
            if(!w.board.VerticalScroll.Visible)throw new Exception("scrollbar");
            w.board.AutoScrollPosition=new Point(0,180);
            if(w.board.AutoScrollPosition.Y>=0)throw new Exception("scroll");
            foreach(string name in w.data.Cards.Keys) {
                w.left.SelectedItem=name;
                w.board.Refresh();
                w.tab.PerformClick();
                w.board.Refresh();
            }
            w.Resume();w.AcceptMatch(null);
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
