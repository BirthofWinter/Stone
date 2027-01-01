using System;
using System.Collections.Generic;
using FateInHand.Core;

namespace FateInHand.Play {
 // Shared world coordinates and indexed surfaces. No simulation state is advanced by rendering.
 public sealed class MagicMesh {
  public readonly int rgb;
  public readonly byte opacity;
  public readonly List<Pt> points=new List<Pt>();
  public readonly List<int> indices=new List<int>();
  public readonly int surface;
  public readonly List<Pt> uv=new List<Pt>();
  public MagicMesh(int color,byte alpha,int surfaceId=0,bool fixedTopology=false){rgb=color;opacity=alpha;surface=surfaceId;FixedTopology=surfaceId!=0||fixedTopology;}
  // The last vertex repeats the first at u=1. This keeps the UV seam out of the triangles.
  public void Strip(int segments,float v,Func<float,Pt> point){
   int start=points.Count;
   for(int i=0;i<=segments;i++){
    float u=(float)i/segments;
    points.Add(point(u));uv.Add(new Pt(u,v,0));
    if(i==0||v<=0)continue;
    int b=start+i,a=b-1-segments;
    indices.Add(a-1);indices.Add(a);indices.Add(b);
    indices.Add(a-1);indices.Add(b);indices.Add(b-1);
   }
  }
  // Straight RGBA, periodic in longitude. Compute once per material.
  public const int Side=256;
  public int burn;
  public readonly bool FixedTopology;
  public bool orbital;
  public float orbitScale;
  public Pt orbitCenter;
  public bool Visible=>points.Count>0&&(!orbital||orbitScale>0);
  public bool Fire=>surface==1||surface==2;
  byte[] baseMap,renderMap;
  readonly static byte[] burnout=MakeThresholds();
  // Longitude wraps around the vortex. Dense hot veins survive longer than smoke.
  static byte[] MakeThresholds(){
   var map=new byte[Side*Side];
   double Wave(double a)=>Math.Sin(2*Math.PI*a);
   for(int y=0;y<Side;y++)for(int x=0;x<Side;x++){
    double u=x/(Side-1d),v=y/(Side-1d);
    double curl=Wave(5*u+3*v)+.54*Wave(11*u-9*v)+.26*Wave(28*u+21*v)+.15*Wave(57*u-39*v);
    double h=v+.014*curl;
    double phase=2.35*h+.48*h*h+u+.022*Wave(2*u+3*v);
    double noise=.19*Wave(phase)+.1*curl+.11*Wave(19*u-8*v+curl*.31)
      +.077*Wave(39*u+22*v)+.065*Wave(83*u-65*v);
    map[y*Side+x]=(byte)(255*Math.Min(1,Math.Max(0,.4+.18*v+noise)));
   }
   return map;
  }
  public static float Lifetime(int x,int y)=>burnout[y*Side+x]/255f;
  public byte[] Texture(bool bgra=false){
   if(baseMap==null){baseMap=Generate();renderMap=new byte[baseMap.Length];}
   for(int i=0;i<baseMap.Length;i+=4){
    int r=baseMap[i],g=baseMap[i+1],b=baseMap[i+2],a=baseMap[i+3];
    if(Fire&&burn>0){
     int left=burnout[i/4]+35-burn;
     int heat=Math.Max(0,36-Math.Abs(left-23));
     a=a*Math.Max(0,Math.Min(32,left))/32;
     r=Math.Min(255,r+heat*7);g=Math.Min(255,g+heat*4);b=Math.Min(255,b+heat);
    }
    renderMap[i]=(byte)(bgra?b:r);renderMap[i+1]=(byte)g;
    renderMap[i+2]=(byte)(bgra?r:b);renderMap[i+3]=(byte)a;
   }
   return renderMap;
  }
  byte[] Generate(){
   int n=Side;
   var pixels=new byte[n*n*4];
   double Sat(double v)=>Math.Min(1,Math.Max(0,v));
   double Wave(double x)=>Math.Sin(x*2*Math.PI);
   for(int j=0;j<n;j++)for(int i=0;i<n;i++){
    double u=(double)i/(n-1),v=(double)j/(n-1);
    double noise=Wave(5*u+v*3)+.54*Wave(11*u-v*9)+.26*Wave(28*u+v*21)+.15*Wave(57*u-39*v);
    double r,g,b,a;
    if(surface<=2){
     double h=v+.014*noise;
     double pitch=2.35*h+.48*h*h+u+.022*Wave(2*u+3*v);
     double heat=Sat(.42+.36*Wave(pitch)+.15*Wave(pitch*3+.18*noise)+.11*Wave(pitch*7+.09*noise)+.15*noise);
     double core=Sat(2.5*heat-1.33);
     r=.105+.89*Sat(heat*1.49);g=.016+.15*heat+.8*core;b=.013+.043*heat+.57*Math.Pow(core,4);
     if(surface==2){g+=.23*heat;b+=.13*core;}
     a=Sat((1-h+.05*noise)*5.1)*Sat(18*v)*Sat(.79+.28*noise+.57*heat);
    }else{
     double f=v+.009*noise+.013*Wave(3*u+v*6);
     double thread=.85*Wave(34*f+.1*noise)+.32*Wave(67*f+u*4);
     double heat=Sat(1.1-1.22*v+.23*thread+.11*noise+.16*Wave(3*u+v));
     r=.68+.32*heat;g=.18+.81*heat;b=.08+.89*heat*heat;
     a=Sat((1-v)*2.2)*Sat(v*52)*Sat(.58+.55*heat+.19*thread);
    }
    int k=4*(i+j*n);
    pixels[k]=(byte)(255*Sat(r));pixels[k+1]=(byte)(255*Sat(g));
    pixels[k+2]=(byte)(255*Sat(b));pixels[k+3]=(byte)(255*Sat(a));
   }
   return pixels;
  }
  public void Clear(){if(orbital){orbitScale=0;return;}points.Clear();indices.Clear();uv.Clear();}
  public void Join(int n){
   int i=points.Count-2*n;
   for(int j=0;j<n;j++){
    int a=i+j,b=i+(j+1)%n;
    indices.Add(a);indices.Add(b);indices.Add(b+n);
    indices.Add(a);indices.Add(b+n);indices.Add(a+n);
   }
  }
 }
 public partial class Table {
  public readonly MagicMesh[] magic={
   new MagicMesh(0x15102F,255),new MagicMesh(0x7655CD,255),new MagicMesh(0xEAE4FF,255),
   new MagicMesh(0x05021A,255,fixedTopology:true),new MagicMesh(0x7035E5,214),new MagicMesh(0xE586FF,224),
   new MagicMesh(0x46DFFF,235),new MagicMesh(0xFFF7C5,245),new MagicMesh(0xFF570B,225),
   new MagicMesh(0xFFBF14,245),new MagicMesh(0xFF3806,103),new MagicMesh(0xFFE136,145),
   new MagicMesh(0x047D92,210),new MagicMesh(0x00EDCC,238),new MagicMesh(0xB2FFFF,224),
   new MagicMesh(0xA2F849,135),new MagicMesh(0x884EFF,84),
   new MagicMesh(0xFFFDFB,254,1),new MagicMesh(0xFFFEFC,254,2),
   new MagicMesh(0xFFFCFB,254,3),new MagicMesh(0xFFE8C3,235),new MagicMesh(0xFFA341,222)
  };
  public float shock;
  public float ShakeX=>shock*Sin(now*.111)*5/cam.zoom;
  float pullZ;
  public float ShakeZ=>pullZ+shock*Cos(now*.083)*7/cam.zoom;
  static Pt Plus(Pt a,Pt b)=>new Pt(a.x+b.x,a.y+b.y,a.z+b.z);
  static Pt Times(Pt a,float f)=>new Pt(a.x*f,a.y*f,a.z*f);
  static Pt Along(Pt a,Pt b,float u)=>Plus(Times(a,1-u),Times(b,u));
  static Pt Crossed(Pt a,Pt b)=>new Pt(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
  static Pt Normalized(Pt a)=>Times(a,1/(float)Math.Sqrt(.000001+a.x*a.x+a.y*a.y+a.z*a.z));
  static Pt Offset(Pt p,float x,float y,float z)=>new Pt(p.x+x,p.y+y,p.z+z);
  static float Ease(float t){t=Unit(t);return t*t*(3-2*t);}
  static float Window(float t,float a,float b,float c,float d)=>Ease((t-a)/(b-a))*Ease((d-t)/(d-c));
  // A swept polygonal tube with parallel transported cross sections.
  void Tube(int id,int steps,int sides,float radius,Func<float,Pt> path,bool tapered=false){
   if(radius<.018f)return;
   MagicMesh m=magic[id];Pt p=path(0),axis=new Pt(0,1,0),tangent=new Pt();
   for(int i=0;i<=steps;i++){
    float u=(float)i/steps;
    Pt next=i<steps?path((i+1f)/steps):p;
    if(i<steps)tangent=Normalized(Plus(next,Times(p,-1)));
    if(i==0&&Math.Abs(tangent.y)>.9f)axis=new Pt(0,0,1);
    Pt side=Normalized(Crossed(tangent,axis));axis=Normalized(Crossed(side,tangent));
    float w=radius*(tapered?.03f+.97f*Sin(u*Math.PI):1);
    for(int j=0;j<sides;j++){
     double a=j*tau/sides;
     m.points.Add(Plus(p,Plus(Times(side,w*Cos(a)),Times(axis,w*Sin(a)))));
    }
    if(i>0)m.Join(sides);
    p=next;
   }
  }
  void Sphere(int id,Pt p,float r,int n){
   MagicMesh m=magic[id];
   // A spark is subpixel at board scale. Give it one camera-facing diamond, including at zoom.
   if(n==3){
    int k=m.points.Count;
    m.points.Add(Offset(p,-r,0,0));m.points.Add(Offset(p,0,r,-.75f*r));
    m.points.Add(Offset(p,r,0,0));m.points.Add(Offset(p,0,-r,.75f*r));
    m.indices.Add(k);m.indices.Add(k+1);m.indices.Add(k+2);
    m.indices.Add(k);m.indices.Add(k+2);m.indices.Add(k+3);return;
   }
   for(int i=0;i<=n;i++){
    double b=Math.PI*i/n;
    for(int j=0;j<2*n;j++){
     double a=Math.PI*j/n;
     m.points.Add(Offset(p,r*Sin(b)*Cos(a),r*Cos(b),r*Sin(b)*Sin(a)));
    }
    if(i>0)m.Join(2*n);
   }
  }
  // A single angular clock carries the leading flames, helix and cooling particles.
  static double Spin(float s)=>tau*(5.45*s-1.85*s*s);
  void FireShell(Pt p,float s,bool gold){
   float rise=Ease((s-.064f)/.174f),fade=Unit((s-.316f)/.138f);
   float life=Window(s,0,.108f,.435f,.59f);
   if(life<=0)return;
   pullZ=Window(s,0,.2f,.34f,.55f)*Math.Min(0,cam.Y(p.y,p.z)-205)/(.6f*cam.zoom);
   double spin=Spin(s);
   var column=magic[gold?18:17];
   column.burn=(int)(fade*291);
   // The surface burns through in texture space. Its sectors never collapse into ribbons.
   for(int arm=0;arm<3;arm++){
    float start=Ease((s-arm*.009f)/.055f);
    if(start<=0||fade>=1)continue;
    for(int j=0;j<=40;j++){
     float v=j/40f;
     float join=Ease((s-.094f-v*.065f)/.079f);
     float peel=fade*fade;
     float width=.25f+.75f*join;
     float height=(gold?156:132)*rise+(1-rise)*(25+arm*6);
     column.Strip(18,v,u=>{
      float taper=1-(1-join)*v*.83f;
      double local=(u-.5)*width*taper;
      double trail=(1-join)*(.92*v+1.3*local*local)+.19*peel*v;
      double b=spin+tau*(arm+local)/3-trail+.083*Sin(13*v+22*s);
      float r=30+20*v*v+23*Ease(1-v*5)+3*Sin(3*b+v*16)+2*Sin(b*6-v*21);
      r=r*rise+(1-rise)*(42-7*v)+peel*5;
        r+=rise*(2.3f*Sin(b*7-v*28+s*64)+1.4f*Sin(b*11+v*45-s*42));
      float h=height*v*start+peel*22+fade*8;
      h+=v*rise*(5*Sin(b*3+v*9)+3*Sin(5*b+s*31))+.57f*r*Sin(b)*Ease(v*6)*rise;
      return Offset(p,r*Cos(b)+7*v*Sin(11*s+v*6),h,r*Sin(b));
     });
     // Keep the texture phase continuous across all three sectors.
     for(int k=0;k<=18;k++){
      int n=column.uv.Count-19+k;
      column.uv[n]=new Pt((arm+k/18f)/3,v+.013f*Sin(v*22+s*58+tau*(arm+k/18f)),0);
     }
    }
   }
   // Release a rotating ember at the same longitude and height as each burning patch.
   if(s>.316f)for(int j=0;j<480;j++){
    int x=(j*137+19)%255,y=6+(j*79+j/7*31)%235;
    float start=.316f+.138f*(35+255*MagicMesh.Lifetime(x,y))/291;
    float t=(s-start)/(.061f+.056f*(j%11)/10);
    if(t<0||t>=1)continue;
    float v=y/255f;
    double b=spin+tau*(x/255f-1f/6)-t*t*(.23+j%6*.073)+.08*Sin(v*13+22*s);
    float r=30+20*v*v+23*Ease(1-v*5)+t*(7+j%14)+3*Sin(b*3+v*16);
    float h=(gold?156:132)*v+.57f*r*Sin(b)*Ease(v*6)+t*(29+j%32)+fade*12;
    var pos=Offset(p,r*Cos(b)+7*v*Sin(11*s+v*6),h,r*Sin(b));
    float size=(.72f+j%9*.16f)*(1-t*t);
    Sphere(t<.25f?7:t<.65f?9:8,pos,size,3);
   }
   for(int j=0;j<69;j++){
    float u=(Math.Min(.34f,s)*2.2f+j*.618f)%1;
    float drift=Unit((s-.33f)/.26f);
    double b=spin+(j%3)*tau/3-u*(.82+rise*2.6)+Sin(j*23)*(.28+rise);
    float r=42+Sin(j*4.8)*8+drift*(j%17);
    float h=u*(17+98*rise)+drift*(22+j%43);
    Sphere(j%3==0?7:9,Offset(p,r*Cos(b),h,r*Sin(b)),life*(.48f+j%5*.28f),3);
   }
  }
  float Horizon(float s)=>Window(s,0,.34f,.59f,1)*Sky.Radius(roster.Length)*1.09f;
  void Singularity(Pt p,float s){
   float radius=Horizon(s);
   if(radius<=0)return;
   // Keep the horizon between the combat banner and the action bar without changing the player's zoom.
   pullZ=Window(s,0,.34f,.59f,1)*(cam.Y(18,p.z)-270)/(.6f*cam.zoom);
   // Move the whole system along the viewing axis so bridges cannot penetrate the horizon.
   p=Offset(p,0,18+radius*1.44f,radius*1.92f);
   // Build the spherical core and its circular light rings once, then move them as a unit.
   if(!magic[3].orbital){
    Sphere(3,new Pt(),1,28);
    for(int j=0;j<8;j++){
     float scale=1.012f+.02f*j;
     Tube(20+j%2,72,3,.009f,u=>{
      double b=tau*u;
      float d=scale+.009f*Sin(5*b+j);
      return new Pt(d*Cos(b),d*Sin(b)*.8f-.036f,-d*Sin(b)*.6f-.048f);
     });
    }
   }
   void Locate(MagicMesh m){m.orbital=true;m.orbitScale=radius;m.orbitCenter=p;}
   Locate(magic[3]);Locate(magic[20]);Locate(magic[21]);
   // Camera basis: orbital depth is real, the far side curves over the horizon.
   double tilt=.24+.059*Sin(s*6);
   double inclination=.21+.087*Sin(3.14*s);
   float pitch=Sin(inclination),foreshorten=Cos(inclination);
   Pt Orbit(float x,float y,float depth){
    float h=x*Sin(tilt)+y*Cos(tilt);
    return Offset(p,(x*Cos(tilt)-y*Sin(tilt))*radius,(h*.8f+depth*.6f)*radius,(depth*.8f-h*.6f)*radius);
   }
   for(int j=0;j<=32;j++){
    float v=j/32f;
    magic[19].Strip(112,v,u=>{
     double b=tau*(u+.39*s-.076*v);
     float d=1.015f+v*2.32f,x=Cos(b)*d,depth=Sin(b)*d;
     float distortion=.012f*Sin(7*b+8*v)+.009f*Sin(11*b+s*15);
     float curve=(1+.29f*v)*(float)Math.Exp(-.63*x*x);
     float h=-depth*pitch;
     if(depth<0)h+=curve*Ease(-depth*1.72f)*Math.Max(0,1+depth*pitch*.83f);
     depth*=foreshorten;
     return Orbit(x,h+distortion,depth);
    });
   }
  }
  void Threads(Pt a,Pt b,float s){
   float life=Window(s,0,.12f,.76f,1);
   for(int j=0;j<17;j++){
    double phase=j*2.4+s*8;
    Tube(j%5==0?14:12+j%2,42,4,(.64f+j%4*.16f)*life,v=>{
     float u=Ease(s*1.7f)*v+(1-v)*Ease((s-.49f)*1.96f);
     float r=life*(9+j%6*4+9*Sin(v*10+phase));
     double t=phase+v*(j%3+1)*4+2*Sin(v*7+j);
     return Offset(Along(a,b,u),r*Cos(t),r*Sin(t)+18*Sin(u*Math.PI),r*Cos(t*1.63));
    },true);
   }
  }
  public void WarmMagic(){
   foreach(var mask in new[]{LightShape.Glow,LightShape.Pearl,LightShape.Star,LightShape.Fog,LightShape.Ring,
    LightShape.Tongue,LightShape.Flame,LightShape.Core,LightShape.Stream,LightShape.Lens})LightArt.Mask(mask);
   foreach(var m in magic)if(m.surface!=0)m.Texture();
  }
  void WorldMagic(){
   foreach(var m in magic)m.Clear();
   links.Clear();chainTips.Clear();
   pullZ=shock=0;
   if(game==null||Ending)return;
   var active=Holding||RoundIntro?null:beat;
   float s=progress;
   Pt Body(int seat){var actor=sky.pawns[seat];return new Pt(actor.x,actor.y+7,actor.z);}
   for(int i=0;i<sky.pawns.Count;i++){
    var pawn=sky.pawns[i];if(pawn==null||gone[i]||pawn.sx<.03f)continue;
    var f=game.d.Fighters[i];
    bool casting=active!=null&&active.kind==Fx.Silence&&active.b==i;
    if(casting||f.Frozen||f.Marked)BindChains(Body(i),casting?s:1,pawn.sx,roster[i],f.Form,casting);
    if(f.Poisoned&&!(active?.kind==Fx.Poison&&active.b==i&&s<Beat.Contact)){
     for(int j=0;j<7;j++){
      double angle=j*2.4+now*.0017;
      float u=(float)((now*.00061+j*.147)%1);
      Sphere(15,Offset(Body(i),23*Cos(angle),5+42*u,22*Sin(angle)),2.2f*Sin(Math.PI*u),4);
     }
    }
   }
   if(active==null||sky.pawns[active.a]==null||sky.pawns[active.b]==null)return;
   if(active.kind==Fx.Transform){
    bool gold=game.d.Fighters[active.a].Form==Form.Complete;
    FireShell(Body(active.a),s,gold);
    if(gold)shock=Window(s,.49f,.54f,.58f,.88f)*(.91f+.09f*Cos(55*s));
   }
   if(active.kind==Fx.Pull)Singularity(Sky.Island((int)places[active.a],roster.Length),s);
   if(active.kind==Fx.Copy)Threads(Offset(Body(active.a),0,40,0),Offset(Body(active.b),0,33,0),s);
  }
 }
}
