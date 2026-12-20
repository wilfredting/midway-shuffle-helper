using System;

namespace ShuffleMemory {
internal static class BookReader {
    // A rotating book can show a large blue cover or just a narrow navy
    // edge below the pages. Read the interior of a normalized prize cell.
    internal static int Score(int[] pixels, int stride, int cx, int cy, out bool detailed) {
        const int width = 21, height = 16;
        int cover = 0, bright = 0, pages = 0, trim = 0, ribbon = 0, lit = 0, longest = 0;
        for (int y = cy - 7; y <= cy + 8; y++) {
            int run = 0;
            for (int x = cx - 10; x <= cx + 10; x++) {
                int c = pixels[y * stride + x], r = (c >> 16) & 255, g = (c >> 8) & 255, b = c & 255;
                bool blue = b > 72 && b > r + 39 && b > g + 21;
                bool navy = b >= 30 && b > r + 22 && b > g + 13 && 2*b > 3*g && b > 2*r;
                if (blue) bright++;
                if (blue || navy) {
                    cover++;
                    longest = Math.Max(longest, ++run);
                } else run = 0;
                if (r + g + b >= 132) lit++;
                if (r >= 50 && g >= 50 && b >= 50 && Math.Abs(g-b) < 26 && Math.Abs(r-g) < 18 && b >= r-6) pages++;
                if (r > 66 && r > g && g > 41 && r <= g*1.55 && b < g*.65) trim++;
                if (r > 56 && r > 2*g && r > 3*b && g < 70) ribbon++;
            }
        }
        // Reject scattered spell particles and bright players filling the cell.
        detailed = false;
        if (longest < 3 || (lit > width*height*3/5 && cover < 50)) return 0;
        detailed = cover >= 8 && pages >= 14 && trim >= 8 && ribbon >= 2;
        if (detailed) return cover + pages;
        // Dark pixels alone are often just shadows on the stage.
        return trim >= 8 && (ribbon >= 2 || pages >= 5) ? cover : bright;
    }
}
}
