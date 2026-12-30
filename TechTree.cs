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
        var p=Page;
        info.Text=p==null?"Choose a civilization above to see its tree.":
            p.Age<0?Civ+"   /   Buildings by age":
            Civ+"   /   "+ages[p.Age]+" Age"+(p.Missing?"   /   Unavailable":
                String.IsNullOrEmpty(p.Requires)?"":"   /   Requires "+p.Requires);
        chart.ShowBranch(p);
    }
    class Diagram : Panel {
        Branch page;
        readonly Font label=new Font("Segoe UI",9,FontStyle.Bold);
        readonly Font small=new Font("Segoe UI",9);
        readonly Color unit=Color.FromArgb(99,228,193),tech=Color.FromArgb(255,201,119),
            missing=Color.FromArgb(248,146,145),building=Color.FromArgb(147,191,255);
        int step,cell;
        public Action Changed;
        public int First,Count,VisibleCount;
        public int Limit {get {return Count-VisibleCount;}}
        public void MoveColumns(int delta) {
            First=Math.Max(0,Math.Min(Limit,First+delta));
            if(Changed!=null)Changed();
            Invalidate();
        }
        const int start=102;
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
            Count=page==null?0:page.Nodes.Max(n=>n.X)+1;
            int space=Math.Max(1,Width-start-SystemInformation.VerticalScrollBarWidth-4);
            VisibleCount=Math.Min(Count,Math.Max(1,space/126));
            cell=Math.Min(194,space/Math.Max(1,VisibleCount));
            step=Math.Max(58,Height/8);
            AutoScrollMinSize=page==null?Size.Empty:new Size(0,step*8);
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
            if(page==null)return;
            var g=e.Graphics;
            int ox=-First*cell,oy=AutoScrollPosition.Y-34;
            for(int i=0;i<4;i++) {
                int top=oy+34+2*i*step;
                using(var fill=new SolidBrush(i%2==0?Color.FromArgb(15,26,41):Color.FromArgb(19,31,48)))
                    g.FillRectangle(fill,0,top,Width,step*2);
                Print(g,ages[i]+"\nAge",new Rectangle(0,top,start,2*step),Color.LightSteelBlue,label);
            }
            // The building occupies the first slot in its age. Link the first
            // row of units and research to that root, then draw upgrade chains.
            int rootRow=2*page.Age;
            if(rootRow>=0 && page.Nodes.Min(n=>n.Y)>rootRow) {
                int center=start+VisibleCount*cell/2;
                int top=oy+34+rootRow*step+7;
                int rootWidth=Math.Min(194,cell);
                var box=new Rectangle(center-rootWidth/2,top,rootWidth,step-14);
                using(var fill=new SolidBrush(Color.FromArgb(28,55,88)))g.FillRectangle(fill,box);
                using(var pen=new Pen(building,1)) {
                    g.DrawRectangle(pen,box);
                    foreach(var child in page.Nodes.Where(n=>n.Y==rootRow+1)) {
                        if(child.X<First || child.X>=First+VisibleCount)continue;
                        int mid=ox+start+child.X*cell+cell/2;
                        g.DrawLine(pen,center,box.Bottom,center,box.Bottom+7);
                        g.DrawLine(pen,center,box.Bottom+7,mid,box.Bottom+7);
                        g.DrawLine(pen,mid,box.Bottom+7,mid,box.Bottom+14);
                    }
                }
                Print(g,(page.Missing?"× ":"■ ")+page.Title,box,page.Missing?missing:building,label);
            }
            foreach(var n in page.Nodes) {
                if(n.X<First || n.X>=First+VisibleCount)continue;
                int x=ox+start+cell*n.X+5,y=oy+34+n.Y*step+7,w=cell-10,h=step-14;
                var accent=n.Missing?missing:n.Kind=="Tech"?tech:n.Kind=="Unit"?unit:building;
                if(n.Parent>=0) {
                    int mid=x+w/2;
                    using(var pen=new Pen(accent,2)) {
                        g.DrawLine(pen,mid,oy+34+(n.Parent+1)*step-7,mid,y-2);
                        g.DrawLines(pen,new[]{new Point(mid-4,y-6),new Point(mid,y-2),new Point(mid+4,y-6)});
                    }
                }
                using(var bg=new SolidBrush(n.Missing?Color.FromArgb(55,36,47):Color.FromArgb(36,53,73)))
                    g.FillRectangle(bg,x,y,w,h);
                using(var bar=new SolidBrush(accent))g.FillRectangle(bar,x,y,3,h);
                Print(g,n.Missing?"×":n.Kind=="Tech"?"◆":n.Kind=="Unit"?"●":"■",new Rectangle(x+4,y,16,h),accent,label);
                Print(g,n.Name,new Rectangle(x+21,y,w-24,h),n.Missing?missing:Color.WhiteSmoke,small);
            }
        }
    }
}
