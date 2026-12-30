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
    static readonly Dictionary<string,Branch[]> trees=Branch.Load();
    static readonly string[] ages={"Dark","Feudal","Castle","Imperial"};
    readonly ComboBox buildings=new ComboBox();
    readonly Label info=new Label();
    readonly Button web=new Button();
    readonly Diagram chart=new Diagram();
    internal readonly Button previous=new Button(),next=new Button(),back=new Button(),forward=new Button();
    readonly Label range=new Label();
    internal int FirstColumn {get {return chart.First;}}
    void Nav(Button button,string title,int x,int y,int width,Action action) {
        button.SetBounds(x,y,width,30);
        button.Text=title;
        button.FlatStyle=FlatStyle.Flat;
        button.FlatAppearance.BorderSize=0;
        button.BackColor=Color.FromArgb(42,63,84);
        button.ForeColor=Color.White;
        button.Click+=(sender,args)=>action();
        Controls.Add(button);
    }
    void UpdateNavigation() {
        previous.Enabled=buildings.SelectedIndex>0;
        next.Enabled=buildings.SelectedIndex>=0 && buildings.SelectedIndex+1<buildings.Items.Count;
        back.Visible=forward.Visible=range.Visible=chart.Limit>0;
        back.Enabled=chart.First>0;
        forward.Enabled=chart.First<chart.Limit;
        range.Text=String.Format("Columns {0}–{1} of {2}",chart.First+1,chart.First+chart.VisibleCount,chart.Count);
    }
    internal string Civ {get;private set;}
    internal Branch Page {get {return buildings.SelectedItem as Branch;}}
    internal void SelectPage(int i) {buildings.SelectedIndex=i;}
    public TechTree() {
        BackColor=Color.FromArgb(23,35,51);
        Nav(previous,"‹  Prev",10,6,72,()=>buildings.SelectedIndex--);
        buildings.SetBounds(90,9,185,30);
        Nav(next,"Next  ›",283,6,72,()=>buildings.SelectedIndex++);
        Nav(back,"← Left",555,42,76,()=>chart.MoveColumns(-1));
        Nav(forward,"Right →",814,42,76,()=>chart.MoveColumns(1));
        range.SetBounds(632,42,181,30);
        range.TextAlign=ContentAlignment.MiddleCenter;
        range.ForeColor=Color.WhiteSmoke;
        Controls.Add(range);
        chart.Changed=UpdateNavigation;
        string[] keys={"●  Unit","◆  Technology","■  Building","×  Unavailable"};
        Color[] colors={Color.FromArgb(99,228,193),Color.FromArgb(255,201,119),Color.FromArgb(147,191,255),Color.FromArgb(248,146,145)};
        for(int i=0;i<4;i++) {
            var legend=new Label {Text=keys[i],ForeColor=colors[i],TextAlign=ContentAlignment.MiddleCenter};
            legend.SetBounds(4+i*131,42,131,30);
            Controls.Add(legend);
        }
        buildings.DropDownStyle=ComboBoxStyle.DropDownList;
        buildings.DisplayMember="Title";
        buildings.MaxDropDownItems=18;
        buildings.SelectedIndexChanged+=(s,e)=>RenderPage();
        info.SetBounds(365,1,348,40);
        info.TextAlign=ContentAlignment.MiddleLeft;
        info.ForeColor=Color.WhiteSmoke;
        web.SetBounds(720,6,170,32);
        web.FlatStyle=FlatStyle.Flat;
        web.FlatAppearance.BorderSize=0;
        web.BackColor=Color.FromArgb(36,52,71);
        web.ForeColor=Color.White;
        web.Text="Open full tree online";
        web.Click+=(s,e)=>{
            if(Civ==null)return;
            string url="https://aoe2techtree.net/?lng=en#"+Uri.EscapeDataString(Civ);
            try {Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
            catch(System.ComponentModel.Win32Exception){MessageBox.Show(url,"Open in your browser");}
        };
        Controls.AddRange(new Control[]{buildings,info,web,chart});
        Resize+=(s,e)=>chart.SetBounds(0,78,Width,Math.Max(0,Height-78));
    }
    public void SetCiv(string name) {
        if(name==Civ && buildings.Items.Count>0)return;
        var old=Page==null?null:Page.Title;
        Civ=name;
        buildings.Items.Clear();
        web.Enabled=buildings.Enabled=name!=null;
        if(name!=null) {
            buildings.Items.AddRange(trees[name]);
            buildings.SelectedIndex=Math.Max(0,Array.FindIndex(trees[name],p=>p.Title==old));
        }
        RenderPage();
    }
    void RenderPage() {
        var page = Page;
        if (page == null) {
            info.Text = "Choose a civilization above to see its tree.";
        } else if (page.Age < 0) {
            info.Text = Civ + "   /   Buildings by age";
        } else {
            string description = Civ + "   /   " + ages[page.Age] + " Age";
            if (page.Missing) {
                description += "   /   Unavailable";
            } else if (!String.IsNullOrEmpty(page.Requires)) {
                description += "   /   Requires " + page.Requires;
            }
            info.Text = description;
        }

        chart.ShowBranch(page);
    }
    class Diagram : Panel {
        Branch page;
        readonly Font label=new Font("Segoe UI",9,FontStyle.Bold);
        readonly Font small=new Font("Segoe UI",9);
        readonly Color unit=Color.FromArgb(99,228,193),tech=Color.FromArgb(255,201,119),
            missing=Color.FromArgb(248,146,145),building=Color.FromArgb(147,191,255);
        const int AgeLabelWidth = 102;
        const int MinimumColumnWidth = 126;
        const int MaximumColumnWidth = 194;
        const int MinimumRowHeight = 58;
        const int RowsPerTree = 8;
        int rowHeight, columnWidth;
        public Action Changed;
        public int First,Count,VisibleCount;
        public int Limit {get {return Count-VisibleCount;}}
        public void MoveColumns(int delta) {
            First=Math.Max(0,Math.Min(Limit,First+delta));
            if(Changed!=null)Changed();
            Invalidate();
        }
        public Diagram() {
            DoubleBuffered=true;AutoScroll=true;TabStop=true;ResizeRedraw=true;
            Resize+=(s,e)=>LayoutGrid();
        }
        protected override void Dispose(bool disposing) {
            if(disposing){label.Dispose();small.Dispose();}
            base.Dispose(disposing);
        }
        public void ShowBranch(Branch value) {
            page=value; First=0;
            AutoScrollPosition=Point.Empty;
            LayoutGrid();
            Invalidate();
        }
        void LayoutGrid() {
            Count = page == null ? 0 : page.Nodes.Max(node => node.X) + 1;
            int availableWidth = Math.Max(1, Width - AgeLabelWidth - SystemInformation.VerticalScrollBarWidth - 4);
            VisibleCount = Math.Min(Count, Math.Max(1, availableWidth / MinimumColumnWidth));
            columnWidth = Math.Min(MaximumColumnWidth, availableWidth / Math.Max(1, VisibleCount));
            rowHeight = Math.Max(MinimumRowHeight, Height / RowsPerTree);
            AutoScrollMinSize = page == null ? Size.Empty : new Size(0, rowHeight * RowsPerTree);
            MoveColumns(0);
        }
        protected override void OnScroll(ScrollEventArgs e){base.OnScroll(e);Invalidate();}
        protected override void OnMouseWheel(MouseEventArgs e){
            if(Limit>0 && ((ModifierKeys & Keys.Shift)!=0 || !VerticalScroll.Visible)) {
                MoveColumns(-Math.Sign(e.Delta));
                var handled=e as HandledMouseEventArgs;
                if(handled!=null)handled.Handled=true;
            } else {base.OnMouseWheel(e);Invalidate();}
        }
        void Print(Graphics g,string text,Rectangle r,Color color,Font font) {
            TextRenderer.DrawText(g,text,font,r,color,TextFormatFlags.NoPrefix|TextFormatFlags.HorizontalCenter|
                TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak|TextFormatFlags.NoPadding);
        }
        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            if (page == null) {
                return;
            }

            int horizontalOffset = -First * columnWidth;
            int verticalOffset = AutoScrollPosition.Y - 34;
            DrawAgeBands(e.Graphics, verticalOffset);
            DrawBuildingRoot(e.Graphics, horizontalOffset, verticalOffset);

            foreach (var node in page.Nodes) {
                if (IsVisibleColumn(node.X)) {
                    DrawNode(e.Graphics, node, horizontalOffset, verticalOffset);
                }
            }
        }

        bool IsVisibleColumn(int column) {
            return column >= First && column < First + VisibleCount;
        }

        void DrawAgeBands(Graphics graphics, int verticalOffset) {
            for (int ageIndex = 0; ageIndex < 4; ageIndex++) {
                int top = verticalOffset + 34 + 2 * ageIndex * rowHeight;
                var bandColor = ageIndex % 2 == 0 ? Color.FromArgb(15,26,41) : Color.FromArgb(19,31,48);
                using (var fill = new SolidBrush(bandColor)) {
                    graphics.FillRectangle(fill, 0, top, Width, rowHeight * 2);
                }
                Print(graphics, ages[ageIndex] + "\nAge",
                    new Rectangle(0, top, AgeLabelWidth, 2 * rowHeight), Color.LightSteelBlue, label);
            }
        }

        void DrawBuildingRoot(Graphics graphics, int horizontalOffset, int verticalOffset) {
            // The building occupies the first slot in its age. Link the first
            // row of units and research to that root, then draw upgrade chains.
            int rootRow = 2 * page.Age;
            if (rootRow < 0 || page.Nodes.Min(node => node.Y) <= rootRow) {
                return;
            }

            int center = AgeLabelWidth + VisibleCount * columnWidth / 2;
            int top = verticalOffset + 34 + rootRow * rowHeight + 7;
            int rootWidth = Math.Min(MaximumColumnWidth, columnWidth);
            var box = new Rectangle(center - rootWidth / 2, top, rootWidth, rowHeight - 14);
            using (var fill = new SolidBrush(Color.FromArgb(28,55,88))) {
                graphics.FillRectangle(fill, box);
            }
            using (var pen = new Pen(building, 1)) {
                graphics.DrawRectangle(pen, box);
                foreach (var child in page.Nodes.Where(node => node.Y == rootRow + 1)) {
                    if (!IsVisibleColumn(child.X)) {
                        continue;
                    }

                    int childCenter = horizontalOffset + AgeLabelWidth + child.X * columnWidth + columnWidth / 2;
                    graphics.DrawLine(pen, center, box.Bottom, center, box.Bottom + 7);
                    graphics.DrawLine(pen, center, box.Bottom + 7, childCenter, box.Bottom + 7);
                    graphics.DrawLine(pen, childCenter, box.Bottom + 7, childCenter, box.Bottom + 14);
                }
            }
            Print(graphics, (page.Missing ? "× " : "■ ") + page.Title, box, page.Missing ? missing : building, label);
        }

        void DrawNode(Graphics graphics, TreeNodeData node, int horizontalOffset, int verticalOffset) {
            int x = horizontalOffset + AgeLabelWidth + columnWidth * node.X + 5;
            int y = verticalOffset + 34 + node.Y * rowHeight + 7;
            int width = columnWidth - 10;
            int height = rowHeight - 14;

            Color accent;
            string symbol;
            if (node.Missing) {
                accent = missing;
                symbol = "×";
            } else if (node.Kind == "Tech") {
                accent = tech;
                symbol = "◆";
            } else if (node.Kind == "Unit") {
                accent = unit;
                symbol = "●";
            } else {
                accent = building;
                symbol = "■";
            }

            if (node.Parent >= 0) {
                int center = x + width / 2;
                using (var pen = new Pen(accent, 2)) {
                    graphics.DrawLine(pen, center, verticalOffset + 34 + (node.Parent + 1) * rowHeight - 7, center, y - 2);
                    graphics.DrawLines(pen, new[] { new Point(center - 4, y - 6), new Point(center, y - 2), new Point(center + 4, y - 6) });
                }
            }

            using (var background = new SolidBrush(node.Missing ? Color.FromArgb(55,36,47) : Color.FromArgb(36,53,73))) {
                graphics.FillRectangle(background, x, y, width, height);
            }
            using (var bar = new SolidBrush(accent)) {
                graphics.FillRectangle(bar, x, y, 3, height);
            }
            Print(graphics, symbol, new Rectangle(x + 4, y, 16, height), accent, label);
            Print(graphics, node.Name, new Rectangle(x + 21, y, width - 24, height), node.Missing ? missing : Color.WhiteSmoke, small);
        }
    }
}
