using System.Drawing;
using System.Drawing.Drawing2D;

namespace ShuffleMemory {
// Original vector mark shared by the dashboard and Windows icon frames.
internal static class ShuffleBox {
    static Color RGB(int color) { return Color.FromArgb(unchecked((int)0xff000000) | color); }

    static void Face(Graphics g, int light, int shadow, params int[] xy) {
        var points = new Point[xy.Length/2];
        for (int i=0;i<points.Length;i++) points[i]=new Point(xy[2*i],xy[2*i+1]);
        using (var path = new GraphicsPath()) {
            path.AddPolygon(points);
            using (var fill = new LinearGradientBrush(path.GetBounds(),RGB(light),RGB(shadow),75f))
                g.FillPath(fill,path);
        }
    }

    internal static void Draw(Graphics g, float side) {
        var state = g.Save();
        g.ScaleTransform(side/64f,side/64f);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        const int ink=0x381425, cream=0xfff6b2, gold=0xffbf42, copper=0xaf5016;

        // Gilded corners and two red lacquer faces.
        Face(g,ink,ink, 1,16, 32,4, 63,16, 63,24, 60,26, 60,50, 32,63, 4,50, 4,26, 1,24);
        Face(g,gold,copper, 6,23, 58,23, 58,49, 32,61, 6,49);
        Face(g,0xff4936,0x970928, 9,24, 31,32, 31,57, 9,47);
        Face(g,0xb61935,0x540d2c, 33,32, 55,24, 55,47, 33,57);
        Face(g,0x74112b,ink, 6,23, 58,23, 58,28, 32,39, 6,28);
        if (side>=32) {
            Face(g,cream,gold, 6,47, 32,59, 32,61, 6,49);
            Face(g,gold,copper, 32,59, 58,47, 58,49, 32,61);
            Face(g,cream,gold, 20,36, 22,41, 26,44, 22,44, 20,49, 18,43, 14,40, 18,40);
            Face(g,gold,0xf08121, 44,36, 46,40, 50,40, 46,43, 44,49, 42,44, 38,44, 42,41);
        }
        // Stepped brass lid, inset panel and pointed finial.
        Face(g,0xffc352,0xdd741c, 3,17, 32,28, 32,35, 3,23);
        Face(g,0xe78025,0x8a3212, 32,28, 61,17, 61,23, 32,35);
        Face(g,cream,gold, 3,17, 32,6, 61,17, 32,30);
        Face(g,0xac471d,0xe38518, 9,17, 32,9, 55,17, 32,27);
        Face(g,0xffbe43,0xffdf80, 14,17, 32,11, 50,17, 32,25);
        Face(g,0x992c16,0x6e2517, 21,17, 32,2, 43,17, 32,22);
        Face(g,cream,gold, 22,16, 32,1, 32,20);
        Face(g,gold,copper, 32,1, 42,16, 32,20);
        g.Restore(state);
    }
}
}
