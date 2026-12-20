using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ShuffleMemory {
internal static class Checks {
    static readonly DateTime Start = new DateTime(2026,1,1);
    static void Assert(bool test, string message) {
        if (!test) throw new Exception(message);
    }

    static List<Shuffle.Spot> Positions(double fraction) {
        var spots = new List<Shuffle.Spot>();
        for (int i=0; i<24; i++) {
            if (fraction == .5 && i%2 == 1) continue;
            int x = Shuffle.GridX(i), end = Shuffle.GridX(i^1);
            spots.Add(new Shuffle.Spot {X = (int)Math.Round(x+(end-x)*fraction), Y = Shuffle.GridY(i), Fit = .8});
        }
        return spots;
    }

    static void Motion() {
        var game = new Shuffle();
        var layout = new BoardLayout(new Size(2560,1440));
        var reveal = new Shuffle.Scores[24];
        for (int i=0;i<24;i++) {
            if (i==13) reveal[i].Heart=74;
            else if (i%6==2) reveal[i].Book=56;
            else reveal[i].Gold=i%6==5?9:55;
        }
        var empty = new List<Shuffle.Spot>();
        var rest = Positions(0);
        var time = Start;
        Assert(game.Advance(layout,time,rest,null).Count==0, "Never infer identities from closed lids");
        Assert(game.Advance(layout,time,empty,reveal).Count==0, "Reject one-frame glints");
        time = time.AddMilliseconds(45);
        var marks = game.Advance(layout,time,empty,reveal);
        Assert(marks.Count==20 && marks.Count(m=>m.Kind==Shuffle.Prize.Book)==4 &&
            marks.Count(m=>m.Kind==Shuffle.Prize.Bag)==15 && marks.Count(m=>m.Kind==Shuffle.Prize.Heart)==1,
            "Mark only high-value cells");
        foreach (double p in new[]{0,0,0,0,.15,.28,.42,.50,.61,.76,.87,1,1}) {
            time=time.AddMilliseconds(45);
            marks=game.Advance(layout,time,Positions(p),null);
            Assert(marks.Count==20,"An overlap lost a prize");
        }
        Assert(game.Swaps==1 && marks.Single(m=>m.Kind==Shuffle.Prize.Heart).Box.Contains(
            Shuffle.GridX(12)*4, Shuffle.GridY(12)*4), "Heart crosses to the paired lid");
        var held=game.Advance(layout,time.AddSeconds(1),rest.Skip(4).ToList(),null);
        Assert(held.Count==20 && held.All(m=>m.Estimate) && game.Swaps==1,"Mark missed views as uncertain");
        Assert(game.Advance(layout,time.AddSeconds(1.1),empty,null).Count==0 && !game.Finished,"Hide on first blank");
        Assert(game.Advance(layout,time.AddSeconds(1.15),rest,null).Count==20,"Recover after one blank frame");
        for (int n=0;n<4;n++) {
            var gone=game.Advance(layout,time.AddSeconds(1.2+n*.04),rest.Take(3).ToList(),null);
            Assert(gone.Count==0,"Stray reflections after Escape must not keep markers up");
        }
        Assert(game.Finished,"Release the empty board");
        Console.WriteLine("PASS   Reveal, overlap, swap, uncertain frames and Escape");
    }

    // Render independent screen-space fixtures. No game assets or OCR are required.
    static Bitmap Fixture(Size size, bool boxed, int phase) {
        var bmp = new Bitmap(size.Width, size.Height);
        double scale = boxed ? Math.Min(size.Height/360d,size.Width/640d) : size.Height/360d;
        int offset = boxed ? (int)Math.Round(size.Width/2-320*scale) : 0;
        int top = (int)Math.Round(size.Height/2-180*scale);
        using (var g=Graphics.FromImage(bmp)) {
            g.Clear(Color.Black);
            g.TranslateTransform(offset,top);
            g.ScaleTransform((float)scale,(float)scale);
            using (var brush=new SolidBrush(Color.FromArgb(59,26,15))) g.FillRectangle(brush,12,44,78,10);
            g.FillRectangle(Brushes.White,22,47,54,2);
            for (int i=0;i<3;i++) g.FillRectangle(Brushes.Gold,82,95+i*6,5,3);
            g.ResetTransform();
            g.TranslateTransform(size.Width/2,top);
            g.ScaleTransform((float)scale,(float)scale);
            var pitch = phase==1 ? new[]{53,59,66,74} : new[]{56,62,70,80};
            var row = phase==1 ? new[]{60,97,144,202} : new[]{45,84,132,195};
            if (phase>0) {
                using (var lid=new SolidBrush(Color.FromArgb(165,126,65)))
                for (int i=0;i<24;i++) {
                    float x=(i%6-2.5f)*pitch[i/6], y=row[i/6];
                    if (phase==2) g.FillRectangle(lid,x-10,y-8,20,16);
                    else if (i%6!=5) g.FillRectangle(i==13 ? Brushes.Red : i%6==2 ? Brushes.DodgerBlue : Brushes.Gold,
                        x-5,y-4,10,8);
                }
            }
        }
        return bmp;
    }

    // A book seen from the side can have no bright blue pixels at all.
    // Keep the fixture in camera coordinates, independent of the reader.
    static void TiltedBook(Size size) {
        var session = new Session(size);
        float scale = size.Height / 360f;
        int right = (int)Math.Round(size.Width / 2.0 + 147 * scale);
        int y = (int)Math.Round(97 * scale);
        using (var frame = Fixture(size,false,1)) {
            using (var g = Graphics.FromImage(frame)) {
                g.TranslateTransform(size.Width/2,0);
                g.ScaleTransform(scale,scale);
                // Scattered blue highlights on a player, and a detached dark streak.
                using (var glint = new SolidBrush(Color.FromArgb(50,123,200)))
                    for (int j=-6;j<=6;j+=3)
                        for (int k=-9;k<=9;k+=3) g.FillRectangle(glint,165+k,144+j,1,1);
                using (var cover = new SolidBrush(Color.FromArgb(6,19,51)))
                    g.FillRectangle(cover,181,201,9,2);
            }
            session.Read(frame,Start);
            var before = session.Read(frame,Start.AddMilliseconds(50));
            Assert(!before.Any(m=>m.Box.Contains(right,y)), "No book through an obstruction");
            for (int i=2;i<40;i++) session.Read(frame, Start.AddMilliseconds(i*50));
            var visible = Start.AddSeconds(2);
            using (var g = Graphics.FromImage(frame)) {
                g.TranslateTransform(right,y);
                g.ScaleTransform(scale,scale);
                g.RotateTransform(22);
                using (var cover = new SolidBrush(Color.FromArgb(6,19,51)))
                using (var pages = new SolidBrush(Color.FromArgb(91,105,123)))
                using (var ribbon = new SolidBrush(Color.FromArgb(101,26,3)))
                using (var edge = new SolidBrush(Color.FromArgb(131,111,21))) {
                    g.FillRectangle(cover,-7,1,12,2);
                    g.FillRectangle(pages,-7,-3,12,4);
                    g.FillRectangle(ribbon,1,-3,3,3);
                    g.FillRectangle(edge,5,-3,3,6);
                }
            }
            Assert(!session.Read(frame,visible).Any(m=>m.Box.Contains(right,y)),
                "Wait for confirmation after a player moves away");
            var marks = session.Read(frame,visible.AddMilliseconds(50));
            Assert(marks.Any(m=>m.Kind==Shuffle.Prize.Book && m.Box.Contains(right,y)),
                "Missed the tilted book at row 2 column 6 " + size);
            Assert(before.Count==20 && marks.Count==21 && marks.Count(m=>m.Kind==Shuffle.Prize.Book)==5,
                "A blue effect or a shadow became a book " + size);
            using (var hidden = Fixture(size,false,1))
                for (int k=0;k<10;k++)
                    Assert(session.Read(hidden,visible.AddMilliseconds(100+k*45)).Any(m=>
                        m.Kind==Shuffle.Prize.Book && m.Box.Contains(right,y)),"Forgot book behind player");
            using (var closed = Fixture(size,false,2)) {
                for (int k=0;k<5;k++) marks=session.Read(closed,visible.AddMilliseconds(600+k*45));
                Assert(session.Game.Count==24 && marks.Any(m=>m.Kind==Shuffle.Prize.Book &&
                    m.Box.Contains((int)(size.Width/2+155*scale),(int)(84*scale))),"Book lost when lids closed");
            }
        }
        Console.WriteLine("PASS   Tilted book and false highlights " + size);
    }

    static void SmallBags(Size size) {
        var session = new Session(size);
        float scale = size.Height / 360f;
        using (var frame = Fixture(size,false,1)) {
            using (var g = Graphics.FromImage(frame)) {
                g.TranslateTransform(size.Width/2,0);
                g.ScaleTransform(scale,scale);
                // The smaller bags sit low on their pads. Include a blue glow
                // or an unrelated gold glint behind them in the same cell.
                for (int row=0; row<4; row++) {
                    float x=2.5f*new[]{53,59,66,74}[row], y=new[]{60,97,144,202}[row];
                    if (row==0) g.FillRectangle(Brushes.Gold,x-10,y-10,1,20);
                    if (row==1) g.FillRectangle(Brushes.SteelBlue,x-7,y-5,13,5);
                    if (row==2) g.FillRectangle(Brushes.Gold,x-8,y-6,8,3);
                    if (row==3) g.FillRectangle(Brushes.SteelBlue,x-8,y-3,12,10);
                    g.FillEllipse(Brushes.DarkSlateGray,x-3,y+3,6,6);
                    g.FillEllipse(Brushes.Gold,x-2-row*.25f,y+2,4+row*.5f,4+row*.5f);
                }
            }
            for (int k=0;k<12;k++) {
                // Even a few frames where an effect covers the whole bag
                // should not override several clear small-coin readings.
                if (k==8) using (var g=Graphics.FromImage(frame)) {
                    g.TranslateTransform(size.Width/2,0);
                    g.ScaleTransform(scale,scale);
                    g.FillRectangle(Brushes.DodgerBlue,180,197,11,13);
                    g.FillRectangle(Brushes.Gold,127,55,11,13);
                }
                var marks=session.Read(frame,Start.AddMilliseconds(k*45));
                if (k==0) continue;
                var extra=marks.Where(m=>m.Box.Left>size.Width/2+110*scale).ToList();
                Assert(extra.Count==0,"Small bags marked at "+size+" as "+
                    string.Join(", ",extra.Select(m=>m.Kind.ToString())));
                Assert(marks.Count==20,"Lost a prize next to a small bag");
            }
            using (var closed=Fixture(size,false,2))
                for (int k=0;k<5;k++)
                    Assert(session.Read(closed,Start.AddMilliseconds(550+k*45)).Count==20,
                        "Small bag carried into the shuffle");
        }
        Console.WriteLine("PASS   Small bags remain unmarked " + size);
    }

    static void Resolution(Size size, bool boxed) {
        var session = new Session(size);
        using (var reveal = Fixture(size,boxed,1))
        using (var closed = Fixture(size,boxed,2))
        using (var empty = Fixture(size,boxed,0)) {
            var time=Start;
            var cold=new Session(size);
            for(int i=0;i<4;i++)
                Assert(cold.Read(closed,time.AddMilliseconds(i*35)).Count==0,"Closed board gave false positives");
            bool wake=false;
            foreach (var l in session.Layouts) {
                using (var snippet=reveal.Clone(l.Panel,reveal.PixelFormat))
                    if (session.Wake(l,snippet)) {wake=true;break;}
            }
            Assert(wake,"Failed to wake from HUD region " + size);
            int h=session.Layout.CaptureHeight;
            using (var cropped=reveal.Clone(new Rectangle(0,0,size.Width,h),reveal.PixelFormat)) {
                Assert(session.Read(cropped,time).Count==0,"Single exposure");
                var marks=session.Read(cropped,time.AddMilliseconds(45));
                Assert(marks.Count==20,"Read prize colors at " + size + " got " + marks.Count);
            }
            for (int n=0;n<5;n++) {
                var marks=session.Read(closed,time.AddMilliseconds(100+n*45));
                Assert(marks.Count==20,"Closing lids " + size);
                if(n==4) {
                    double s=boxed?Math.Min(size.Width/640d,size.Height/360d):size.Height/360d;
                    int x=(int)Math.Round(size.Width*.5-105*s), y=(int)Math.Round(size.Height*.5-48*s);
                    Assert(session.Game.Count==24 && marks.Single(m=>m.Kind==Shuffle.Prize.Heart).Box.Contains(x,y),
                        "Cell mapping " + size);
                }
            }
            for (int i=0;i<4;i++)
                Assert(session.Read(empty,time.AddSeconds(1+i*.04)).Count==0,"Cleared board");
            Assert(!session.Active,"Session survived Escape");
            using (var black=new Bitmap(size.Width,size.Height))
                Assert(session.Read(black,time).Count==0 && !session.Active,"Off-board detection");
        }
        Console.WriteLine("PASS   {0} x {1} {2}",size.Width,size.Height,boxed?"centered 16:9":"full height");
    }

    [DllImport("user32.dll", EntryPoint="GetWindowLongPtrW")] static extern IntPtr Style(IntPtr h,int index);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    static void Windows() {
        var game=DotaWindow.Find(false);
        Console.WriteLine(game==null ? "Dota 2 is not running" :
            "Detected Dota 2 client " + game.Bounds.Size + ", foreground " + game.Current());
        using (var icon = new Icon(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"app.ico"),32,32))
        using (var window = new Dashboard(true)) {
            window.Icon=icon;
            window.Opacity=0; window.ShowInTaskbar=false;
            window.Show(); Application.DoEvents();
            Assert(window.Text=="Midway Shuffle Helper" && Application.ProductName==window.Text, "Window and product name");
            Assert(window.Controls.OfType<Button>().Any(b => b.Text == "Check for updates" && b.Enabled) &&
                !window.Controls.OfType<CheckBox>().Single().Checked, "Manual update control and offline preview");
            window.Toggle();
            Assert(window.Controls[0].Text=="Resume tracking","Pause");
            window.Toggle();
            Assert(window.Controls[0].Text=="Pause tracking","Resume");
            using (var preview = new Bitmap(window.Width,window.Height)) {
                window.DrawToBitmap(preview,new Rectangle(Point.Empty,window.Size));
                preview.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"preview.png"));
            }
            window.Toggle();
            using (var overlay=new Overlay()) {
                var bounds=new Rectangle(-4096,-4096,900,600);
                overlay.Draw(bounds,new List<Marker>{new Marker(new Rectangle(100,100,60,60),Shuffle.Prize.Book,false)});
                Application.DoEvents();
                Assert(overlay.Displayed && overlay.Bounds==bounds,"Position on a negative monitor origin");
                Assert((Style(overlay.Handle,-20).ToInt64() & 0x08080028)==0x08080028 &&
                    GetForegroundWindow()!=overlay.Handle,"Click-through, nonactivating overlay");
                overlay.Dismiss();
                Assert(!overlay.Displayed,"Hide overlay");
            }
            window.Close();
        }
        Console.WriteLine("PASS   Dashboard, pause, resume, negative origin, window flags, dismissal");
    }

    // Package the same box used by the dashboard at
    // several sizes for the Windows taskbar and File Explorer.
    static void WriteIcon() {
        int[] sizes = {16,20,24,32,40,48,64,128,256};
        var frames = new List<byte[]>();
        foreach (var n in sizes) {
            using (var bmp=new Bitmap(n,n))
            using (var image=new MemoryStream()) {
                using (var g=Graphics.FromImage(bmp)) {
                    g.Clear(Color.Transparent);
                    ShuffleBox.Draw(g,n);
                }
                Assert(bmp.GetPixel(0,0).A==0 && bmp.GetPixel(n-1,n-1).A==0 &&
                    bmp.GetPixel(n/2,n/2).A==255, "Icon transparency at " + n);
                bmp.Save(image,System.Drawing.Imaging.ImageFormat.Png);
                frames.Add(image.ToArray());
            }
        }
        string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"app.ico");
        using(var w=new BinaryWriter(File.Create(path))) {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int offset=6+16*sizes.Length;
            for(int i=0;i<sizes.Length;i++) {
                w.Write((byte)sizes[i]); w.Write((byte)sizes[i]); w.Write((short)0);
                w.Write((short)1); w.Write((short)32);
                w.Write(frames[i].Length); w.Write(offset);
                offset+=frames[i].Length;
            }
            foreach(var frame in frames) w.Write(frame);
        }
    }

    [STAThread] static int Main(string[] args) {
        try {
            UpdateChecks.Run();
            Motion();
            Assert(!BoardLayout.Supports(Size.Empty),"Reject empty client");
            foreach (var size in new[]{new Size(1680,1050),new Size(1280,720),new Size(2560,1440)})
                TiltedBook(size);
            foreach(var size in new[]{new Size(960,540),new Size(1024,576),new Size(1280,720),new Size(1366,768),
                new Size(1680,1050),new Size(1920,1080),new Size(2560,1440),new Size(3840,2160),new Size(1280,960),
                new Size(1920,1200),new Size(3440,1440)}) {
                SmallBags(size);
                Resolution(size,false);
                if(Math.Abs(size.Width/((double)size.Height)-16d/9)>.05) Resolution(size,true);
            }
            WriteIcon();
            if (args.Contains("--windows")) {Program.Initialize(); Windows();}
            return 0;
        } catch (Exception ex) {Console.Error.WriteLine(ex);return 1;}
    }
}
}
