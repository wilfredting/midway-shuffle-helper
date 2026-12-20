using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ShuffleMemory {
internal sealed class Dashboard : Form {
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    const int ShortcutId = 11;
    const int W = 494, H = 414;
    readonly Tracker tracker;
    readonly Button toggle = new Button();
    static readonly Color Paper = Color.FromArgb(243, 246, 253);
    static readonly Color Soft = Color.FromArgb(171, 188, 209);
    static readonly Color Mint = Color.FromArgb(97, 232, 186);
    static readonly Color Slate = Color.FromArgb(30, 42, 62);
    string heading = "Waiting for Dota 2", detail = "Open Dota 2 in borderless or windowed mode.";
    string shortcut;

    readonly bool preview;
    protected override bool ShowWithoutActivation { get { return preview; } }
    internal Dashboard(bool preview = false) {
        this.preview = preview;
        Text = "Shuffle Memory  ·  Midway of Madness";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor = Color.FromArgb(14, 21, 34);
        ForeColor = Paper;
        DoubleBuffered = true;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        tracker = new Tracker(Status);
        toggle.FlatStyle = FlatStyle.Flat;
        toggle.FlatAppearance.BorderSize = 0;
        toggle.Cursor = Cursors.Hand;
        toggle.Click += (s, e) => Toggle();
        Controls.Add(toggle);
        UpdateButton();
        using (var g = CreateGraphics()) SetScale(g.DpiX);
    }

    void SetScale(float dpi) {
        float s = dpi / 96f;
        ClientSize = new Size((int)(W*s), (int)(H*s));
        toggle.Bounds = new Rectangle((int)(24*s), (int)(342*s), (int)(172*s), (int)(44*s));
        toggle.Font = new Font("Segoe UI", 14*s, FontStyle.Bold, GraphicsUnit.Pixel);
    }

    protected override void OnShown(EventArgs e) {
        base.OnShown(e);
        if (RegisterHotKey(Handle, ShortcutId, 0x4003, (uint)Keys.F11)) shortcut = "Ctrl + Alt + F11";
        else if (RegisterHotKey(Handle, ShortcutId, 0x4006, (uint)Keys.F11)) shortcut = "Ctrl + Shift + F11";
        if (!preview) tracker.Start();
        Invalidate();
    }
    protected override void OnFormClosed(FormClosedEventArgs e) {
        if (shortcut != null) UnregisterHotKey(Handle, ShortcutId);
        base.OnFormClosed(e);
    }
    protected override void Dispose(bool disposing) {
        if (disposing && tracker != null) tracker.Dispose();
        base.Dispose(disposing);
    }
    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x312 && m.WParam.ToInt32() == ShortcutId && shortcut != null) { Toggle(); return; }
        base.WndProc(ref m);
        if (m.Msg == 0x2E0) SetScale(m.WParam.ToInt32() & 0xffff);
    }

    internal void Toggle() {
        tracker.Toggle(!preview);
        UpdateButton();
    }
    void UpdateButton() {
        toggle.Text = tracker.Paused ? "Resume tracking" : "Pause tracking";
        toggle.BackColor = tracker.Paused ? Mint : Slate;
        toggle.ForeColor = tracker.Paused ? BackColor : Paper;
    }
    void Status(string title, string message) {
        if (heading == title && detail == message) return;
        heading = title;
        detail = message;
        AccessibleDescription = title + ". " + message;
        Invalidate();
    }

    static void TextAt(Graphics g, string text, Color color, int x, int y, int width, int size, bool bold = false) {
        using (var font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
        using (var brush = new SolidBrush(color))
        using (var format = new StringFormat {FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter})
            g.DrawString(text, font, brush, new RectangleF(x, y, width, size * 2), format);
    }

    internal static void Logo(Graphics g, float side) {
        var saved = g.Save();
        g.ScaleTransform(side/48f, side/48f);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var pen = new Pen(Mint, 4) {LineJoin=LineJoin.Round})
            g.DrawLines(pen, new[]{new Point(3,31), new Point(3,4), new Point(30,4)});
        using (var b = new SolidBrush(Overlay.Colors[1])) g.FillRectangle(b, 12, 13, 33, 33);
        using (var b = new SolidBrush(Color.FromArgb(14, 21, 34)))
            g.FillPolygon(b, new[]{new Point(29,17),new Point(32,26),new Point(41,29),new Point(32,32),
                new Point(29,42),new Point(25,32),new Point(16,29),new Point(25,26)});
        g.Restore(saved);
    }

    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        var g = e.Graphics;
        g.ScaleTransform(ClientSize.Width/(float)W, ClientSize.Height/(float)H);
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        var state = g.Save();
        g.TranslateTransform(25, 25); Logo(g, 44); g.Restore(state);
        TextAt(g, "Shuffle Memory", Paper, 80, 16, 340, 26, true);
        TextAt(g, "Dota 2  /  Midway of Madness", Soft, 81, 51, 320, 14);
        TextAt(g, "1.0 BETA 2", Soft, 401, 33, 76, 12, true);
        using (var b = new SolidBrush(Color.FromArgb(21, 32, 49))) g.FillRectangle(b, 24, 91, 446, 78);
        var accent = tracker.Paused || heading.Contains("unavailable") || heading.StartsWith("Unsupported")
                   ? Overlay.Colors[1] : Mint;
        using (var b = new SolidBrush(accent)) g.FillEllipse(b, 42, 113, 9, 9);
        TextAt(g, heading, Paper, 60, 104, 400, 17, true);
        TextAt(g, detail, Soft, 60, 132, 398, 14);

        TextAt(g, "IN-GAME MARKERS", Mint, 22, 189, 350, 12, true);
        string[] labels = {"Big coin", "Book", "Heart", "Uncertain"};
        for (int i=0; i<4; i++) {
            int x = 27 + i*112;
            using (var pen = new Pen(i == 3 ? Soft : Overlay.Colors[i+1], 2)) {
                if (i == 3) pen.DashStyle = DashStyle.Dash;
                g.DrawRectangle(pen, x, 224, 16, 16);
            }
            TextAt(g, labels[i], Paper, x+23, 221, 86, 14, true);
        }
        TextAt(g, "Keep the board visible from the reveal to your last pick.", Paper, 22, 263, 452, 15);
        TextAt(g, "Switching windows or resizing clears the current board.", Soft, 22, 287, 452, 14);
        using (var pen = new Pen(Slate)) g.DrawLine(pen, 24, 322, 470, 322);
        TextAt(g, shortcut ?? "Shortcut unavailable", Soft, 212, 343, 260, 14, true);
        TextAt(g, tracker.Paused ? "The overlay is hidden." : "Minimize to keep tracking.", Soft, 212, 365, 260, 13);
    }
}
}
