using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows.Forms;

public class TreeNodeData {
    public string Name,Kind;
    public bool Missing;
    public int X,Y,Parent;
}
public class Branch {
    public string Title {get;set;}
    public string Requires;
    public int Age;
    public bool Missing;
    public TreeNodeData[] Nodes;
    public static Dictionary<string,Branch[]> Load() {
        using(var stream=typeof(Branch).Assembly.GetManifestResourceStream("trees.json"))
        using(var reader=new StreamReader(stream))
            return new JavaScriptSerializer().Deserialize<Dictionary<string,Branch[]>>(reader.ReadToEnd());
    }
}
class TechTree : Panel {
    static readonly Dictionary<string,Branch[]> civilizationTrees=Branch.Load();
    static readonly string[] ageNames={"Dark","Feudal","Castle","Imperial"};
    readonly ComboBox buildingPicker=new ComboBox();
    readonly Label branchInfoLabel=new Label();
    readonly Button openOnlineButton=new Button();
    readonly Diagram diagram=new Diagram();
    internal readonly Button previousBuildingButton=new Button(),nextBuildingButton=new Button(),panLeftButton=new Button(),panRightButton=new Button();
    readonly Label columnRangeLabel=new Label();
    internal int FirstColumn {get {return diagram.FirstVisibleColumn;}}
    void Nav(Button button,string title,int leftPixels,int topPixels,int widthPixels,Action action) {
        button.SetBounds(leftPixels,topPixels,widthPixels,30);
        button.Text=title;
        button.FlatStyle=FlatStyle.Flat;
        button.FlatAppearance.BorderSize=0;
        button.BackColor=Color.FromArgb(42,63,84);
        button.ForeColor=Color.White;
        button.Click+=(sender,eventArgs)=>action();
        Controls.Add(button);
    }
    void UpdateNavigation() {
        previousBuildingButton.Enabled=buildingPicker.SelectedIndex>0;
        nextBuildingButton.Enabled=buildingPicker.SelectedIndex>=0 && buildingPicker.SelectedIndex+1<buildingPicker.Items.Count;
        panLeftButton.Visible=panRightButton.Visible=columnRangeLabel.Visible=diagram.MaximumFirstColumn>0;
        panLeftButton.Enabled=diagram.FirstVisibleColumn>0;
        panRightButton.Enabled=diagram.FirstVisibleColumn<diagram.MaximumFirstColumn;
        columnRangeLabel.Text=String.Format("Columns {0}–{1} of {2}",diagram.FirstVisibleColumn+1,diagram.FirstVisibleColumn+diagram.VisibleColumnCount,diagram.ColumnCount);
    }
    internal string Civ {get;private set;}
    internal Branch Page {get {return buildingPicker.SelectedItem as Branch;}}
    internal void SelectPage(int pageIndex) {buildingPicker.SelectedIndex=pageIndex;}
    public TechTree() {
        BackColor=Color.FromArgb(23,35,51);
        Nav(previousBuildingButton,"‹  Prev",10,6,72,()=>buildingPicker.SelectedIndex--);
        buildingPicker.SetBounds(90,9,185,30);
        Nav(nextBuildingButton,"Next  ›",283,6,72,()=>buildingPicker.SelectedIndex++);
        Nav(panLeftButton,"← Left",555,42,76,()=>diagram.MoveColumns(-1));
        Nav(panRightButton,"Right →",814,42,76,()=>diagram.MoveColumns(1));
        columnRangeLabel.SetBounds(632,42,181,30);
        columnRangeLabel.TextAlign=ContentAlignment.MiddleCenter;
        columnRangeLabel.ForeColor=Color.WhiteSmoke;
        Controls.Add(columnRangeLabel);
        diagram.Changed=UpdateNavigation;
        string[] legendLabels={"●  Unit","◆  Technology","■  Building","×  Unavailable"};
        Color[] legendColors={Color.FromArgb(99,228,193),Color.FromArgb(255,201,119),Color.FromArgb(147,191,255),Color.FromArgb(248,146,145)};
        for(int legendIndex=0;legendIndex<4;legendIndex++) {
            var legend=new Label {Text=legendLabels[legendIndex],ForeColor=legendColors[legendIndex],TextAlign=ContentAlignment.MiddleCenter};
            legend.SetBounds(4+legendIndex*131,42,131,30);
            Controls.Add(legend);
        }
        buildingPicker.DropDownStyle=ComboBoxStyle.DropDownList;
        buildingPicker.DisplayMember="Title";
        buildingPicker.MaxDropDownItems=18;
        buildingPicker.SelectedIndexChanged+=(sender,eventArgs)=>RenderPage();
        branchInfoLabel.SetBounds(365,1,348,40);
        branchInfoLabel.TextAlign=ContentAlignment.MiddleLeft;
        branchInfoLabel.ForeColor=Color.WhiteSmoke;
        openOnlineButton.SetBounds(720,6,170,32);
        openOnlineButton.FlatStyle=FlatStyle.Flat;
        openOnlineButton.FlatAppearance.BorderSize=0;
        openOnlineButton.BackColor=Color.FromArgb(36,52,71);
        openOnlineButton.ForeColor=Color.White;
        openOnlineButton.Text="Open full tree online";
        openOnlineButton.Click+=(sender,eventArgs)=>{
            if(Civ==null)return;
            string treeUrl="https://aoe2techtree.net/?lng=en#"+Uri.EscapeDataString(Civ);
            try {Process.Start(new ProcessStartInfo(treeUrl){UseShellExecute=true});}
            catch(System.ComponentModel.Win32Exception){MessageBox.Show(treeUrl,"Open in your browser");}
        };
        Controls.AddRange(new Control[]{buildingPicker,branchInfoLabel,openOnlineButton,diagram});
        Resize+=(sender,eventArgs)=>diagram.SetBounds(0,78,Width,Math.Max(0,Height-78));
    }
    public void SetCiv(string civilizationName) {
        if(civilizationName==Civ && buildingPicker.Items.Count>0)return;
        var previousBranchTitle=Page==null?null:Page.Title;
        Civ=civilizationName;
        buildingPicker.Items.Clear();
        openOnlineButton.Enabled=buildingPicker.Enabled=civilizationName!=null;
        if(civilizationName!=null) {
            buildingPicker.Items.AddRange(civilizationTrees[civilizationName]);
            buildingPicker.SelectedIndex=Math.Max(0,Array.FindIndex(civilizationTrees[civilizationName],branch=>branch.Title==previousBranchTitle));
        }
        RenderPage();
    }
    void RenderPage() {
        var page = Page;
        if (page == null) {
            branchInfoLabel.Text = "Choose a civilization above to see its tree.";
        } else if (page.Age < 0) {
            branchInfoLabel.Text = Civ + "   /   Buildings by age";
        } else {
            string description = Civ + "   /   " + ageNames[page.Age] + " Age";
            if (page.Missing) {
                description += "   /   Unavailable";
            } else if (!String.IsNullOrEmpty(page.Requires)) {
                description += "   /   Requires " + page.Requires;
            }
            branchInfoLabel.Text = description;
        }

        diagram.ShowBranch(page);
    }
    class Diagram : Panel {
        Branch page;
        readonly Font labelFont=new Font("Segoe UI",9,FontStyle.Bold);
        readonly Font nodeFont=new Font("Segoe UI",9);
        readonly Color unitColor=Color.FromArgb(99,228,193),technologyColor=Color.FromArgb(255,201,119),
            unavailableColor=Color.FromArgb(248,146,145),buildingColor=Color.FromArgb(147,191,255);
        const int AgeLabelWidth = 102;
        const int MinimumColumnWidth = 126;
        const int MaximumColumnWidth = 194;
        const int MinimumRowHeight = 58;
        const int RowsPerTree = 8;
        int rowHeight, columnWidth;
        public Action Changed;
        public int FirstVisibleColumn,ColumnCount,VisibleColumnCount;
        public int MaximumFirstColumn {get {return ColumnCount-VisibleColumnCount;}}
        public void MoveColumns(int columnDelta) {
            FirstVisibleColumn=Math.Max(0,Math.Min(MaximumFirstColumn,FirstVisibleColumn+columnDelta));
            if(Changed!=null)Changed();
            Invalidate();
        }
        public Diagram() {
            DoubleBuffered=true;AutoScroll=true;TabStop=true;ResizeRedraw=true;
            Resize+=(sender,eventArgs)=>LayoutGrid();
        }
        protected override void Dispose(bool disposing) {
            if(disposing){labelFont.Dispose();nodeFont.Dispose();}
            base.Dispose(disposing);
        }
        public void ShowBranch(Branch branch) {
            page=branch; FirstVisibleColumn=0;
            AutoScrollPosition=Point.Empty;
            LayoutGrid();
            Invalidate();
        }
        void LayoutGrid() {
            ColumnCount = page == null ? 0 : page.Nodes.Max(node => node.X) + 1;
            int availableWidth = Math.Max(1, Width - AgeLabelWidth - SystemInformation.VerticalScrollBarWidth - 4);
            VisibleColumnCount = Math.Min(ColumnCount, Math.Max(1, availableWidth / MinimumColumnWidth));
            columnWidth = Math.Min(MaximumColumnWidth, availableWidth / Math.Max(1, VisibleColumnCount));
            rowHeight = Math.Max(MinimumRowHeight, Height / RowsPerTree);
            AutoScrollMinSize = page == null ? Size.Empty : new Size(0, rowHeight * RowsPerTree);
            MoveColumns(0);
        }
        protected override void OnScroll(ScrollEventArgs eventArgs){base.OnScroll(eventArgs);Invalidate();}
        protected override void OnMouseWheel(MouseEventArgs eventArgs){
            if(MaximumFirstColumn>0 && ((ModifierKeys & Keys.Shift)!=0 || !VerticalScroll.Visible)) {
                MoveColumns(-Math.Sign(eventArgs.Delta));
                var handledMouseEvent=eventArgs as HandledMouseEventArgs;
                if(handledMouseEvent!=null)handledMouseEvent.Handled=true;
            } else {base.OnMouseWheel(eventArgs);Invalidate();}
        }
        void Print(Graphics graphics,string text,Rectangle bounds,Color color,Font font) {
            TextRenderer.DrawText(graphics,text,font,bounds,color,TextFormatFlags.NoPrefix|TextFormatFlags.HorizontalCenter|
                TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak|TextFormatFlags.NoPadding);
        }
        protected override void OnPaint(PaintEventArgs eventArgs) {
            base.OnPaint(eventArgs);
            if (page == null) {
                return;
            }

            int horizontalOffset = -FirstVisibleColumn * columnWidth;
            int verticalOffset = AutoScrollPosition.Y - 34;
            DrawAgeBands(eventArgs.Graphics, verticalOffset);
            DrawBuildingRoot(eventArgs.Graphics, horizontalOffset, verticalOffset);

            foreach (var node in page.Nodes) {
                if (IsVisibleColumn(node.X)) {
                    DrawNode(eventArgs.Graphics, node, horizontalOffset, verticalOffset);
                }
            }
        }

