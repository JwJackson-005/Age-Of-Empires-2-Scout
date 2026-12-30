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
    static extern IntPtr SendMessage(IntPtr windowHandle,int message,IntPtr wParam,IntPtr lParam);
    protected override CreateParams CreateParams {
        get {
            var parameters = base.CreateParams;
            // Let Windows restore and minimize a borderless window from its taskbar button.
            parameters.Style |= WindowStyleMinimizeBox;
            return parameters;
        }
    }
    void DragTitle(object sender,MouseEventArgs eventArgs) {
        if (eventArgs.Button != MouseButtons.Left || Environment.OSVersion.Platform != PlatformID.Win32NT) {
            return;
        }

        ReleaseCapture();
        var cursorPosition = Cursor.Position;
        // Delegate dragging (including across monitors) to the Windows caption handler.
        // The Windows message packs screen X and Y into the low and high words.
        int packedPosition = (cursorPosition.X & 65535) | (cursorPosition.Y << 16);
        SendMessage(Handle, NonClientLeftButtonDown, (IntPtr)CaptionHitTest, (IntPtr)packedPosition);
    }
    static Icon Crest(int sizePixels) {
        using(var stream=typeof(Scout).Assembly.GetManifestResourceStream("Scout.ico"))
            return new Icon(stream,sizePixels,sizePixels);
    }
    readonly ToolTip toolTips=new ToolTip();
    internal Button minimizeButton,closeToTrayButton;
    void BuildTitle() {
        Icon=Crest(32);
        var titleBar=new Panel {Bounds=new Rectangle(0,0,ClientSize.Width,46),
            BackColor=Color.FromArgb(34,51,71)};
        Controls.Add(titleBar);
        titleBar.MouseDown+=DragTitle;
        titleBar.Paint+=(sender,eventArgs)=>{
            eventArgs.Graphics.DrawIcon(Icon,new Rectangle(12,7,32,32));
            using(var titleFont=new Font("Segoe UI",13,FontStyle.Bold))
                TextRenderer.DrawText(eventArgs.Graphics,"Scout",titleFont,new Rectangle(51,0,70,45),Color.White,
                    TextFormatFlags.VerticalCenter|TextFormatFlags.Left);
            TextRenderer.DrawText(eventArgs.Graphics,"AGE OF EMPIRES II",Font,new Rectangle(132,0,157,45),mint,
                TextFormatFlags.VerticalCenter|TextFormatFlags.Left);
            using(var divider=new Pen(Color.FromArgb(68,90,113))) {
                eventArgs.Graphics.DrawLine(divider,123,14,123,31);
                eventArgs.Graphics.DrawLine(divider,809,11,809,34);
                eventArgs.Graphics.DrawLine(divider,0,45,titleBar.Width,45);
            }
        };
        matchSummaryLabel=TextAt("",296,6,296,32,10,muted);
        matchSummaryLabel.BackColor=titleBar.BackColor;
        matchSummaryLabel.MouseDown+=DragTitle;
        matchSummaryLabel.Parent=titleBar;
        exampleButton=ButtonAt("Example",602,7,92,Preview);
        var liveButton=ButtonAt("Use live",702,7,92,Resume);
        foreach(var button in new[]{exampleButton,liveButton}) {
            button.Parent=titleBar;
            button.BackColor=Color.FromArgb(47,68,90);
            button.FlatAppearance.MouseOverBackColor=Color.FromArgb(64,89,115);
        }
        exampleButton.Paint+=(sender,eventArgs)=>{
            if(exampleButton.Enabled)return;
            eventArgs.Graphics.Clear(titleBar.BackColor);
            TextRenderer.DrawText(eventArgs.Graphics,exampleButton.Text,exampleButton.Font,exampleButton.ClientRectangle,
                Color.FromArgb(152,172,195),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        };
        minimizeButton=CaptionButton(titleBar,false,817,"Minimize",()=>WindowState=FormWindowState.Minimized);
        closeToTrayButton=CaptionButton(titleBar,true,867,"Close to tray",Close);
    }
    Button CaptionButton(Panel titleBar,bool isCloseButton,int leftPixels,string accessibleName,Action action) {
        var captionButton=ButtonAt("",leftPixels,7,46,action);
        captionButton.Parent=titleBar;
        captionButton.AccessibleName=accessibleName;
        toolTips.SetToolTip(captionButton,accessibleName);
        captionButton.BackColor=titleBar.BackColor;
        captionButton.FlatAppearance.MouseOverBackColor=isCloseButton?Color.FromArgb(194,60,72):Color.FromArgb(60,84,110);
        captionButton.FlatAppearance.MouseDownBackColor=isCloseButton?Color.FromArgb(156,42,54):ink;
        captionButton.Paint+=(sender,eventArgs)=>{
            var graphics=eventArgs.Graphics;
            graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using(var pen=new Pen(Color.WhiteSmoke,1.6f)) {
                if(isCloseButton) {
                    graphics.DrawLine(pen,18,11,28,21);
                    graphics.DrawLine(pen,18,21,28,11);
                } else graphics.DrawLine(pen,17,16,29,16);
            }
        };
        return captionButton;
    }
    protected override void Dispose(bool disposing) {
        if(disposing) {
            pollTimer.Dispose();
            toolTips.Dispose();
            var smallIcon=trayIcon.Icon;
            trayIcon.Dispose();
            if(smallIcon!=null)smallIcon.Dispose();
        }
        base.Dispose(disposing);
    }
}
