using System;
namespace FateInHand.Play {
 public partial class Table {
  void Link(float x,float y,float width,float height,float turn,float alpha,int color){
   g.Light(LightShape.Rim,10,x,y,width,height,alpha,turn);
   g.Light(LightShape.Link,color,x,y,width,height,alpha,turn);
  }
  void ChainBadge(int x,int y){
   g.Light(LightShape.Glow,3,x,y,28,28,.85f,0);
   for(int d=-1;d<=1;d+=2){
    for(int i=-1;i<=1;i++){
     Link(x+5*i,y+5*i*d,13,i==0?6:9,d*45,1,d==1?14:12);
    }
   }
  }
  void StatusMist(){
   for(int i=0;i<sky.pawns.Count;i++){
    var p=sky.pawns[i];
    if(p==null||gone[i]||!VisibleFighter(i).Poisoned||p.sx<.1f)continue;
    if(!Holding&&beat?.kind==Fx.Poison&&beat.b==i)continue;
    float x=cam.X(p.x),y=cam.Y(p.y+7,p.z-pullZ),z=cam.zoom*p.sx;
    for(int j=0;j<8;j++){
     float t=(float)((now*.00054+j*.135)%1),w=(30+t*26)*z;
     if(t<=0)continue;
     g.Light(LightShape.Fog,j%3==0?4:7,x+Cos(j*2.4+now*.0013)*22*z,y-(7+38*t)*z,w,w,.71f*Sin(t*Math.PI),t*90+j*53);
    }
   }
  }
  void StarInfall(float s){
   float x=FocusX,y=FocusY,a=Window(s,0,.21f,.69f,1);
   float r=Horizon(s)*cam.zoom;
   if(r<1||a<=0)return;
   void L(LightShape shape,int c,float w,float h,float alpha,float deg=0){
    g.Light(shape,c,x,y,w*r,h*r,a*alpha,deg);
   }
   // Bend each ray in two stages. Offset the narrower filaments from the gas stream.
   g.Light(LightShape.Core,15,640,360,1500,880,.29f*a,0);
   for(int i=0;i<32;i++){
    // Two travelling pulses per sector so the opposite side never goes dark.
    int sector=i/2;
    float f=(s*1.56f+sector*.379f+(i%2)*.5f)%1;
    double b=sector*tau/16+.12*Sin(sector*9.1+s*3)+.34*s;
    // Ease in at the perimeter and fade before a stream wraps around.
    float distance=655*(1-Ease(f));
    float alpha=a*Sin(f*Math.PI)*Window(f,0,.10f,.89f,1);
    if(alpha<.01f)continue;
    for(int j=0;j<2;j++){
     float d=distance+148*j;
     double twist=b+.55*Math.Exp(-d/320)+.073*Sin(sector+d/104+s*5);
     float px=x+(r*1.47f+d)*Cos(twist),py=y+(r*1.47f+d)*Sin(twist);
     if(px< -290||px>1570||py< -290||py>1010)continue;
     float angle=(float)(twist*180/Math.PI)-17+14*Sin(i+d/88+s*5);
     g.Light(LightShape.Stream,sector%4==1?13:sector%4==2?9:3,px,py,330,114+i%6*16,alpha*.97f,angle);
     if(j==0){
      g.Light(LightShape.Star,12,px,py,18,9,alpha,angle);
      g.Light(LightShape.Stream,12,px,py,216,62,alpha*.88f,angle+8);

     }
    }
   }
   float tilt=-13.75f-3.38f*Sin(s*6);

   L(LightShape.Lens,1,3.36f,3.36f,.66f,-s*47);
   // Keep the center clear so the near edge reads as an arc.
   float near=Sin(.21+.087*Sin(3.14*s));
   L(LightShape.Lens,5,3.32f,3.32f,.57f,s*42);
   for(int side=-1;side<=1;side+=2){
    g.Light(LightShape.Glow,1,x+side*1.14f*r,y+(.4f*near-side*.27f)*r,1.69f*r,.81f*r,.83f*a,tilt);
    g.Light(LightShape.Glow,5,x+side*1.14f*r,y+(.4f*near-side*.27f)*r,1.13f*r,.49f*r,.92f*a,tilt);
   }
  }
  void Ascension(float x,float y,float s,float z,FateInHand.Core.Form form){
   bool gold=form==FateInHand.Core.Form.Complete;
   y-=.6f*pullZ*z;
   float a=Window(s,0,.2f,.33f,.44f);
   if(a>0){
    g.Light(LightShape.Glow,0,x,y+30*z,151*z,44*z,.78f*a,0);
    double spin=Spin(s);
    float tongues=1-Ease((s-.058f)/.089f);
    for(int arm=0;arm<3;arm++)for(int j=0;j<10;j++){
     double b=spin+arm*tau/3-j*.109;
     float px=x+43*z*Cos(b),py=y+z*(29+23*Sin(b));
     float f=Window(s,0,.038f,.19f,.33f)*(1-j*.096f);
     if(f<=0)continue;
     g.Light(LightShape.Pearl,gold?1:0,px,py,16*z,7*z,f*.65f,0);
     if(tongues<=0)continue;
     float h=z*(14+3*Sin(31*s+arm)-j*1.3f)*Ease(s/.047f);
     if(h<.1f)continue;
     if(j==0)g.Light(LightShape.Glow,8,px,py-h*.35f,31*z,17*z,f*tongues*.68f,0);
     g.Light(LightShape.Tongue,0,px,py-h*.39f,11*z,h,f*tongues*.74f,49*Sin(b));
     g.Light(LightShape.Tongue,1,px,py-h*.32f,5*z,h*.62f,f*tongues*.85f,49*Sin(b));
    }
   }
   float glow=Window(s,.31f,.397f,.435f,.56f);
   if(glow>0)for(int i=0;i<46;i++){
    float u=Unit((s-.29f)/.29f);
    double b=Spin(s)+i%3*tau/3-i%13*.2+.3*Sin(i*3);
    float r=39+u*(8+i%18);
    float px=x+r*z*Cos(b),py=y+z*(27+16*Sin(b)-i%13*7-u*(18+i%43));
    g.Light(LightShape.Pearl,i%3==0?0:1,px,py,6*z,10*z,glow,26*Cos(b));
   }
   if(!gold)return;
   for(int j=0;j<5;j++){
    float u=Unit((s-.48f-j*.062f)/.268f),w=120+u*1940;
    if(u<=0||u>=1)continue;
    g.Light(LightShape.Ring,1,x,y-u*166,w,w*.65f,.57f*Sin(u*Math.PI),0);
    for(int i=0;i<12;i++){
     float f=(i+.5f)/12;
     g.Light(LightShape.Fog,5,f*1280,780-u*880+Sin(i*3.6)*93,216,344,.36f*Sin(u*Math.PI),i*38);
    }
   }
  }
 }
}
