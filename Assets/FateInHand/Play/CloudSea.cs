using System;
namespace FateInHand.Play {
 // Periodic value noise. Both renderers reuse one BGRA tile, scrolling only the UV origin.
 public static class CloudSea {
  public const int W=512,H=160;
  static double Smooth(double a)=>a*a*(3-2*a);
  static double Sat(double v)=>Math.Max(0,Math.Min(1,v));
  public static byte[] Pixels(){
   var a=new double[H,W];var rng=new Random(864);
   for(int step=64;step>=8;step/=2){
    int cols=W/step;
    var grid=new double[H/step+2,cols+1];
    for(int j=0;j<grid.GetLength(0);j++){
     for(int i=0;i<cols;i++)grid[j,i]=rng.NextDouble()-.5;
     grid[j,cols]=grid[j,0];
    }
    for(int y=0;y<H;y++)for(int x=0;x<W;x++){
     int u=x/step,v=y/step;
     double f=Smooth(x%step/(double)step),g=Smooth(y%step/(double)step);
     double Row(int k)=>grid[k,u]*(1-f)+grid[k,u+1]*f;
     a[y,x]+=(Row(v)*(1-g)+Row(v+1)*g)*Math.Pow(step/64.0,1.02);
    }
   }
   byte[] result=new byte[W*H*4];
   for(int y=0;y<H;y++)for(int x=0;x<W;x++){
    double d=a[y,x],edge=Smooth(Sat(Math.Min(y,H-1-y)/32.0));
    double rim=Smooth(Sat((d-a[Math.Max(0,y-7),(x+W-3)%W])*3+.25));
    int i=(y*W+x)*4;
    result[i]=(byte)(162+63*rim);result[i+1]=(byte)(70+117*rim);
    result[i+2]=(byte)(65+190*rim);result[i+3]=(byte)(107*edge*Smooth(Sat(.42+d*1.6)));
   }
   return result;
  }
 }
}
