using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using AppUpdate = ShuffleMemory.Update;

namespace ShuffleMemory {
internal sealed class Dashboard : Form {
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    const int ShortcutId = 11;
    const int W = 494, H = 490;
    readonly Tracker tracker;
    readonly Button toggle = new Button();
    readonly Button updates = new Button();
    readonly CheckBox startup = new CheckBox();
    readonly Label notice = new Label();
    readonly CancellationTokenSource closing = new CancellationTokenSource();
    readonly string version = Application.ProductVersion;
    static readonly string preference = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ShuffleMemory", "check-at-startup");
    AppUpdate available;
    bool saveZip, installed;
    internal bool RestartRequested { get; private set; }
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
        updates.FlatStyle = FlatStyle.Flat;
        updates.FlatAppearance.BorderSize = 0;
        updates.Cursor = Cursors.Hand;
        updates.BackColor = Slate;
        updates.Text = "Check for updates";
        updates.Click += (s, e) => UpdateAction();
        startup.Text = "Check GitHub at startup";
        startup.Checked = !preview && File.Exists(preference);
        startup.Click += (s, e) => SavePreference();
        notice.ForeColor = Soft;
        notice.AutoEllipsis = true;
        notice.Text = "Manual updates from GitHub.";
        Controls.AddRange(new Control[] { updates, startup, notice });
        using (var g = CreateGraphics()) SetScale(g.DpiX);
    }

    void SetScale(float dpi) {
        float s = dpi / 96f;
        ClientSize = new Size((int)(W*s), (int)(H*s));
        toggle.Bounds = new Rectangle((int)(24*s), (int)(342*s), (int)(172*s), (int)(44*s));
        toggle.Font = new Font("Segoe UI", 14*s, FontStyle.Bold, GraphicsUnit.Pixel);
        updates.Bounds = new Rectangle((int)(24*s), (int)(423*s), (int)(172*s), (int)(44*s));
        updates.Font = toggle.Font;
        startup.Bounds = new Rectangle((int)(214*s), (int)(416*s), (int)(256*s), (int)(24*s));
        startup.Font = new Font("Segoe UI", 14*s, GraphicsUnit.Pixel);
        notice.Bounds = new Rectangle((int)(211*s), (int)(442*s), (int)(266*s), (int)(40*s));
        notice.Font = new Font("Segoe UI", 13*s, GraphicsUnit.Pixel);
    }

    protected override void OnShown(EventArgs e) {
        base.OnShown(e);
        if (RegisterHotKey(Handle, ShortcutId, 0x4003, (uint)Keys.F11)) shortcut = "Ctrl + Alt + F11";
        else if (RegisterHotKey(Handle, ShortcutId, 0x4006, (uint)Keys.F11)) shortcut = "Ctrl + Shift + F11";
        if (!preview) tracker.Start();
        if (!preview && startup.Checked) UpdateAction();
        Invalidate();
    }

    void SavePreference() {
        if (preview) return;
        try {
            if (startup.Checked) {
                Directory.CreateDirectory(Path.GetDirectoryName(preference));
                using (File.Open(preference, FileMode.OpenOrCreate, FileAccess.Write)) { }
            } else File.Delete(preference);
            if (available == null && updates.Enabled)
                notice.Text = startup.Checked ? "Checks only. You choose when to install." : "Manual updates from GitHub.";
        } catch (Exception) {
            startup.Checked = File.Exists(preference);
            notice.Text = "Couldn't save the startup preference.";
        }
    }

    async void UpdateAction() {
        if (preview || !updates.Enabled) return;
        if (installed) {
            RestartRequested = true;
            Close();
            return;
        }
        updates.Enabled = false;
        try {
            if (available == null) {
                notice.Text = "Checking GitHub…";
                available = await AppUpdate.Check(version, closing.Token);
                if (closing.IsCancellationRequested) return;
                if (available == null) {
                    notice.Text = "You're up to date.";
                    return;
                }
                saveZip = AppUpdate.Temporary(Application.ExecutablePath);
                updates.BackColor = Mint;
                updates.ForeColor = BackColor;
                updates.Text = saveZip ? "Save update ZIP…" : "Install update";
                notice.Text = available.Number + (saveZip ? " available. Extract outside Temp." : " available. A backup will be kept.");
                return;
            }
            notice.Text = "Downloading and checking the ZIP…";
            var bytes = await available.Download(closing.Token);
            if (closing.IsCancellationRequested) return;
            if (!saveZip) {
                try {
                    available.Install(bytes, Application.ExecutablePath, version);
                    installed = true;
                    updates.Text = "Restart now";
                    notice.Text = available.Number + " installed. Restart to use it.";
                    return;
                } catch (Exception ex) {
                    if (!(ex is IOException || ex is UnauthorizedAccessException)) throw;
                    saveZip = true;
                    updates.Text = "Save update ZIP…";
                    notice.Text = "Folder unavailable. Save the ZIP elsewhere.";
                    return;
                }
            }
            using (var dialog = new SaveFileDialog { FileName = available.FileName, Filter = "Windows ZIP|*.zip" }) {
                if (dialog.ShowDialog(this) == DialogResult.OK) {
                    File.WriteAllBytes(dialog.FileName, bytes);
                    notice.Text = "ZIP saved. Close this app and extract it.";
                } else notice.Text = available.Number + " available. Download cancelled.";
            }
        } catch (InvalidDataException) {
            if (!closing.IsCancellationRequested) {
                available = null;
                updates.Text = "Check for updates";
                updates.BackColor = Slate;
                updates.ForeColor = Paper;
                notice.Text = "Can't verify this update. Check Releases on GitHub.";
            }
        } catch (Exception) {
            if (!closing.IsCancellationRequested) notice.Text = "Update failed. Try again or use GitHub Releases.";
        } finally {
            if (!closing.IsCancellationRequested) updates.Enabled = true;
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e) {
        closing.Cancel();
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

    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        var g = e.Graphics;
        g.ScaleTransform(ClientSize.Width/(float)W, ClientSize.Height/(float)H);
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        var state = g.Save();
        g.TranslateTransform(23, 22); ShuffleBox.Draw(g, 48); g.Restore(state);
        TextAt(g, "Shuffle Memory", Paper, 80, 16, 340, 26, true);
        TextAt(g, "Dota 2  /  Midway of Madness", Soft, 81, 51, 320, 14);
        TextAt(g, version.Replace("-beta.", " BETA "), Soft, 383, 33, 102, 12, true);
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
        using (var pen = new Pen(Slate)) g.DrawLine(pen, 24, 405, 470, 405);
    }
}
}
