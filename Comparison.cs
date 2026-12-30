using System;
using System.Drawing;
using System.Windows.Forms;

class Comparison : Panel {
    readonly Catalog catalog;
    Card leftCard, rightCard;
    internal Card LeftCard {get {return leftCard;}}
    internal Card RightCard {get {return rightCard;}}
    bool showUnitLines;
    string localCivilizationName, opponentCivilizationName;
    readonly Font headingFont=new Font("Segoe UI",9,FontStyle.Bold);
    readonly Font bodyFont=new Font("Segoe UI",11);
    readonly Color mint=Color.FromArgb(111,226,192),gold=Color.FromArgb(255,201,119);
    const TextFormatFlags textFlags=TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix|TextFormatFlags.TextBoxControl;
    public Comparison(Catalog catalog) {
        this.catalog = catalog;
        DoubleBuffered=true; AutoScroll=true; TabStop=true;
        BackColor=Color.FromArgb(23,35,51);
        ResizeRedraw=true;
    }
    protected override void Dispose(bool disposing) {
        if(disposing){headingFont.Dispose();bodyFont.Dispose();}
        base.Dispose(disposing);
    }
    public void Display(string localCivilization,string opponentCivilization,bool showDetails) {
        if(localCivilizationName == localCivilization && opponentCivilizationName == opponentCivilization && showDetails==showUnitLines)return;
        localCivilizationName = localCivilization;
        opponentCivilizationName = opponentCivilization;
        showUnitLines = showDetails;
        leftCard = catalog.Find(localCivilization);
        rightCard = catalog.Find(opponentCivilization);
        AutoScrollPosition=Point.Empty;
        Invalidate();
    }
    protected override void OnScroll(ScrollEventArgs eventArgs) {base.OnScroll(eventArgs);Invalidate();}
    protected override void OnMouseWheel(MouseEventArgs eventArgs) {base.OnMouseWheel(eventArgs);Invalidate();}
    int columnWidth,rowTop;
    void TextLine(Graphics graphics,string text,int leftPixels,int heightPixels,Font font,Color color) {
        TextRenderer.DrawText(graphics,text,font,new Rectangle(leftPixels,rowTop+AutoScrollPosition.Y,columnWidth-30,heightPixels),color,textFlags);
    }
    int HeightOf(string text) {
        return TextRenderer.MeasureText(text,bodyFont,new Size(columnWidth-30,10000),textFlags).Height+4;
    }
    void Row(Graphics graphics,string title,Func<Card,string> selectCardText) {
        string leftText = leftCard == null ? "—" : selectCardText(leftCard);
        string rightText = rightCard == null ? "—" : selectCardText(rightCard);
        int rowHeight=Math.Max(HeightOf(leftText),HeightOf(rightText));
        if(title!="") {
            TextLine(graphics,title,14,21,headingFont,mint);
            TextLine(graphics,title,columnWidth+14,21,headingFont,gold);
            rowTop+=21;
        }
        TextLine(graphics,leftText,14,rowHeight,bodyFont,Color.WhiteSmoke);
        TextLine(graphics,rightText,columnWidth+14,rowHeight,bodyFont,Color.WhiteSmoke);
        rowTop+=rowHeight+10;
    }
    protected override void OnPaint(PaintEventArgs eventArgs) {
        base.OnPaint(eventArgs);
        var graphics=eventArgs.Graphics;
        columnWidth=(Width-SystemInformation.VerticalScrollBarWidth)/2;
        if(columnWidth<60)return;
        rowTop=13;
        using(var pen=new Pen(Color.FromArgb(53,70,90)))graphics.DrawLine(pen,columnWidth,0,columnWidth,Height);
        if(leftCard == null && rightCard == null) {
            TextLine(graphics,"Select your civilization above.",14,74,bodyFont,mint);
            TextLine(graphics,"Choose an opponent or wait for a match.",columnWidth+14,74,bodyFont,gold);
            rowTop+=85;
        } else if (!showUnitLines) {
            DrawOverview(graphics);
        } else {
            DrawUnitLines(graphics);
        }
        if(AutoScrollMinSize.Height!=rowTop) AutoScrollMinSize=new Size(0,rowTop);
    }

    void DrawOverview(Graphics graphics) {
        Row(graphics,"CIVILIZATION BONUSES",card=>card.Bonuses);
        Row(graphics,"TEAM BONUS",card=>card.Team);
        Row(graphics,"UNIQUE UNITS",card=>card.Units);
        Row(graphics,"MISSING BLACKSMITH UPGRADES",card=>card.Smith);
        Row(graphics,"MISSING UNIT UPGRADES",card=>card.Gaps);
        Row(graphics,"UNAVAILABLE LINES",card=>card.Absent);
        Row(graphics,"UNIQUE TECHNOLOGIES",card=>card.Unique);
        Row(graphics,"OTHER MISSING TECHNOLOGIES",card=>card.Other);
    }

    void DrawUnitLines(Graphics graphics) {
        Row(graphics,"HIGHEST UNIT BY LINE",card=>"Regional alternatives shown where available");
        for(int lineIndex=0;lineIndex<catalog.Lines.Length;lineIndex++) {
            Row(graphics,"",card=>catalog.Lines[lineIndex]+"   /   "+card.Caps[lineIndex]);
        }
        Row(graphics,"SELECTED REGIONAL UNITS",card=>card.Regional);
        string[] blacksmithLabels={"Melee attack","Ranged attack","Infantry armor","Cavalry armor","Archer armor"};
        for(int blacksmithIndex=0;blacksmithIndex<blacksmithLabels.Length;blacksmithIndex++) {
            Row(graphics,blacksmithIndex==0?"MISSING BLACKSMITH UPGRADES":"",card=>blacksmithLabels[blacksmithIndex]+"   /   "+card.Armor[blacksmithIndex]);
        }
        Row(graphics,"OTHER MISSING TECHNOLOGIES",card=>card.Other);
    }
}
