using System;
using System.Windows.Forms;
using System.Drawing;

partial class Scout {
    void CaptureWindow(Bitmap screenshot) {
        Refresh();
        Application.DoEvents();
        using(var graphics=Graphics.FromImage(screenshot))graphics.CopyFromScreen(PointToScreen(Point.Empty),Point.Empty,ClientSize);
    }
    void CheckPair(string expectedLocalCivilization,string expectedOpponentCivilization) {
        Application.DoEvents();
        if(localCivilizationPicker.Text!=expectedLocalCivilization || opponentCivilizationPicker.Text!=expectedOpponentCivilization || comparisonPanel.LeftCard!=catalog.Find(expectedLocalCivilization) || comparisonPanel.RightCard!=catalog.Find(expectedOpponentCivilization))
            throw new Exception("Unexpected selection or cards for "+expectedLocalCivilization+" / "+expectedOpponentCivilization);
    }
    public static void VerifyWindow() {
        using(var window=new Scout(true)) {
            window.pollTimer.Stop();
            window.Reveal();
            if(window.FormBorderStyle!=FormBorderStyle.None || window.Icon.Width!=32 || window.trayIcon.Icon.Width!=16)
                throw new Exception("title bar and icons");
            window.closeToTrayButton.PerformClick();
            if(window.Visible || window.IsDisposed || !window.trayIcon.Visible)throw new Exception("close to tray");
            window.Reveal();
            if(!window.Visible || window.minimizeButton.AccessibleName!="Minimize")throw new Exception("restore");
            Console.WriteLine("PASS title bar, icons, close to tray and restore");
            window.exampleButton.PerformClick();
            window.CheckPair("Britons","Franks");
            window.localCivilizationPicker.SelectedItem="Japanese"; window.opponentCivilizationPicker.SelectedItem="Mongols";
            for(int viewSwitchIndex=0;viewSwitchIndex<4;viewSwitchIndex++) {
                (window.showUnitLines?window.overviewButton:window.unitLinesButton).PerformClick();
                window.CheckPair("Japanese","Mongols");
                window.exampleButton.PerformClick();
                window.AcceptMatch(null);
                window.CheckPair("Japanese","Mongols");
            }
            window.Resume();
            window.opponentCivilizationPicker.SelectedItem="Spanish";
            window.exampleButton.PerformClick();
            window.CheckPair("Choose civilization","Spanish");
            window.Hide();
            var pendingMatch=new Match { Id="100", Start=DateTime.UtcNow, You="Pending",Enemy="Turks",Map="Arabia" };
            window.AcceptMatch(pendingMatch);
            Application.DoEvents();
            if(!window.Visible || window.localCivilizationPicker.SelectedIndex!=0 || window.opponentCivilizationPicker.Text!="Turks") throw new Exception("pending");
            var resolvedMatch=Match.Read(@"{'matches':[{'matchId':100,'started':'2026-01-01T12:00:00Z',
                'finished':null,'teams':[{'players':[{'profileId':7,'civ':'mayans','civName':'Maya'}]},
                {'players':[{'profileId':8,'civ':'incas','civName':'Inca'}]}]}]}".Replace('\'','"'),
                "7",new DateTime(2026,1,1,12,1,0,DateTimeKind.Utc));
            resolvedMatch.Start=pendingMatch.Start;
            window.AcceptMatch(resolvedMatch);
            window.CheckPair("Mayans","Incas");
            if(window.localTechTree.Civ!="Mayans" || window.opponentTechTree.Civ!="Incas")throw new Exception("Maya / Inca trees");
            Console.WriteLine("PASS pending to Maya / Inca cards and trees");
            pendingMatch.You="Goths"; window.AcceptMatch(pendingMatch);
            if(window.localCivilizationPicker.Text!="Goths") throw new Exception("pick");
            window.localCivilizationPicker.SelectedItem="Celts";window.AcceptMatch(pendingMatch);
            if(window.localCivilizationPicker.Text!="Celts")throw new Exception("manual");
            window.Resume();
            if(window.localCivilizationPicker.Text!="Goths")throw new Exception("resume");
            window.Hide();window.AcceptMatch(pendingMatch);
            if(window.Visible)throw new Exception("dismissal");
            window.localCivilizationPicker.SelectedItem="Celts";
            window.AcceptMatch(new Match { Id="101",Start=pendingMatch.Start.AddMinutes(1),Map="Arabia",YourName="Player 1",EnemyName="Player 2",You="Persians",Enemy="Poles" });
            if(!window.Visible || window.localCivilizationPicker.Text!="Persians" || window.opponentCivilizationPicker.Text!="Poles")throw new Exception("new match");
            (window.showUnitLines?window.overviewButton:window.unitLinesButton).PerformClick();
            Application.DoEvents();
            window.exampleButton.PerformClick();
            window.CheckPair("Persians","Poles");
            if(!window.showUnitLines)throw new Exception("unit lines");
            if(Environment.GetEnvironmentVariable("SCOUT_CAPTURE")!=null) {
                using(var screenshot=new Bitmap(window.ClientSize.Width,window.ClientSize.Height)) {
                    window.CaptureWindow(screenshot);
                    screenshot.Save("lines.png");
                    (window.showUnitLines?window.overviewButton:window.unitLinesButton).PerformClick();
                    window.AcceptMatch(null);window.Reveal();window.exampleButton.PerformClick();
                    Application.DoEvents();
                    window.CaptureWindow(screenshot);
                    screenshot.Save("overview.png");
                    (window.showUnitLines?window.overviewButton:window.unitLinesButton).PerformClick();
                }
            }
            window.localCivilizationPicker.SelectedItem="Armenians";window.opponentCivilizationPicker.SelectedItem="Franks";
            window.localTreeButton.PerformClick();
            window.localTechTree.SelectPage(1);
            window.opponentTreeButton.PerformClick();
            window.opponentTechTree.SelectPage(4);
            window.localTreeButton.PerformClick();
            if(window.localTechTree.Page.Title!="Barracks" || window.opponentTechTree.Page.Title!="Blacksmith") throw new Exception("building selection");
            window.CheckPair("Armenians","Franks");
            if(!window.localTechTree.Visible || window.opponentTechTree.Visible || window.comparisonPanel.Visible)throw new Exception("wrong panel");
            Application.DoEvents();
            if(Environment.GetEnvironmentVariable("SCOUT_CAPTURE")!=null) {
                using(var screenshot=new Bitmap(window.ClientSize.Width,window.ClientSize.Height)) {
                    window.CaptureWindow(screenshot);
                    screenshot.Save("tree.png");
                }
            }
            window.localTechTree.previousBuildingButton.PerformClick();
            if(window.localTechTree.previousBuildingButton.Enabled || window.localTechTree.Page.Title!="Archery Range")throw new Exception("first building");
            window.localTechTree.nextBuildingButton.PerformClick();
            if(window.localTechTree.Page.Title!="Barracks")throw new Exception("next building");
            window.localTechTree.SelectPage(6);
            window.localTechTree.panRightButton.PerformClick();
            if(window.localTechTree.FirstColumn!=1 || !window.localTechTree.panLeftButton.Enabled) throw new Exception("pan right");
            window.opponentTreeButton.PerformClick();
            window.opponentTechTree.SelectPage(6);
            window.opponentTechTree.panRightButton.PerformClick();window.opponentTechTree.panRightButton.PerformClick();
            window.localTreeButton.PerformClick();
            if(window.localTechTree.FirstColumn!=1 || window.opponentTechTree.FirstColumn!=2)throw new Exception("independent positions");
            if(Environment.GetEnvironmentVariable("SCOUT_CAPTURE")!=null) {
                using(var screenshot=new Bitmap(window.ClientSize.Width,window.ClientSize.Height)) {
                    window.CaptureWindow(screenshot);screenshot.Save("navigation.png");
                }
            }
            window.localTechTree.panLeftButton.PerformClick();
            if(window.localTechTree.FirstColumn!=0 || window.localTechTree.panLeftButton.Enabled)throw new Exception("pan left");
            int totalTreeEntries=0,wideBranchCount=0;
            foreach(var civilizationBranches in Branch.Load()) {
                window.localCivilizationPicker.SelectedItem=civilizationBranches.Key;
                window.opponentCivilizationPicker.SelectedItem=civilizationBranches.Key;
                if(window.localTechTree.Civ!=civilizationBranches.Key || window.opponentTechTree.Civ!=civilizationBranches.Key)throw new Exception("tree mismatch");
                for(int branchIndex=0;branchIndex<civilizationBranches.Value.Length;branchIndex++){
                    window.localTechTree.SelectPage(branchIndex);
                    if(window.localTechTree.Page.Title!=civilizationBranches.Value[branchIndex].Title)throw new Exception("page mismatch");
                    if(window.localTechTree.panRightButton.Visible) {
                        wideBranchCount++;
                        int panSteps=0;
                        while(window.localTechTree.panRightButton.Enabled && ++panSteps<=30)window.localTechTree.panRightButton.PerformClick();
                        int columnCount=0;
                        foreach(var node in window.localTechTree.Page.Nodes)columnCount=Math.Max(columnCount,node.X+1);
                        if(panSteps!=columnCount-6 || window.localTechTree.FirstColumn!=panSteps)throw new Exception("last column");
                    }
                    totalTreeEntries+=window.localTechTree.Page.Nodes.Length;
                }
            }
            Console.WriteLine("PASS left/right, building navigation, independent positions and "+wideBranchCount+" wide branches");
            if(wideBranchCount==0 || totalTreeEntries!=9738)throw new Exception("tree coverage");
            Console.WriteLine("PASS both trees for 56 civilizations and "+totalTreeEntries+" entries");
            window.unitLinesButton.PerformClick();
            window.comparisonPanel.Height=340;
            Application.DoEvents(); window.comparisonPanel.Refresh();
            if(!window.comparisonPanel.VerticalScroll.Visible)throw new Exception("scrollbar");
            window.comparisonPanel.AutoScrollPosition=new Point(0,180);
            if(window.comparisonPanel.AutoScrollPosition.Y>=0)throw new Exception("scroll");
            window.opponentCivilizationPicker.SelectedItem="Incas";
            foreach(string civilizationName in window.catalog.Cards.Keys) {
                window.localCivilizationPicker.SelectedItem=civilizationName;
                window.comparisonPanel.Refresh();
                (window.showUnitLines?window.overviewButton:window.unitLinesButton).PerformClick();
                window.CheckPair(civilizationName,"Incas");
                window.comparisonPanel.Refresh();
            }
            window.Resume();window.AcceptMatch(new Match {Id="102",Start=pendingMatch.Start.AddMinutes(2),You="Turks",Enemy="Celts"});
            window.AcceptMatch(null);
            if(window.Visible || window.localCivilizationPicker.SelectedIndex!=0)throw new Exception("end");
            window.trayIcon.Dispose();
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
