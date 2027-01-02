using System;
using FateInHand.Core;
namespace FateInHand.Play {
 public enum LightShape { Glow, Pearl, Star, Fog, Ring, Rune, Edge, Flame, Drop, Link, Rim, Core, Spiral, Corona, Tongue, Cinder, Lens, Disk, Stream }
 public static class LightArt {
  public const int Size=128;
  public static int Resolution(LightShape s)=>s==LightShape.Lens||s==LightShape.Disk?512:s==LightShape.Stream?256:Size;
  public static readonly int[] Colors={0xFF5219,0xFFCA47,0x39DDFF,0xAC65FF,0xB9FA40,0xFAFFFF,0x00E6B6,0x288540,0xF12D0A,0x7471FF,0x09051C,0x392159,0xE6D9FF,0xFD94F4,0xA199DD,0x050315};
  static double Clamp(double x)=>Math.Min(1,Math.Max(0,x));
  static double Bell(double x)=>Math.Exp(-x*x);
  static double Noise(double x,double y)=>Math.Sin(6*x+Math.Sin(y*7))*Math.Cos(7*y+Math.Cos(4*x))+.48*Math.Sin(14*x-12*y+Math.Cos(18*y))+.23*Math.Sin(34*y+24*x);
  // Straight alpha, top row first. Both renderers cache these small masks.
  static readonly byte[][] masks=new byte[Enum.GetValues(typeof(LightShape)).Length][];
  public static byte[] Mask(LightShape shape){
   if(masks[(int)shape]!=null)return masks[(int)shape];
   int size=Resolution(shape);var alpha=new byte[size*size];
   for(int i=0;i<alpha.Length;i++){
    double x=(i%size+.5)*2/size-1,y=(i/size+.5)*2/size-1;
    double r=Math.Sqrt(x*x+y*y),v=0,angle=Math.Atan2(y,x);
    switch(shape){
     case LightShape.Tongue:{
      double h=(1-y)*.5,swirl=x+.26*Math.Sin(9*h+.8)*h+.11*Noise(x*1.7,h*2);
      double field=.54*Math.Sqrt(Clamp(1-y*y))*(1.24-h)-Math.Abs(swirl)+.071*Noise(4*x,3*y);
      v=Clamp(.45+field*10)*Clamp((1-r)*8);break;
     }
     case LightShape.Cinder:{
      double hash=Math.Sin(71.3*i+5.1)*43113.48;
      double flake=hash-Math.Floor(hash);
      double f=Noise(x,y)+.68*Noise(x*3,y*3)+.35*Noise(8*x,8*y);
      v=Clamp((1-r)*5)*Clamp((.53-r+.25*f+.5*flake)*2.3);break;
     }
     case LightShape.Lens:{
      // Project the back of the disk above and below the photon ring.
      double radius=r*1.66,off=radius-1-.024*Math.Sin(angle);
      double grain=.65+.21*Math.Sin(173*off+3*Math.Cos(angle*4))+.14*Math.Sin(313*off+Math.Cos(angle*9));
      v=Clamp(65*(off+.025))*(Bell(off*35)+grain*(Bell(off*5.8)+.4*Bell(off*3.2)))*Clamp(10*(1-r));break;
     }
     case LightShape.Disk:{
      double t=Math.Abs(x),line=y-.028*Math.Cos(4*x);
      double bandWidth=.036+.065*Bell((t-.4)*7)+.019*Bell(4*x);
      double warp=line/bandWidth+.09*Noise(3*x,y);
      double filaments=.65+.18*Math.Cos(21*warp+x*9)+.17*Math.Cos(44*warp-x*5);
      v=(Bell(warp*3)+filaments*Bell(warp)+.2*Bell(warp*.44))*Clamp((1-t)*2.4);break;
     }
     case LightShape.Stream:{
      double strand=y+.21*Math.Sin(x*3+y*2)+.055*Noise(1.3*x,2*y);
      v=Clamp((1-r)*4)*Bell(strand*1.7)*Clamp(.5+.4*Noise(x,4*strand)+.18*Noise(1.3*x,9*strand)+.1*Noise(3*x,16*y));break;
     }
     case LightShape.Glow:v=Bell(2*r)*Clamp(6*(1-r));break;
     case LightShape.Pearl:v=Bell(2.8*r)+.65*Bell(6*r)+.26*Bell(1.8*r);break;
     case LightShape.Star:
      v=Bell(4*r)+Math.Pow(Clamp(1-r),1.6)*(Bell(y*34)+Bell(x*34));break;
     case LightShape.Fog:
      double noise=Noise(x,y);
      v=Clamp(1-r)*Clamp(.61+.38*noise+.22*Noise(x*2,y*2));break;
     case LightShape.Ring:v=Bell((r-.79)*42)+.32*Bell((r-.79)*11);break;
     case LightShape.Rune:
      v=.8*Bell((r-.83)*56)+.7*Bell((r-.66)*55)+Bell((r-.75)*17)*Math.Pow(Math.Cos(12*angle),18)
       +.7*Bell((r-.55-.09*Math.Cos(6*angle))*46)+.3*Bell((r-.71)*8);break;
     case LightShape.Edge:
      double d=(y-.89*x*x+.35)/(.025+.23*(1-x*x));
      v=(Bell(d*1.6)+.36*Bell(d*.49))*Clamp((1-Math.Abs(x))*6);break;
     case LightShape.Flame:
      double flow=Noise(x+1,y*.7),width=.31+.19*x+.065*flow;
      v=Bell((y+.07*flow)/width)*Clamp((1-Math.Abs(x))*4)*Clamp(.86+.25*flow);break;
     case LightShape.Link:
     case LightShape.Rim:
      double q=Math.Max(0,Math.Abs(x)-.355);
      double band=Math.Sqrt(q*q+y*y*.34);
      v=shape==LightShape.Rim?Clamp((.595-band)*37)*Clamp((band-.14)*38):
       Clamp((.499-band)*47)*Clamp((band-.244)*47)*Clamp(.8-.32*y+.22*Math.Cos(15*band));
      break;
     case LightShape.Core:v=Clamp((.88-r)*35);break;
     case LightShape.Corona:
      v=Bell((r-.73)*29)+.56*Bell((r-.73)*8)+.16*Bell((r-.84)*10);break;
     case LightShape.Spiral:
      double phase=angle+4.8*r+.05*Noise(x,y);
      double streak=.57*Bell(2.6*Math.Sin(phase))+.43*Bell(4*Math.Sin(3*phase+1.2))+.26*Bell(6*Math.Sin(5*phase));
      v=Clamp((1-r)*4)*Clamp((r-.14)*8)*(.17+streak)*(.9+.15*Noise(x*2,y*2));break;
     case LightShape.Drop:
      v=.64*Bell((r-.55)*13)+.38*Bell(1.8*r)+Bell(10*(x+.22))*Bell(14*(y+.3));break;
    }
    alpha[i]=(byte)(255*Clamp(v));
   }
   return masks[(int)shape]=alpha;
  }
 }
 public partial class Table {
  struct LightPoint {public Pt position;public int color;public float radius,stretch;}
  readonly LightPoint[] motes=new LightPoint[144];
  int moteCount;
  void Dot(int color,float x,float y,float z,float r,float stretch=1){
   if(r<=.01f||moteCount==motes.Length)return;
   motes[moteCount++]=new LightPoint{position=new Pt(x,y,z),color=color,radius=r,stretch=stretch};
  }
  // Resolve projection only at paint time so the pan and the world anchors stay in sync.
  void PaintLight(){
   if(Holding||progress<=0||progress>=1)return;
   float s=progress,after=Unit((s-Beat.Contact)/(1-Beat.Contact)),pulse=Sin(s*Math.PI);
   Fx kind=beat.kind;
   Pt dest=to[beat.b],src=to[beat.a];
   float X(Pt p)=>640+(p.x-cam.x)*cam.zoom;
   float Y(Pt p)=>360+(.6f*(p.z-cam.z)-.8f*p.y)*cam.zoom;
   float x=X(dest),y=Y(dest),z=cam.zoom,cy=y-34*z;
   int dir=dest.x>=src.x?1:-1;
   void Mark(LightShape shape,int color,float px,float py,float w,float h,float opacity,float degrees=0){
    if(opacity<.012f||w<=0||h<=0)return;
    g.Light(shape,color,px,py,w*z,h*z,Unit(opacity),degrees);
   }
   void Halo(int color,float px,float py,float size,float a)=>Mark(LightShape.Glow,color,px,py,size,size,a);
   void Star(int color,float px,float py,float size,float a,float spin=0)=>Mark(LightShape.Star,color,px,py,size,size,a,spin);
   void Circle(int color,float px,float py,float size,float a)=>Mark(LightShape.Ring,color,px,py,size,size*.43f,a);
   bool poison=kind==Fx.Poison||kind==Fx.Collapse||kind==Fx.Cleanse;
   bool gel=kind==Fx.Rebirth;
   int tint=poison?4:gel?6:kind==Fx.Silence?3:kind==Fx.Bolt||kind==Fx.Pull||kind==Fx.Bounce?2:kind==Fx.Blade?5:0;
   if(kind==Fx.Poison&&beat.failed)x+=38*z;
   if(kind==Fx.Breath){
    var caster=sky.pawns[beat.a];if(caster==null)return;
    var mouth=roster[beat.a]==Hero.Mimic?Sky.GelBreathOrigin(caster):Sky.DragonMouth(caster);
    float mx=X(mouth),my=Y(mouth),tx=x+(beat.failed?dir*44*z:0),ty=cy-(beat.failed?60*z:0);
    float angle=(float)(Math.Atan2(ty-my,tx-mx)*180/Math.PI);
    float distance=(float)Math.Sqrt((tx-mx)*(tx-mx)+(ty-my)*(ty-my))/z;
    float charge=Unit(s/.26f)*Unit((.69f-s)/.08f);
    Halo(0,mx,my,52,charge*.68f);Star(1,mx,my,28,charge,s*95);
    // Advect incandescent gas from the animated jaw to the contact point.
    for(int j=0;j<30;j++){
     float u=(s-.31f-j*.011f)/(Beat.Contact-.31f);
     if(u<0||u>1.17f)continue;
     float w=(10+u*43)*(1+.19f*Sin(j*4+s*26));
     float px=mx+(tx-mx)*u,py=my+(ty-my)*u+Sin(u*11+j*3)*u*8*z;
     float power=Unit((1.17f-u)*4)*Unit((s-.31f)*32);
     float spin=j*137+s*288;
     Mark(LightShape.Glow,u<.26f?9:0,px,py,w*2,w*2,power*.63f);
     Mark(LightShape.Cinder,u<.23f?2:u<.56f?1:0,px,py,w*1.43f,w*1.43f,power*.86f,spin);
     Mark(LightShape.Cinder,u<.57f?5:1,px,py,w*.89f,w*.85f,power*(1-.56f*u),-spin);
    }
    float jet=Window(s,.31f,.39f,.59f,.73f);
    float reach=Unit((s-.31f)/(Beat.Contact-.31f));
    Mark(LightShape.Flame,5,mx+(tx-mx)*reach*.31f,my+(ty-my)*reach*.31f,distance*reach*.75f,26,jet,angle);
    for(int j=0;j<39;j++){
     float u=(s-.31f-j*.008f)/.28f;
     if(u<=0||u>=1)continue;
     float spread=(j%8+1)*4*u;
     Mark(LightShape.Flame,j%3==0?5:1,mx+(tx-mx)*u+Cos(j*2.4)*spread*z,
      my+(ty-my)*u+Sin(j*2.4)*spread*z,7+j%4*3,3,Sin(u*Math.PI),angle+26*Sin(j));
    }
    return;
   }
   if(kind==Fx.Poison&&after>0){
    float flash=Window(after,0,.07f,.12f,.48f);
    Halo(beat.failed?5:4,x,y-42*z,78,.83f*flash);
    Star(5,x,y-42*z,44,.91f*flash,s*194);
    if(beat.failed)return;
   }
   if(poison){
    float life=kind==Fx.Poison?after:s;
    float a=Sin(life*Math.PI);
    for(int i=0;i<10;i++){
     float dx=Cos(i*2.4+life*.8)*(20+life*25);
     float dy=life*(22+i%4*10)+Sin(i*4.3)*9;
     float w=37+life*38+i%3*10;
     Mark(LightShape.Fog,i%3==0?4:7,x+dx*z,y-(10+dy)*z,w,w,a*.64f,i*78+life*49);
     Mark(LightShape.Drop,4,x+dx*1.13f*z,y-(15+dy*1.3f)*z,5+i%4*2,5+i%4*2,a*.93f);
    }
    Circle(4,x,y,61+life*65,a*.85f);
   }
   if(kind==Fx.Silence){
    float a=Window(s,0,.19f,.76f,1);
    Mark(LightShape.Rune,3,x,y,124,72,a);
    foreach(var tip in chainTips){
     float intensity=Window(s,.08f,.18f,.66f,.80f);
     Halo(3,X(tip),Y(tip),21,intensity*.75f);
     Star(12,X(tip),Y(tip),11,intensity,s*200);
    }
    Circle(12,x,y,119,a);
    for(int i=-1;i<=1;i+=2)Star(12,x+i*40*z,y,23,a,s*80);
    return;
   }
   if(kind==Fx.Pull){StarInfall(s);return;}
   if(kind==Fx.Copy){
    float gather=Window(s,.43f,.75f,.8f,1);
    float sx=X(src),sy=Y(src)-37*z;
    float dx=sx-x,dy=sy-cy,angle=(float)(Math.Atan2(dy,dx)*180/Math.PI);
    float peel=Window(s,0,.17f,.42f,.72f);
    Halo(6,sx,sy,147,peel*.38f);
    for(int i=0;i<11;i++){
     float u=Unit((s-.13f-i*.031f)/.48f);
     float t=u*u;
     float spread=Sin(i*4.2)*47*(1-t)*z;
     float px=x+dx*(1-t)+spread*Sin(angle*Math.PI/180);
     float py=cy+dy*(1-t)-spread*Cos(angle*Math.PI/180)-16*z*Sin(t*Math.PI);
     Mark(LightShape.Stream,i%3==0?5:6,px,py,32+t*65,7+11*(1-t),.58f*Sin(u*Math.PI),angle);
    }
    float focus=Window(s,.24f,.49f,.84f,.97f);
    float reach=Math.Min(108,(float)Math.Sqrt(dx*dx+dy*dy)*.29f/z);
    for(int j=0;j<6;j++){
     float u=j/6f;
     float dist=reach*u*z;
     float px=x+dist*Cos(angle*Math.PI/180),py=cy+dist*Sin(angle*Math.PI/180)-5*u*z;
     Mark(LightShape.Glow,j<2?5:2,px,py,reach*.85f,9+u*36,focus*(1-u)*.85f,angle);
    }
    Halo(10,x,cy,52,focus*.65f);
    Halo(2,x,cy,93,focus*.69f);
    Mark(LightShape.Star,5,x,cy,83,43,focus,angle);
    Halo(beat.failed?0:6,x,cy,53,gather);
    Mark(LightShape.Pearl,5,x,cy,28,20,focus,angle);
    Circle(6,x,y,131*(1-gather)+27,gather*.8f);
    return;
   }
   if(kind==Fx.Transform){
    Ascension(x,cy,s,z,game.d.Fighters[beat.a].Form);
    return;
   }
   if(kind==Fx.Death&&roster[beat.a]==Hero.Mimic){
    float t=Unit((s-.2f)/.8f);
    Circle(6,x,y,60+56*t,Sin(t*Math.PI)*.77f);
    for(int j=0;j<8;j++){
     float h=Sin(t*Math.PI);
     Mark(LightShape.Drop,2,x+z*Cos(j*2.4f)*t*45,y-z*(6+h*(13+j%3*7)),13,14,h);
    }
   }
   if(gel){
    float size=kind==Fx.Rebirth?115-44*s:92+26*pulse;
    Mark(LightShape.Rune,tint,x,y,size,size*.47f,pulse*.94f);
    Halo(tint,x,cy,98,pulse*.34f);
    if(kind==Fx.Transform||kind==Fx.Rebirth){
     float p=Unit((s-.32f)/.46f),a=Sin(p*Math.PI);
     Mark(LightShape.Glow,tint,x,cy,67,156,a*.77f);
     Star(5,x,cy,66,a*.93f,s*52);
     Circle(tint,x,y,42+p*105,a);
    }
    if(gel)for(int i=0;i<10;i++){
     float u=(s*1.42f+i*.139f)%1,r=(1-u)*40+6;
     Mark(LightShape.Drop,i%3==0?5:6,x+z*r*Cos(i*2.4+s*3),y-z*(6+u*53),9+i%4*3,9+i%4*3,Sin(u*Math.PI)*pulse);
    }
   }
   if((kind==Fx.Claw||kind==Fx.Blade)&&s>.26f&&s<.73f){
    float u=(s-.26f)/.47f,alpha=Sin(u*Math.PI);
    for(int j=0;j<(kind==Fx.Claw?3:1);j++){
     float px=x+z*dir*((u-.68f)*61-j*5),py=cy+z*((u-.55f)*36+j*5);
     float angle=dir*(14+u*45);
     Mark(LightShape.Edge,kind==Fx.Claw?0:2,px,py,105,33,alpha*.9f,angle);
     Mark(LightShape.Edge,kind==Fx.Claw?1:5,px,py,101,17,alpha,angle);
    }
   }
   for(int j=0;j<moteCount;j++){
    var m=motes[j];float px=X(m.position),py=Y(m.position),r=m.radius;

    if(kind==Fx.Bolt&&r>=8){
     Halo(9,px,py,58,.86f);Halo(2,px,py,36,.88f);
     Star(5,px,py,41,.99f,90*s);
     Mark(LightShape.Ring,2,px,py,27,13,.92f,dir*(s*230-64));
    }
    int color=kind==Fx.Copy?(j%2==0?6:2):m.color;
    bool spell=kind==Fx.Transform;
    float size=r*(spell?2.1f:kind==Fx.Breath||kind==Fx.Blade?2.2f:2.85f);
    Mark(j%5==0?LightShape.Star:LightShape.Pearl,color,px,py,size,size*m.stretch,spell?.72f:.92f,spell?0:j*37+s*80);
   }
   if(beat.Attack&&!beat.failed&&after>0){
    float a=Unit(after*19)*Unit((.61f-after)*2.25f);
    if(kind==Fx.Bounce){
     Circle(6,x,y,54+after*98,a);
     for(int i=0;i<7;i++){
      float p=Unit(after*1.5f),w=7+i%3*4;
      Mark(LightShape.Drop,6,x+Cos(i*2.4)*z*(19+p*26),cy+z*(23-Sin(p*Math.PI)*(22+i%4*9)),w,w,a);
     }
    }
    Halo(tint,x,cy,78,a*.49f);
    Star(5,x,cy,51,a,-21+after*75);
    Mark(LightShape.Ring,tint,x,cy,22+after*91,22+after*91,a*.68f);
   }
  }
 }
}
