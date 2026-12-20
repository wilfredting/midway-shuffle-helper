using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Linq;
namespace ShuffleMemory {
// Tracks a 6 by 4 board in normalized camera coordinates. Only the reveal
// supplies identities. The closed lids supply motion, never prize types.
internal sealed class Shuffle {
 const int W=640,H=360;
 static readonly int[] CenterY={45,84,132,195},Spacing={56,62,70,80};
 static readonly int[] PrizeY={60,97,144,202},PrizeSpacing={53,59,66,74};
 readonly int[] lid=new int[(W+1)*(H+1)];
 readonly int[] color=new int[W*H];
 internal enum Prize { None, Bag, Book, Heart }
 internal struct Scores { public int Gold,Book,Heart; public bool BookDetails,SmallBag; }
 internal class Spot {public int X,Y;public double Fit;}
 static readonly int[] BagMinimum={17,21,26,31},BookMinimum={30,30,24,30};
 readonly int[,] votes=new int[24,4];
 readonly int[] bookStreak=new int[24];
 readonly Prize[] prize=new Prize[24];
 readonly bool[] uncertain=new bool[24];
 readonly SwapWave wave=new SwapWave();
 bool closed,moving;
 int reveals,emptyFrames;
 DateTime last,alignedSince,lastReveal;
 public int Count {get{return closed?24:0;}}
 public int Detected {get;private set;}
 public int VisiblePrizes {get{return prize.Count(v=>v!=Prize.None);}}
 public bool Finished {get;private set;}
 public string State {get;private set;}
 internal bool HasReveal {get{return reveals>=2&&VisiblePrizes>0;}}
 internal int Swaps {get;private set;}
 public Shuffle(){State="Watching for a reveal";}
 unsafe void Sample(Bitmap frame,BoardLayout layout){
   int fw=frame.Width;
   if(fw!=layout.View.Width||frame.Height<layout.CaptureHeight)throw new ArgumentException("Incomplete board capture");
   var bits=frame.LockBits(new Rectangle(0,0,fw,frame.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
   try{
     for(int y=28;y<240;y++){
       int line=0,o=(y+1)*(W+1);
       int* src=(int*)((byte*)bits.Scan0+layout.Y[y]*bits.Stride);
       for(int x=0;x<W;x++){
         int c=layout.X[x]<0?0:src[layout.X[x]],r=(c>>16)&255,g=(c>>8)&255,b=c&255;
         // Warm brass lids, excluding bright yellow particles and red box walls.
         if(r>=75&&r<=229&&g>47&&r>=g&&g>=b-3&&r-b>=12&&r-g<62&&g-b<78)line++;
         lid[o+x+1]=lid[o-W+x]+line;
         color[y*W+x]=c;
       }
     }
   }finally{frame.UnlockBits(bits);}
 }
 int Sum(int x,int y,int rx,int ry){
   int i=(y-ry)*(W+1)+x-rx,j=i+ry*2*(W+1);
   return lid[j+rx*2]-lid[j]-lid[i+rx*2]+lid[i];
 }
 List<Spot> Lids(){
   var all=new List<Spot>();
   for(int y=39;y<=216;y+=2){
     int rx=y<68?8:y<113?9:y<164?10:11,ry=rx-2;
     int span=152+(y-32)*2/5;
     for(int x=W/2-span;x<W/2+span;x+=2){
       int n=Sum(x,y,rx,ry);
       if(n*100<rx*ry*4*40)continue;
       double confidence=(n-.22*(Sum(x,y,rx+3,ry+3)-n))/(4.0*rx*ry);
       if(confidence>.38)all.Add(new Spot{X=x,Y=y,Fit=confidence});
     }
   }
   var result=new List<Spot>();
   foreach(var s in all.OrderByDescending(t=>t.Fit)){
     if(result.Any(p=>Math.Abs(p.X-s.X)<19&&Math.Abs(p.Y-s.Y)<15))continue;
     result.Add(s);if(result.Count==28)break;
   }
   return result;
 }
 static int IndexX(int i,int[] spacing){return W/2+(2*(i%6)-5)*spacing[i/6]/2;}
 internal static int GridX(int i){return IndexX(i,Spacing);}
 internal static int GridY(int i){return CenterY[i/6];}
 Scores[] ReadPrizes(){
   var result=new Scores[24];
   for(int i=0;i<24;i++){
     int row=i/6,cx=IndexX(i,PrizeSpacing),cy=PrizeY[row];
     result[i].Gold=CoinReader.Score(color,W,cx,cy,row,out result[i].SmallBag);
     result[i].Book=BookReader.Score(color,W,cx,cy,result[i].SmallBag,out result[i].BookDetails);
     // A partial cover can leave just the book's gold trim in view.
     // Don't count that ambiguous frame as evidence for a small bag.
     if(result[i].Book>0||result[i].Gold>=BagMinimum[row])result[i].SmallBag=false;
     for(int y=cy-10;y<=cy+8;y++)for(int x=cx-12;x<=cx+12;x++){
       int c=color[y*W+x],r=(c>>16)&255,g=(c>>8)&255,b=c&255;
       if(r>158&&g<90&&r>g*2&&b<160)result[i].Heart++;
     }
   }
   return result;
 }
 // Count multiple independent views of each cell. The banner, players and their
 // effects can cover some of the first row for part of the reveal.
 static bool IsReveal(Scores[] scores){
   if(scores==null)return false;
   int bags=0,seen=0,lower=0;
   for(int i=0;i<24;i++){
     var s=scores[i];
     if(s.Gold>=BagMinimum[i/6])bags++;
     if(s.Gold>=BagMinimum[i/6]||s.Book>=BookMinimum[i/6]||s.Heart>=28){seen++;if(i>=12)lower++;}
   }
   return bags>=4&&seen>=7&&lower>=3;
 }
 void Remember(Scores[] scores){
   reveals++;
   for(int i=0;i<24;i++){
     var s=scores[i];
     if(s.SmallBag)votes[i,0]++;
     if(s.Gold>=BagMinimum[i/6])votes[i,1]++;
     bool book=s.Book>=BookMinimum[i/6]&&10*s.Book>7*s.Gold;
     if(book)votes[i,2]++;
     // A player can block the cell for most of the reveal. Two consecutive
     // views of the detailed binding remain valid through later occlusion.
     if(bookStreak[i]<2)bookStreak[i]=book&&s.BookDetails?bookStreak[i]+1:0;
     if(s.Heart>=28&&s.Heart>s.Gold)votes[i,3]++;
     int best=1;
     for(int k=2;k<=3;k++)if(votes[i,k]>0&&votes[i,k]>=votes[i,best])best=k;
     // Avoid promoting a transient hero or a small bag glint to a prize.
     int threshold=Math.Max(2,Math.Max(Math.Min(3, (reveals+1)/2),(reveals+4)/5));
     if(best==(int)Prize.Book&&bookStreak[i]==2)threshold=2;
     // A visible small coin is evidence against a stray glow. A blocked
     // cell supplies no such evidence and cannot erase a confirmed book.
     if(best!=(int)Prize.Heart)threshold=Math.Max(threshold,votes[i,0]+1);
     prize[i]=votes[i,best]>=threshold?(Prize)best:Prize.None;
   }
 }
 internal List<Marker> Step(Bitmap image,BoardLayout layout,DateTime now){
   Sample(image,layout);
   return Advance(layout,now,Lids(),closed?null:ReadPrizes());
 }
 internal List<Marker> Advance(BoardLayout layout,DateTime now,List<Spot> spots,Scores[] scores){
   var result=new List<Marker>();
   Detected=spots.Count;
   wave.Measure(spots);
   // The scoreboard remains during Escape. Stop drawing on the first
   // empty view but keep identities through a momentary capture dropout.
   emptyFrames=closed&&spots.Count<8?emptyFrames+1:0;
   if(Finished||emptyFrames>=4){
     Finished=true;State="Board cleared";return result;
   }
   if(emptyFrames>0){State="Checking board";return result;}
   if(!closed){
     if(wave.Aligned<12&&IsReveal(scores)){
       Remember(scores);
       lastReveal=now;
     }
     if(reveals>0&&(now-lastReveal).TotalMilliseconds>1200){Finished=true;return result;}
     if(!HasReveal)return result;
     // The lids bounce as they close. Wait for the resting grid before
     // interpreting displacement as the first exchange.
     if(wave.Aligned>=17){
        if(alignedSince==default(DateTime))alignedSince=now;
        if((now-alignedSince).TotalMilliseconds>=90)closed=true;
     }else alignedSince=default(DateTime);
     if(!closed&&spots.Count<8&&lastReveal!=now)return result;
   }
   if(closed){
     if(last!=default(DateTime)&&(now-last).TotalMilliseconds>195)
        for(int i=0;i<24;i++)uncertain[i]=true;
     if(!moving&&wave.InMotion&&spots.Count>=10){moving=true;wave.Begin();}
     if(moving&&wave.Aligned>=17){
       // Commit a single permutation at rest. Occluded lids and opened boxes
       // cannot delete other rewards or cause a new swap.
       if(wave.Sparse)for(int k=0;k<24;k++)uncertain[k]=true;
       for(int i=0;i<24;i++){
         int j=wave.Partner[i];
         if(i>=j)continue;
         Prize temp=prize[i];prize[i]=prize[j];prize[j]=temp;
         bool weak=wave.Weak(i,j),old=uncertain[i];
         uncertain[i]=uncertain[j]||weak;uncertain[j]=old||weak;
       }
       Swaps++;moving=false;
     }else if(moving&&spots.Count>=10)wave.Observe();
   }
   last=now;
   for(int i=0;i<24;i++){
      if(prize[i]==Prize.None)continue;
      double x=IndexX(i,PrizeSpacing),y=PrizeY[i/6],row=i/6;
      if(closed){
         int j=moving?wave.Partner[i]:i;
         double p=moving?wave.Progress(i,j):0;
         x=GridX(i)+(GridX(j)-GridX(i))*p;
         y=GridY(i)+(GridY(j)-GridY(i))*p;
         row+=(j/6-i/6)*p;
      }
      result.Add(new Marker(layout.Box(x,y,20+row*3),prize[i],uncertain[i]));
   }
   State=!closed?"Remembering prizes":moving?"Following the shuffle":"Holding positions";
   return result;
 }
}
}
