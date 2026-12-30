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
    internal string Civ {get;private set;}
    internal Branch Page {get {return buildings.SelectedItem as Branch;}}
    internal void SelectPage(int i) {buildings.SelectedIndex=i;}
    public TechTree() {
        BackColor=Color.FromArgb(23,35,51);
        buildings.SetBounds(12,10,210,30);
        buildings.DropDownStyle=ComboBoxStyle.DropDownList;
        buildings.DisplayMember="Title";
        buildings.MaxDropDownItems=18;
        buildings.SelectedIndexChanged+=(s,e)=>RenderPage();
        info.SetBounds(234,5,484,34);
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
        Resize+=(s,e)=>chart.SetBounds(0,45,Width,Math.Max(0,Height-45));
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
            page=value;
            AutoScrollPosition=Point.Empty;
            LayoutGrid();
            Invalidate();
        }
        void LayoutGrid() {
            int count=page==null?1:page.Nodes.Max(n=>n.X)+1;
            cell=Math.Max(126,Math.Min(194,(Width-start-20)/count));
            step=Math.Max(58,(Height-54)/8);
            AutoScrollMinSize=page==null?Size.Empty:new Size(start+count*cell,34+step*8);
        }
        protected override void OnScroll(ScrollEventArgs e){base.OnScroll(e);Invalidate();}
        protected override void OnMouseWheel(MouseEventArgs e){base.OnMouseWheel(e);Invalidate();}
        void Print(Graphics g,string text,Rectangle r,Color color,Font font) {
            TextRenderer.DrawText(g,text,font,r,color,TextFormatFlags.NoPrefix|TextFormatFlags.HorizontalCenter|
                TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak|TextFormatFlags.NoPadding);
        }
        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            if(page==null)return;
            var g=e.Graphics;
            int ox=AutoScrollPosition.X,oy=AutoScrollPosition.Y;
            int wide=Math.Max(Width,AutoScrollMinSize.Width);
            Print(g,"●  Unit",new Rectangle(ox+8,oy,88,30),unit,label);
            Print(g,"◆  Technology",new Rectangle(ox+98,oy,126,30),tech,label);
            Print(g,"■  Building",new Rectangle(ox+228,oy,108,30),building,label);
            Print(g,"×  Unavailable",new Rectangle(ox+340,oy,135,30),missing,label);
            if(wide>ClientSize.Width)Print(g,"Scroll right for more  →",new Rectangle(ox+610,oy,240,30),Color.WhiteSmoke,small);
            for(int i=0;i<4;i++) {
                int top=oy+34+2*i*step;
                using(var fill=new SolidBrush(i%2==0?Color.FromArgb(15,26,41):Color.FromArgb(19,31,48)))
                    g.FillRectangle(fill,ox,top,wide,step*2);
                Print(g,ages[i]+"\nAge",new Rectangle(ox,top,start,2*step),Color.LightSteelBlue,label);
            }
            // The building occupies the first slot in its age. Link the first
            // row of units and research to that root, then draw upgrade chains.
            int rootRow=2*page.Age;
            if(rootRow>=0 && page.Nodes.Min(n=>n.Y)>rootRow) {
                int center=ox+start+(page.Nodes.Max(n=>n.X)+1)*cell/2;
                int top=oy+34+rootRow*step+7;
                int rootWidth=Math.Min(194,cell);
                var box=new Rectangle(center-rootWidth/2,top,rootWidth,step-14);
                using(var fill=new SolidBrush(Color.FromArgb(28,55,88)))g.FillRectangle(fill,box);
                using(var pen=new Pen(building,1)) {
                    g.DrawRectangle(pen,box);
                    foreach(var child in page.Nodes.Where(n=>n.Y==rootRow+1)) {
                        int mid=ox+start+child.X*cell+cell/2;
                        g.DrawLine(pen,center,box.Bottom,center,box.Bottom+7);
                        g.DrawLine(pen,center,box.Bottom+7,mid,box.Bottom+7);
                        g.DrawLine(pen,mid,box.Bottom+7,mid,box.Bottom+14);
                    }
                }
                Print(g,(page.Missing?"× ":"■ ")+page.Title,box,page.Missing?missing:building,label);
            }
            foreach(var n in page.Nodes) {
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
