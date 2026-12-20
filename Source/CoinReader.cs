using System;

namespace ShuffleMemory {
internal static class CoinReader {
    // The top of a large pile reaches the middle of the cell. Small piles
    // sit lower on their pads. Count consecutive rows of gold so a bright
    // vertical reflection can split a pile without losing either half.
    internal static int Score(int[] pixels, int stride, int cx, int cy, int row, out bool small) {
        int area=0, high=0, low=0, height=0, widest=0, best=0;
        small=false;
        for (int y=-7;y<=9;y++) {
            int count=0, center=0;
            // Stay inside the marker border. The final empty row closes the run.
            if (y<=8) for (int x=-8;x<=8;x++) {
                int c=pixels[(cy+y)*stride+cx+x], r=(c>>16)&255, g=(c>>8)&255, b=c&255;
                if (r<=188 || g<=137 || b>=151 || r-b<=91) continue;
                count++;
                if (Math.Abs(x)<=5) center++;
            }
            if (count>=2) {
                area+=count;
                height++;
                widest=Math.Max(widest,count);
                if (y>=2+row/2) low+=center;
                else if (y>=-5) high+=center;
                continue;
            }
            if (high<5+row && low>=2+row && widest<=6+row) small=true;
            if (high>=5+row && widest>=4+row/2 && height>=4 && y>=-1)
                best=Math.Max(best,area);
            area=high=low=height=widest=0;
        }
        return best;
    }
}
}
