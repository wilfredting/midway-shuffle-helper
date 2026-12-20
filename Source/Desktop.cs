using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ShuffleMemory {
internal sealed class DotaWindow {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint id);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr window, out Rectangle bounds);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr window, ref Point origin);

    internal readonly IntPtr Handle;
    internal readonly Rectangle Bounds;
    readonly uint pid;

    DotaWindow(IntPtr window, uint owner, Rectangle bounds) {
        Handle = window; pid = owner; Bounds = bounds;
    }

    // GetClientRect always returns a zero-based rectangle. Its right and
    // bottom fields therefore also give the physical client width and height.
    static Rectangle Client(IntPtr window) {
        Rectangle client;
        var origin = Point.Empty;
        if (window == IntPtr.Zero || IsIconic(window) || !IsWindowVisible(window) ||
            !GetClientRect(window, out client) || !ClientToScreen(window, ref origin))
            return Rectangle.Empty;
        return new Rectangle(origin, client.Size);
    }

    internal bool Current() {
        uint owner;
        return GetForegroundWindow() == Handle && GetWindowThreadProcessId(Handle, out owner) != 0 &&
               owner == pid && Client(Handle) == Bounds;
    }

    internal static DotaWindow Find(bool foregroundOnly) {
        IntPtr window = GetForegroundWindow();
        uint id;
        if (window != IntPtr.Zero && GetWindowThreadProcessId(window, out id) != 0) {
            try {
                using (var process = Process.GetProcessById((int)id)) {
                    if (String.Equals(process.ProcessName, "dota2", StringComparison.OrdinalIgnoreCase))
                        return new DotaWindow(window, id, Client(window));
                }
            } catch (ArgumentException) { } catch (InvalidOperationException) { }
        }
        if (foregroundOnly) return null;
        // Background detection is status-only. Never sample this window
        // unless the foreground check passes again on the capture thread.
        DotaWindow best = null;
        foreach (var process in Process.GetProcessesByName("dota2")) {
            using (process) {
                try {
                    var h = process.MainWindowHandle;
                    var rect = Client(h);
                    if (best == null || rect.Width > best.Bounds.Width)
                        best = new DotaWindow(h, (uint)process.Id, rect);
                } catch (InvalidOperationException) { }
            }
        }
        return best;
    }
}

internal sealed class Capture : IDisposable {
    internal readonly DotaWindow Window;
    internal readonly Session Session;
    Bitmap frame;
    internal Capture(DotaWindow window) {
        Window = window;
        Session = new Session(window.Bounds.Size);
    }

    bool Copy(Bitmap buffer, Point offset) {
        if (!Window.Current()) return false;
        offset.Offset(Window.Bounds.Location);
        using (var g = Graphics.FromImage(buffer))
            g.CopyFromScreen(offset, Point.Empty, buffer.Size, CopyPixelOperation.SourceCopy);
        return Window.Current();
    }

    // Exactly one outstanding scan per Capture. Old instances are discarded
    // by the UI when the game moves or loses focus.
    internal List<Marker> Scan() {
        if (!Session.Active) {
            foreach (var layout in Session.Layouts) {
                using (var snippet = new Bitmap(layout.Panel.Width, layout.Panel.Height)) {
                    if (!Copy(snippet, layout.Panel.Location)) return null;
                    if (Session.Wake(layout, snippet)) break;
                }
            }
            if (!Session.Active) return null;
            frame = new Bitmap(Window.Bounds.Width, Session.Layout.CaptureHeight);
        }
        if (!Copy(frame, Point.Empty)) {
            Session.Reset();
            Dispose();
            return null;
        }
        var marks = Session.Read(frame, DateTime.UtcNow);
        if (!Session.Active) Dispose();
        return marks;
    }

    public void Dispose() {
        if (frame != null) { frame.Dispose(); frame = null; }
    }
}

internal sealed class Overlay : Form {
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window, IntPtr after,
        int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr window, uint flags);
    List<Marker> marks = new List<Marker>();
    internal static readonly Color[] Colors = {
        Color.Empty, Color.FromArgb(255, 211, 53), Color.FromArgb(72, 175, 255), Color.FromArgb(255, 83, 132)
    };
    internal bool Displayed {get {return IsHandleCreated && IsWindowVisible(Handle);}}

    internal Overlay() {
        BackColor = TransparencyKey = Color.FromArgb(1, 2, 3);
        DoubleBuffered = true;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
    }
    protected override CreateParams CreateParams {
        get {
            var p = base.CreateParams;
            // WS_EX_NOACTIVATE | LAYERED | TOOLWINDOW | TRANSPARENT
            p.ExStyle |= 0x080800A0;
            return p;
        }
    }
    protected override bool ShowWithoutActivation {get {return true;}}
    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        // Keep our own colors out of subsequent captures.
        SetWindowDisplayAffinity(Handle, 0x11);
    }

    internal void Dismiss() {
        if (Displayed) SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x97);
        marks.Clear();
    }
    internal void Draw(Rectangle bounds, List<Marker> next) {
        if (next == null || next.Count == 0) { Dismiss(); return; }
        bool moved = Bounds != bounds || !Displayed;
        if (!moved && next.Count == marks.Count && next.TrueForAll(m => marks.Contains(m))) return;
        marks = next;
        if (moved && !SetWindowPos(Handle, new IntPtr(-1), bounds.X, bounds.Y, bounds.Width, bounds.Height, 0x50))
            throw new InvalidOperationException("Cannot position the overlay");
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e) {
        foreach (var m in marks) {
            float width = Math.Max(2, (int)Math.Round(m.Box.Width / 25.0));
            using (var border = new Pen(Color.FromArgb(11, 15, 23), width + 2))
            using (var pen = new Pen(Colors[(int)m.Kind], width)) {
                if (m.Estimate) pen.DashStyle = DashStyle.Dash;
                e.Graphics.DrawRectangle(border, m.Box);
                e.Graphics.DrawRectangle(pen, m.Box);
            }
        }
        base.OnPaint(e);
    }
}
}
