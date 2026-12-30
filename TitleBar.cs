using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;

partial class Scout {
    const int WindowStyleMinimizeBox = 0x20000;
    const int NonClientLeftButtonDown = 0xA1;
    const int CaptionHitTest = 2;

    [DllImport("user32.dll")]
    static extern bool ReleaseCapture();
    [DllImport("user32.dll", CharSet=CharSet.Auto)]
    static extern IntPtr SendMessage(IntPtr hwnd,int message,IntPtr wParam,IntPtr lParam);
    protected override CreateParams CreateParams {
        get {
            var parameters = base.CreateParams;
            // Let Windows restore and minimize a borderless window from its taskbar button.
            parameters.Style |= WindowStyleMinimizeBox;
            return parameters;
        }
    }
    void DragTitle(object sender,MouseEventArgs e) {
        if (e.Button != MouseButtons.Left || Environment.OSVersion.Platform != PlatformID.Win32NT) {
            return;
        }

        ReleaseCapture();
        var cursorPosition = Cursor.Position;
        // Delegate dragging (including across monitors) to the Windows caption handler.
        // The Windows message packs screen X and Y into the low and high words.
        int packedPosition = (cursorPosition.X & 65535) | (cursorPosition.Y << 16);
        SendMessage(Handle, NonClientLeftButtonDown, (IntPtr)CaptionHitTest, (IntPtr)packedPosition);
    }
    static Icon Crest(int size) {
        using(var stream=typeof(Scout).Assembly.GetManifestResourceStream("Scout.ico"))
            return new Icon(stream,size,size);
    }
    readonly ToolTip hints=new ToolTip();
    internal Button minimize,closeToTray;
    void BuildTitle() {
        Icon=Crest(32);
        var bar=new Panel {Bounds=new Rectangle(0,0,ClientSize.Width,46),
            BackColor=Color.FromArgb(34,51,71)};
        Controls.Add(bar);
        bar.MouseDown+=DragTitle;
        bar.Paint+=(s,e)=>{
            e.Graphics.DrawIcon(Icon,new Rectangle(12,7,32,32));
            using(var title=new Font("Segoe UI",13,FontStyle.Bold))
                TextRenderer.DrawText(e.Graphics,"Scout",title,new Rectangle(51,0,70,45),Color.White,
                    TextFormatFlags.VerticalCenter|TextFormatFlags.Left);
            TextRenderer.DrawText(e.Graphics,"AGE OF EMPIRES II",Font,new Rectangle(132,0,157,45),mint,
                TextFormatFlags.VerticalCenter|TextFormatFlags.Left);
            using(var divider=new Pen(Color.FromArgb(68,90,113))) {
                e.Graphics.DrawLine(divider,123,14,123,31);
                e.Graphics.DrawLine(divider,809,11,809,34);
                e.Graphics.DrawLine(divider,0,45,bar.Width,45);
            }
        };
        map=TextAt("",296,6,296,32,10,muted);
        map.BackColor=bar.BackColor;
        map.MouseDown+=DragTitle;
        map.Parent=bar;
        example=ButtonAt("Example",602,7,92,Preview);
        var live=ButtonAt("Use live",702,7,92,Resume);
        foreach(var b in new[]{example,live}) {
            b.Parent=bar;
            b.BackColor=Color.FromArgb(47,68,90);
            b.FlatAppearance.MouseOverBackColor=Color.FromArgb(64,89,115);
        }
        example.Paint+=(s,e)=>{
            if(example.Enabled)return;
            e.Graphics.Clear(bar.BackColor);
            TextRenderer.DrawText(e.Graphics,example.Text,example.Font,example.ClientRectangle,
                Color.FromArgb(152,172,195),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        };
        minimize=CaptionButton(bar,false,817,"Minimize",()=>WindowState=FormWindowState.Minimized);
        closeToTray=CaptionButton(bar,true,867,"Close to tray",Close);
    }
    Button CaptionButton(Panel bar,bool close,int x,string name,Action action) {
        var b=ButtonAt("",x,7,46,action);
        b.Parent=bar;
        b.AccessibleName=name;
        hints.SetToolTip(b,name);
        b.BackColor=bar.BackColor;
        b.FlatAppearance.MouseOverBackColor=close?Color.FromArgb(194,60,72):Color.FromArgb(60,84,110);
        b.FlatAppearance.MouseDownBackColor=close?Color.FromArgb(156,42,54):ink;
        b.Paint+=(s,e)=>{
            var g=e.Graphics;
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using(var pen=new Pen(Color.WhiteSmoke,1.6f)) {
                if(close) {
                    g.DrawLine(pen,18,11,28,21);
                    g.DrawLine(pen,18,21,28,11);
                } else g.DrawLine(pen,17,16,29,16);
            }
        };
        return b;
    }
    protected override void Dispose(bool disposing) {
        if(disposing) {
            clock.Dispose();
            hints.Dispose();
            var smallIcon=tray.Icon;
            tray.Dispose();
            if(smallIcon!=null)smallIcon.Dispose();
        }
        base.Dispose(disposing);
    }
}
