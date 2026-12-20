using System;
using System.Drawing;
using System.Collections.Generic;

namespace ShuffleMemory {
internal struct Marker {
    internal readonly Rectangle Box;
    internal readonly Shuffle.Prize Kind;
    internal readonly bool Estimate;
    internal Marker(Rectangle box, Shuffle.Prize kind, bool estimate) {
        Box = box; Kind = kind; Estimate = estimate;
    }
}

// World positions use the center of the camera. HUD positions start at
// the left edge. Keep the same transform for reading and drawing a cell.
internal sealed class BoardLayout {
    internal readonly Size View;
    internal readonly int[] X = new int[640], Y = new int[360];
    internal readonly int CaptureHeight;
    internal readonly Rectangle Panel;
    readonly double scale, left, top;

    internal static bool Supports(Size size) {
        return size.Height >= 540 && size.Width >= 800 &&
               size.Width * 3 >= size.Height * 4 && size.Width <= size.Height * 4;
    }

    internal BoardLayout(Size view, bool boxed = false) {
        View = view;
        scale = boxed ? Math.Min(view.Width / 640.0, view.Height / 360.0) : view.Height / 360.0;
        left = view.Width * .5 - 320 * scale;
        top = Math.Max(0, view.Height * .5 - 180 * scale);
        for (int i = 0; i < X.Length; i++) {
            int x = (int)Math.Floor(left + i * scale);
            X[i] = x < 0 || x >= view.Width ? -1 : x;
        }
        for (int i = 0; i < Y.Length; i++) Y[i] = (int)Math.Floor(top + i * scale);
        CaptureHeight = Y[239] + 1;
        Panel = Rectangle.FromLTRB(boxed ? Math.Max(0, X[0]) : 0, Y[40],
            (boxed ? Math.Max(0, X[0]) : 0) + (int)Math.Ceiling(94 * scale), Y[113]);
    }

    internal Rectangle Box(double x, double y, double side) {
        int length = (int)Math.Round(side * scale);
        return new Rectangle((int)Math.Round(left + x * scale) - length / 2,
            (int)Math.Round(top + y * scale) - length / 2, length, length);
    }

    // A copper title ribbon, light title and three stacked score coins.
    // This is only an inexpensive wake-up signal. The board itself must
    // independently show high-value prizes in more than one row.
    internal bool MatchesPanel(Bitmap frame, Point origin) {
        var area = Panel;
        area.Offset(-origin.X, -origin.Y);
        if (!new Rectangle(Point.Empty, frame.Size).Contains(area)) return false;
        int copper = 0, lettering = 0;
        for (int y = 45; y <= 52; y++) {
            for (int x = 16; x <= 85; x += 2) {
                var c = frame.GetPixel(area.X + (int)(x * scale), Y[y] - origin.Y);
                if (c.R > 28 && c.R < 115 && c.R > c.G * 1.45 && c.G >= c.B) copper++;
                if (c.R > 110 && c.G > 88 && c.B > 64) lettering++;
            }
        }
        if (copper < 110 || lettering < 9) return false;
        int bands = 0;
        for (int y = 96; y <= 108; y += 6) {
            int gold = 0;
            for (int v = y - 2; v <= y + 2; v++)
                for (int u = 81; u <= 87; u++) {
                    var c = frame.GetPixel(area.X + (int)(u * scale), Y[v] - origin.Y);
                    if (c.R > 151 && c.G > 96 && c.R - c.B > 80 && c.G - c.B > 30) gold++;
                }
            if (gold >= 2) bands++;
        }
        return bands == 3;
    }
}

internal sealed class Session {
    internal readonly BoardLayout[] Layouts;
    internal BoardLayout Layout {get; private set;}
    internal Shuffle Game {get; private set;}
    internal bool Active {get {return Game != null;}}
    public Session(Size size) {
        if (!BoardLayout.Supports(size)) throw new ArgumentException("Unsupported client size");
        var full = new BoardLayout(size);
        var boxed = new BoardLayout(size, true);
        Layouts = full.Panel == boxed.Panel ? new[]{full} : new[]{full, boxed};
    }
    internal void Reset() { Layout = null; Game = null; }

    // Until a panel appears, only small HUD snippets need to be captured.
    internal bool Wake(BoardLayout layout, Bitmap snippet) {
        if (!layout.MatchesPanel(snippet, layout.Panel.Location)) return false;
        Layout = layout; Game = new Shuffle();
        return true;
    }

    internal List<Marker> Read(Bitmap frame, DateTime now) {
        if (!Active) {
            foreach (var layout in Layouts) {
                if (!layout.MatchesPanel(frame, Point.Empty)) continue;
                Layout = layout; Game = new Shuffle(); break;
            }
        }
        if (!Active || !Layout.MatchesPanel(frame, Point.Empty)) {
            Reset();
            return new List<Marker>();
        }
        var marks = Game.Step(frame, Layout, now);
        if (Game.Finished) Reset();
        return marks;
    }
}
}
