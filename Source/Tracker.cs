using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ShuffleMemory {
internal sealed class Tracker : IDisposable {
    readonly Timer clock = new Timer {Interval = 200};
    readonly Overlay overlay = new Overlay();
    readonly Action<string, string> status;
    DateTime expire, checkBackground;
    Capture source;
    bool paused, busy, disposed;
    internal bool Paused {get {return paused;}}

    internal Tracker(Action<string, string> update) {
        status = update;
        clock.Tick += Tick;
    }

    internal void Start() {clock.Start();}

    void Clear() {
        overlay.Dismiss();
        // A scan in flight owns its bitmap until the await resumes.
        if (source != null && !busy) source.Dispose();
        source = null;
        checkBackground = DateTime.MinValue;
        clock.Interval = 200;
    }

    internal void Toggle(bool monitor = true) {
        paused = !paused;
        Clear();
        if (paused) {
            clock.Stop();
            status("Tracking paused", "Resume before the next reveal.");
        } else {
            status("Looking for Dota 2", "You can minimize this window.");
            if (monitor) clock.Start();
        }
    }

    async void Tick(object sender, EventArgs args) {
        if (disposed || paused) return;
        var now = DateTime.UtcNow;
        try {
            if (source != null && !source.Window.Current()) Clear();
            if (overlay.Displayed && now > expire) overlay.Dismiss();
            if (busy) return;
            if (source == null) {
                bool background = now >= checkBackground;
                var window = DotaWindow.Find(!background);
                if (window == null || !window.Current() || window.Bounds.IsEmpty) {
                    if (background) {
                        checkBackground = now.AddSeconds(1);
                        if (window == null) status("Waiting for Dota 2", "Open Dota 2 in borderless or windowed mode.");
                        else status("Dota 2 detected" + Resolution(window), "Switch to Dota 2 before the prizes appear.");
                    }
                    return;
                }
                if (!BoardLayout.Supports(window.Bounds.Size)) {
                    status("Unsupported size" + Resolution(window), "Use a landscape window. Try 1280 × 720 or larger.");
                    return;
                }
                if (!SystemInformation.VirtualScreen.Contains(window.Bounds)) {
                    status("Window partly hidden", "Move the entire Dota 2 window onto the desktop.");
                    return;
                }
                source = new Capture(window);
                status("Dota 2 in focus" + Resolution(window), "Watching for Mystery Shuffle.");
            }
            busy = true;
            var scan = source;
            List<Marker> marks;
            try {
                marks = await Task.Run(() => scan.Scan());
            } finally {
                busy = false;
                if (source != scan) scan.Dispose();
            }
            if (disposed || paused || source != scan) return;
            if (!scan.Window.Current() || (DateTime.UtcNow - now).TotalMilliseconds > 350) {
                Clear();
                return;
            }
            var session = scan.Session;
            clock.Interval = session.Active ? (session.Game.HasReveal ? 12 : 70) : 200;
            overlay.Draw(scan.Window.Bounds, marks);
            expire = DateTime.UtcNow.AddMilliseconds(320);
            status("Dota 2 in focus" + Resolution(scan.Window),
                session.Active ? session.Game.State : "Watching for Mystery Shuffle.");
        } catch (Exception e) {
            if (disposed || paused) return;
            Clear();
            clock.Interval = 750;
            status("Capture unavailable", "Retrying automatically. " + e.GetBaseException().Message);
        }
    }

    static string Resolution(DotaWindow window) {
        var b = window.Bounds;
        return b.IsEmpty ? "" : "   ·   " + b.Width + " × " + b.Height;
    }

    public void Dispose() {
        if (disposed) return;
        disposed = true;
        clock.Stop();
        Clear();
        clock.Dispose();
        overlay.Dispose();
    }
}
}
