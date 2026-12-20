using System;
using System.Collections.Generic;
namespace ShuffleMemory {
// The six-column board swaps neighboring lids simultaneously. Both sides
// travel along the same line and are frequently seen as one lid at midpoint.
// Score the trajectories from both ends, then find the best disjoint swaps.
internal sealed class SwapWave {
 readonly double[] dx=new double[24],dy=new double[24],distance=new double[24],sorted=new double[24];
 readonly double[,] score=new double[24,24];
 readonly double[] memo=new double[24*128];
 readonly int[] choice=new int[24*128];
 internal readonly int[] Partner=new int[24];
 internal int Aligned {get;private set;}
 internal bool InMotion {get;private set;}
 int frames;
 double travel,peak;
 bool returning;
 internal void Measure(List<Shuffle.Spot> spots){
   Aligned=0;
   for(int i=0;i<24;i++){
     double d=1e6;
     foreach(var spot in spots){
        double u=spot.X-Shuffle.GridX(i),v=spot.Y-Shuffle.GridY(i);
        if(u*u+v*v<d){d=u*u+v*v;dx[i]=u;dy[i]=v;}
     }
     sorted[i]=distance[i]=Math.Sqrt(d);
     if(d<25)Aligned++;
   }
   Array.Sort(sorted);
   // A missing lid is not evidence of motion.
   InMotion=sorted[11]>=6.5&&sorted[7]>=4&&sorted[11]<43;
 }
 internal void Begin(){
   frames=0;returning=false;peak=travel=0;Array.Clear(score,0,score.Length);
   for(int i=0;i<24;i++)Partner[i]=i;
 }
 static bool Neighbor(int i,int j){return Math.Abs(i%6-j%6)<=1&&Math.Abs(i/6-j/6)<=1;}
 static double Length(int i,int j){
   int x=Shuffle.GridX(j)-Shuffle.GridX(i),y=Shuffle.GridY(j)-Shuffle.GridY(i);
   return Math.Sqrt(x*x+y*y);
 }
 internal void Observe(){
   frames++;
   for(int i=0;i<24;i++){
     if(distance[i]>39)continue;
     if(distance[i]<=4)score[i,i]+=.18;
     for(int j=Math.Max(0,i-7);j<=Math.Min(23,i+7);j++){
       if(i==j||!Neighbor(i,j))continue;
       double x=Shuffle.GridX(j)-Shuffle.GridX(i),y=Shuffle.GridY(j)-Shuffle.GridY(i),length=Length(i,j);
       double along=(dx[i]*x+dy[i]*y)/length;
       if(along<4||along>length*.58)continue;
       double across=(dy[i]*x-dx[i]*y)/length;
       double error=across/(2.5+.13*along);
       score[i,j]+=Math.Exp(-.5*error*error)*Math.Min(1,along/9);
     }
   }
   Array.Clear(memo,0,memo.Length);
   Solve(0,0);
   int mask=0;
   for(int i=0;i<24;i++){
     if((mask&1)==0){
       int j=choice[128*i+mask];
       Partner[i]=j;Partner[j]=i;mask|=1<<(j-i);
     }
     mask>>=1;
   }
   double displacement=Math.Min(43,sorted[15]);
   if(peak>=15&&displacement<peak-3)returning=true;
   peak=Math.Max(peak,displacement);
   travel=returning?Math.Max(travel,2*peak-displacement):peak;
 }
 // The longest possible neighbor edge spans seven indices. Only the next
 // seven occupancy bits are needed to solve the remaining grid exactly.
 double Solve(int i,int mask){
   if(i>=24)return 0;
   if((mask&1)!=0)return Solve(i+1,mask>>1);
   int key=128*i+mask;
   if(memo[key]>0)return memo[key]-1;
   double best=-1;
   for(int j=i;j<24&&j<=i+7;j++){
     int bit=1<<(j-i);
     if((mask&bit)!=0||!Neighbor(i,j))continue;
     double value=score[i,j]+(i==j?0:score[j,i])+Solve(i+1,(mask|bit)>>1);
     if(value>best){best=value;choice[key]=j;}
   }
   memo[key]=best+1;return best;
 }
 internal bool Sparse {get{return frames<3;}}
 internal bool Weak(int i,int j){return frames<2||score[i,j]+score[j,i]<frames*.35;}
 internal double Progress(int i,int j){
   if(i==j)return 0;
   double length=Length(i,j);
   double p=Math.Min(1,travel/length);
   // Refine the moving square with the observed end of the path when visible.
   int from=p<.5?i:j,to=p<.5?j:i;
   double u=Shuffle.GridX(to)-Shuffle.GridX(from),v=Shuffle.GridY(to)-Shuffle.GridY(from);
   double q=(dx[from]*u+dy[from]*v)/(length*length);
   if(q>=0&&q<.55&&Math.Abs(dy[from]*u-dx[from]*v)<6*length){
     double observed=p<.5?q:1-q;
     if(Math.Abs(observed-p)<.24)return observed;
   }
   return p;
 }
}
}