        bool IsVisibleColumn(int column) {
            return column >= FirstVisibleColumn && column < FirstVisibleColumn + VisibleColumnCount;
        }

        void DrawAgeBands(Graphics graphics, int verticalOffset) {
            for (int ageIndex = 0; ageIndex < 4; ageIndex++) {
                int top = verticalOffset + 34 + 2 * ageIndex * rowHeight;
                var bandColor = ageIndex % 2 == 0 ? Color.FromArgb(15,26,41) : Color.FromArgb(19,31,48);
                using (var fill = new SolidBrush(bandColor)) {
                    graphics.FillRectangle(fill, 0, top, Width, rowHeight * 2);
                }
                Print(graphics, ageNames[ageIndex] + "\nAge",
                    new Rectangle(0, top, AgeLabelWidth, 2 * rowHeight), Color.LightSteelBlue, labelFont);
            }
        }

        void DrawBuildingRoot(Graphics graphics, int horizontalOffset, int verticalOffset) {
            // The building occupies the first slot in its age. Link the first
            // row of units and research to that root, then draw upgrade chains.
            int rootRow = 2 * page.Age;
            if (rootRow < 0 || page.Nodes.Min(node => node.Y) <= rootRow) {
                return;
            }

            int rootCenter = AgeLabelWidth + VisibleColumnCount * columnWidth / 2;
            int rootTop = verticalOffset + 34 + rootRow * rowHeight + 7;
            int rootWidth = Math.Min(MaximumColumnWidth, columnWidth);
            var rootBounds = new Rectangle(rootCenter - rootWidth / 2, rootTop, rootWidth, rowHeight - 14);
            using (var fill = new SolidBrush(Color.FromArgb(28,55,88))) {
                graphics.FillRectangle(fill, rootBounds);
            }
            using (var pen = new Pen(buildingColor, 1)) {
                graphics.DrawRectangle(pen, rootBounds);
                foreach (var child in page.Nodes.Where(node => node.Y == rootRow + 1)) {
                    if (!IsVisibleColumn(child.X)) {
                        continue;
                    }

                    int childCenter = horizontalOffset + AgeLabelWidth + child.X * columnWidth + columnWidth / 2;
                    graphics.DrawLine(pen, rootCenter, rootBounds.Bottom, rootCenter, rootBounds.Bottom + 7);
                    graphics.DrawLine(pen, rootCenter, rootBounds.Bottom + 7, childCenter, rootBounds.Bottom + 7);
                    graphics.DrawLine(pen, childCenter, rootBounds.Bottom + 7, childCenter, rootBounds.Bottom + 14);
                }
            }
            Print(graphics, (page.Missing ? "× " : "■ ") + page.Title, rootBounds, page.Missing ? unavailableColor : buildingColor, labelFont);
        }

