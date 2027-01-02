using System;
using FateInHand.Core;
namespace FateInHand.Play {
 public partial class Table {
  public const int ArrivalMs=4500, FirstRoundMs=ArrivalMs+RoundMs;
  bool arriving,arrivalCue;
  long roarAt;
  float ArrivalTime(int seat)=>Unit((now-since-920-seat*105)/2370f);
  void ArrivalPose(){
   if(!arrivalCue&&now-since>=940&&now-since<2850){Emit("Arrival");arrivalCue=true;}
   for(int i=0;i<sky.pawns.Count;i++){
    var p=sky.pawns[i];if(p==null)continue;
    float u=ArrivalTime(i);
    float appear=Ease((u-.26f)/.31f),land=Ease((u-.29f)/.43f);
    float settle=Window(u,.68f,.73f,.74f,.86f);
    p.sx=p.sz=appear*(1+.024f*settle);p.sy=appear*(1-.047f*settle);
    p.y=to[i].y+58*(1-land);
    p.ringScale=Ease((u-.64f)/.29f);
   }
  }
  void PaintArrival(){
   for(int i=0;i<sky.pawns.Count;i++){
    var p=sky.pawns[i];if(p==null)continue;
    float u=ArrivalTime(i);
    if(u<=0||u>=1)continue;
    float x=cam.X(to[i].x),y=cam.Y(5,to[i].z);
    int color=game.d.Fighters[i].Team==1?2:0;
    float life=Window(u,0,.17f,.66f,1),beam=Window(u,.12f,.33f,.49f,.78f);
    float size=(42+87*Ease(u/.25f))*cam.zoom;
    void Shine(LightShape shape,int tint,float xx,float yy,float w,float h,float alpha,float turn=0){
     if(alpha>.001f&&w>0&&h>0)g.Light(shape,tint,xx,yy,w,h,Unit(alpha),turn);
    }
    Shine(LightShape.Rune,color,x,y,size,size*.56f,life*.89f);
    Shine(LightShape.Ring,5,x,y,size*.83f,size*.47f,life*.65f);
    Shine(LightShape.Glow,color,x,y-85,142,405,beam*.83f);
    for(int j=-2;j<=2;j++){
     float dx=j*(19-8*beam)+4*Sin(9*u+j);
     float h=186+43*Cos(6*u+j*3);
     Shine(LightShape.Glow,j==0?5:color,x+dx,y-h*.48f,16,h*1.38f,beam*.56f);
     Shine(LightShape.Pearl,5,x+dx,y-h*.48f,4,h*1.34f,beam*.38f);
    }
    Shine(LightShape.Star,5,x,y-135+95*Ease((u-.25f)/.43f),68,102,beam*.9f);
    for(int j=0;j<18;j++){
     float a=u*5+j*2.4f,r=size*(.27f+.055f*(j%4));
     float t=Unit((u-.018f*j)/.68f);
     Shine(LightShape.Pearl,j%3==0?5:color,x+Cos(a)*r,y+Sin(a)*r*.54f-t*(66+j%6*18),3,7+j%7,life*Sin(t*Math.PI));
    }
    float pulse=Ease((u-.64f)/.36f);
    Shine(LightShape.Ring,color,x,y,100+100*pulse,57+57*pulse,.85f*Sin(pulse*Math.PI));
   }
   g.Wash(false,.97f*(1-Ease((now-since)/650f)));
  }
  // A single dark-to-light accent at the roar, independent of render rate.
  internal float RoarFlash {
   get{
    if(!voiced||beat==null||beat.kind!=Fx.Transform||Holding||game.d.Fighters[beat.a].Form!=Form.Complete)return 0;
    long t=now-roarAt;
    if(t<0||t>=205)return 0;
    if(t<52)return -.83f;
    return .91f*(1-Ease((t-90)/115f));
   }
  }
 }
}
