using System;
using System.Drawing;
using System.Windows.Forms;

class Comparison : Panel {
    readonly Catalog catalog;
    Card leftCard, rightCard;
    internal Card LeftCard {get {return leftCard;}}
    internal Card RightCard {get {return rightCard;}}
    bool details;
    string firstCivilization, secondCivilization;
    readonly Font heading=new Font("Segoe UI",9,FontStyle.Bold);
    readonly Font body=new Font("Segoe UI",11);
    readonly Color mint=Color.FromArgb(111,226,192),gold=Color.FromArgb(255,201,119);
    const TextFormatFlags flags=TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix|TextFormatFlags.TextBoxControl;
    public Comparison(Catalog catalog) {
        this.catalog = catalog;
        DoubleBuffered=true; AutoScroll=true; TabStop=true;
        BackColor=Color.FromArgb(23,35,51);
        ResizeRedraw=true;
    }
    protected override void Dispose(bool disposing) {
        if(disposing){heading.Dispose();body.Dispose();}
        base.Dispose(disposing);
    }
    public void Display(string x,string y,bool full) {
        if(firstCivilization == x && secondCivilization == y && full==details)return;
        firstCivilization = x;
        secondCivilization = y;
        details = full;
        leftCard = catalog.Find(x);
        rightCard = catalog.Find(y);
        AutoScrollPosition=Point.Empty;
        Invalidate();
    }
    protected override void OnScroll(ScrollEventArgs e) {base.OnScroll(e);Invalidate();}
    protected override void OnMouseWheel(MouseEventArgs e) {base.OnMouseWheel(e);Invalidate();}
    int width,y;
    void TextLine(Graphics g,string text,int x,int h,Font f,Color color) {
        TextRenderer.DrawText(g,text,f,new Rectangle(x,y+AutoScrollPosition.Y,width-30,h),color,flags);
    }
    int HeightOf(string text) {
        return TextRenderer.MeasureText(text,body,new Size(width-30,10000),flags).Height+4;
    }
    void Row(Graphics g,string title,Func<Card,string> get) {
        string leftText = leftCard == null ? "—" : get(leftCard);
        string rightText = rightCard == null ? "—" : get(rightCard);
        int h=Math.Max(HeightOf(leftText),HeightOf(rightText));
        if(title!="") {
            TextLine(g,title,14,21,heading,mint);
            TextLine(g,title,width+14,21,heading,gold);
            y+=21;
        }
        TextLine(g,leftText,14,h,body,Color.WhiteSmoke);
        TextLine(g,rightText,width+14,h,body,Color.WhiteSmoke);
        y+=h+10;
    }
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        var g=e.Graphics;
        width=(Width-SystemInformation.VerticalScrollBarWidth)/2;
        if(width<60)return;
        y=13;
        using(var pen=new Pen(Color.FromArgb(53,70,90)))g.DrawLine(pen,width,0,width,Height);
        if(leftCard == null && rightCard == null) {
            TextLine(g,"Select your civilization above.",14,74,body,mint);
            TextLine(g,"Choose an opponent or wait for a match.",width+14,74,body,gold);
            y+=85;
        } else if (!details) {
            DrawOverview(g);
        } else {
            DrawUnitLines(g);
        }
        if(AutoScrollMinSize.Height!=y) AutoScrollMinSize=new Size(0,y);
    }

    void DrawOverview(Graphics g) {
        Row(g,"CIVILIZATION BONUSES",c=>c.Bonuses);
        Row(g,"TEAM BONUS",c=>c.Team);
        Row(g,"UNIQUE UNITS",c=>c.Units);
        Row(g,"MISSING BLACKSMITH UPGRADES",c=>c.Smith);
        Row(g,"MISSING UNIT UPGRADES",c=>c.Gaps);
        Row(g,"UNAVAILABLE LINES",c=>c.Absent);
        Row(g,"UNIQUE TECHNOLOGIES",c=>c.Unique);
        Row(g,"OTHER MISSING TECHNOLOGIES",c=>c.Other);
    }

    void DrawUnitLines(Graphics g) {
        Row(g,"HIGHEST UNIT BY LINE",c=>"Regional alternatives shown where available");
        for(int i=0;i<catalog.Lines.Length;i++) {
            Row(g,"",c=>catalog.Lines[i]+"   /   "+c.Caps[i]);
        }
        Row(g,"SELECTED REGIONAL UNITS",c=>c.Regional);
        string[] labels={"Melee attack","Ranged attack","Infantry armor","Cavalry armor","Archer armor"};
        for(int i=0;i<labels.Length;i++) {
            Row(g,i==0?"MISSING BLACKSMITH UPGRADES":"",c=>labels[i]+"   /   "+c.Armor[i]);
        }
        Row(g,"OTHER MISSING TECHNOLOGIES",c=>c.Other);
    }
}