        void DrawNode(Graphics graphics, TreeNodeData node, int horizontalOffset, int verticalOffset) {
            int nodeLeft = horizontalOffset + AgeLabelWidth + columnWidth * node.X + 5;
            int nodeTop = verticalOffset + 34 + node.Y * rowHeight + 7;
            int nodeWidth = columnWidth - 10;
            int nodeHeight = rowHeight - 14;

            Color accent;
            string symbol;
            if (node.Missing) {
                accent = unavailableColor;
                symbol = "×";
            } else if (node.Kind == "Tech") {
                accent = technologyColor;
                symbol = "◆";
            } else if (node.Kind == "Unit") {
                accent = unitColor;
                symbol = "●";
            } else {
                accent = buildingColor;
                symbol = "■";
            }

            if (node.Parent >= 0) {
                int nodeCenter = nodeLeft + nodeWidth / 2;
                using (var pen = new Pen(accent, 2)) {
                    graphics.DrawLine(pen, nodeCenter, verticalOffset + 34 + (node.Parent + 1) * rowHeight - 7, nodeCenter, nodeTop - 2);
                    graphics.DrawLines(pen, new[] { new Point(nodeCenter - 4, nodeTop - 6), new Point(nodeCenter, nodeTop - 2), new Point(nodeCenter + 4, nodeTop - 6) });
                }
            }

            using (var background = new SolidBrush(node.Missing ? Color.FromArgb(55,36,47) : Color.FromArgb(36,53,73))) {
                graphics.FillRectangle(background, nodeLeft, nodeTop, nodeWidth, nodeHeight);
            }
            using (var accentBrush = new SolidBrush(accent)) {
                graphics.FillRectangle(accentBrush, nodeLeft, nodeTop, 3, nodeHeight);
            }
            Print(graphics, symbol, new Rectangle(nodeLeft + 4, nodeTop, 16, nodeHeight), accent, labelFont);
            Print(graphics, node.Name, new Rectangle(nodeLeft + 21, nodeTop, nodeWidth - 24, nodeHeight), node.Missing ? unavailableColor : Color.WhiteSmoke, nodeFont);
        }
    }
}
