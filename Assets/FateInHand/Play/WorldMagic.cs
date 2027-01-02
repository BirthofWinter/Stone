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
  public void PrepareGrid(int segments,int rows,int arms){
   int count=segments*rows*arms*6;
   if(indices.Count==count)return;
   indices.Clear();
   for(int arm=0;arm<arms;arm++)for(int j=1;j<=rows;j++){
    int start=(arm*(rows+1)+j)*(segments+1);
    for(int i=1;i<=segments;i++){
     int b=start+i,a=b-1-segments;
     indices.Add(a-1);indices.Add(a);indices.Add(b);
     indices.Add(a-1);indices.Add(b);indices.Add(b-1);
    }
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
  public static byte[] BurnMask()=>(byte[])burnout.Clone();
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
     double eddy=Wave(17*u+8*v+.45*noise)+.52*Wave(39*u-22*v+.23*noise);
     heat=Sat(heat+.078*eddy+.047*Wave(64*u+51*v+.55*eddy));
     double core=Sat(2.5*heat-1.33);
     r=.105+.89*Sat(heat*1.49);g=.016+.15*heat+.8*core;b=.013+.043*heat+.57*Math.Pow(core,4);
     if(surface==2){g+=.23*heat;b+=.13*core;}
     a=Sat((1-h+.05*noise)*5.1)*Sat(18*v)*Sat(.64+.28*noise+.69*heat+.12*eddy);
    }else if(surface==4){
     // Distorted, broken caustics at the mouth taper into fine stretched fibres.
     double f=u+.008*noise+.014*Wave(3*u-2*v),h=v+.026*noise;
     double tear=Math.Abs(Wave(7*f+.48*Wave(3*h+4*f))+.36*Wave(11*h-9*f+.17*noise));
     double vein=Math.Exp(-tear*tear*65)*Sat(.8+.65*noise+.36*Wave(9*h));
     double thread=Math.Pow(Sat(.5+.5*Wave(42*f+2*v+.08*noise)),6);
     double edge=Sat(vein*(1-v)*1.36+thread*(.23+.54*v)+.08*noise);
     double hot=Sat((v-.68)*3);
     r=.025+edge*.38+hot*.32;g=.13+.8*edge+.43*hot;b=.21+.67*edge+.61*hot;
     a=Sat(v*11)*Sat((1-v)*18)*Sat(.29+.15*noise+.68*edge+.19*hot);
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
  public void Clear(){if(orbital){orbitScale=0;return;}points.Clear();
   if(surface!=3)uv.Clear();
   if(surface==0)indices.Clear();}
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
   new MagicMesh(0xFFFCFB,254,3),new MagicMesh(0xFFE8C3,235),new MagicMesh(0xFFA341,222),
   new MagicMesh(0xB5FFE6,203),new MagicMesh(0x73A51F,219),new MagicMesh(0xE9FF74,237),
   new MagicMesh(0x77D6CF,114),new MagicMesh(0xE8FDFF,239),new MagicMesh(0xFAFFFF,235,4)
  };
  public float shock;
  public bool PullFocus=>magic[3].Visible;
  public float FocusX=>640+(magic[3].orbitCenter.x-cam.x-ShakeX)*cam.zoom;
  public float FocusY=>360+(.6f*(magic[3].orbitCenter.z-cam.z-ShakeZ)-.8f*magic[3].orbitCenter.y)*cam.zoom;
  public float ShakeX=>shock*(14*Sin(now*.061)+4*Sin(now*.103))/cam.zoom;
  float pullZ;
  public float ShakeZ=>pullZ+shock*(19*Cos(now*.074)+6*Sin(now*.042))/cam.zoom;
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
     float height=(gold?156:132)*rise+(1-rise)*(11+arm*3);
     float baseRadius=30+20*v*v+23*Ease(1-v*5),lean=7*v*Sin(11*s+v*6);
     float tip=Ease(v*6),twist=.083f*Sin(13*v+22*s);
     for(int k=0;k<=18;k++){
      float u=k/18f;
      float taper=1-(1-join)*v*.83f;
      double local=(u-.5)*width*taper;
      double trail=(1-join)*(.92*v+1.3*local*local)+.19*peel*v;
      double b=spin+tau*(arm+local)/3-trail+twist;
      float sb=Sin(b),wave=Sin(3*b+v*16);
      float r=baseRadius+3*wave+2*Sin(b*6-v*21);
      r=r*rise+(1-rise)*(42-7*v)+peel*5;
        r+=rise*(2.3f*Sin(b*7-v*28+s*64)+1.4f*Sin(b*11+v*45-s*42));
      float h=height*v*start+peel*22+fade*8;
      h+=v*rise*(5*Sin(b*3+v*9)+3*Sin(5*b+s*31))+.57f*r*sb*tip*rise;
      column.points.Add(Offset(p,r*Cos(b)+lean,h,r*sb));
      float longitude=(arm+u)/3;
      column.uv.Add(new Pt(longitude,v+.013f*Sin(v*22+s*58+tau*longitude),0));
     }
    }
   }
   column.PrepareGrid(18,40,column.points.Count/(41*19));
   // A second, faster current outside the dense column. Stagger each strand's
   // birth and cooling so only short, tapered tongues cross the silhouette.
   float mantle=Window(s,.048f,.19f,.325f,.438f);
   if(mantle>0)for(int j=0;j<27;j++){
    float age=(s*(2.65f+.28f*(j%4))+j*.618034f)%1;
    float weight=mantle*Sin(age*Math.PI);
    double phase=spin*1.18+j*2.4-age*3.1;
    for(int k=0;k<10;k++){
     float t=k/9f,v=age*(.66f+.034f*(j%8))+.144f*t;
     double a=phase-t*(.74+.16*Sin(j*3))+.08*Sin(j+8*t+s*71);
     float r=35+20*v*v+20*Ease(1-v*5)+4*Sin(j+6*t+s*43)+j%8;
     float h=(gold?156:132)*v*rise+.57f*r*Sin(a)*Ease(v*6)*rise;
     var at=Offset(p,r*Cos(a)+7*v*Sin(11*s+v*6),h,r*Sin(a));
     float size=weight*(1-t*.8f)*(2.15f+j%3*.72f);
     Sphere(10,at,size,3);
     if(k<6)Sphere(gold?7:9,at,size*.39f,3);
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
    float u=((s-.09f*Ease((s-.30f)/.21f))*2.2f+j*.618f)%1;
    float drift=Unit((s-.33f)/.26f);
    double b=spin+(j%3)*tau/3-u*(.82+rise*2.6)+Sin(j*23)*(.28+rise);
    float r=42+Sin(j*4.8)*8+drift*(j%17);
    float h=u*(8+107*rise)+drift*(22+j%43);
    Sphere(j%3==0?7:9,Offset(p,r*Cos(b),h,r*Sin(b)),life*Sin(u*Math.PI)*(.55f+j%5*.32f),3);
   }
  }
  float Horizon(float s)=>Window(s,0,.34f,.59f,1)*Sky.Radius(roster.Length)*1.09f;
  static readonly Pt[] diskAxes=DiskAxes(1),wave7=DiskAxes(7),wave11=DiskAxes(11);
  static Pt[] DiskAxes(int harmonic){
   var axes=new Pt[113];
   for(int i=0;i<113;i++)axes[i]=new Pt(Cos(tau*i*harmonic/112),0,Sin(tau*i*harmonic/112));
   return axes;
  }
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
   float pitch=Sin(inclination),foreshorten=Cos(inclination),st=Sin(tilt),ct=Cos(tilt);
   Pt Orbit(float x,float y,float depth){
    float h=x*st+y*ct;
    return Offset(p,(x*ct-y*st)*radius,(h*.8f+depth*.6f)*radius,(depth*.8f-h*.6f)*radius);
   }
   var disk=magic[19];
   disk.PrepareGrid(112,32,1);
   bool mapDisk=disk.uv.Count==0;
   // Rotate precomputed unit vectors once per ring.
   for(int j=0;j<=32;j++){
    float v=j/32f;
    double theta=tau*(.39*s-.076*v);
    float dx=Cos(theta),dz=Sin(theta),d=1.015f+v*2.32f;
    float c7=Cos(7*theta+8*v),s7=Sin(7*theta+8*v);
    float c11=Cos(11*theta+s*15),s11=Sin(11*theta+s*15);
    for(int k=0;k<=112;k++){
     float u=k/112f;
     if(mapDisk)disk.uv.Add(new Pt(u,v,0));

     var axis=diskAxes[k];
     float x=(axis.x*dx-axis.z*dz)*d,depth=(axis.z*dx+axis.x*dz)*d;
     float distortion=.012f*(wave7[k].z*c7+wave7[k].x*s7)+.009f*(wave11[k].z*c11+wave11[k].x*s11);
     float h=-depth*pitch;
     if(depth<0){
      float curve=(1+.29f*v)*(float)Math.Exp(-.63*x*x);
      h+=curve*Ease(-depth*1.72f)*Math.Max(0,1+depth*pitch*.83f);
     }
     depth*=foreshorten;
     disk.points.Add(Orbit(x,h+distortion,depth));
    }
   }
  }
  public float Suction {get;private set;}
  public Pt RiftSource {get;private set;}
  public Pt RiftSink {get;private set;}
  // A flared, corrugated tube around the line of sight between the two models.
  // The rim peels off the sampled character and accelerates towards Mimic.
  void AbsorbSpace(Pt a,Pt b,float s){
   float life=Window(s,0,.17f,.76f,.95f);
   if(life<=0)return;
   var d=Plus(b,Times(a,-1));
   float length=(float)Math.Sqrt(d.x*d.x+d.y*d.y+d.z*d.z);
   if(length<1)return;
   var axis=Normalized(d);
   var side=Normalized(Crossed(axis,new Pt(0,1,0)));
   var up=Crossed(side,axis);
   float width=Math.Min(77,35+.11f*length);
   float peel=Ease((s-.56f)/.37f);
   float head=Ease((s-.055f)/.34f);
   float tail=peel*peel;
   Pt Screen(Pt p)=>new Pt(cam.X(p.x),cam.Y(p.y,p.z),0);
   RiftSource=Screen(a);RiftSink=Screen(b);
   Suction=Window(s,.08f,.42f,.61f,.89f);
   Pt Path(float u,float theta,float scale){
    float one=1-u;
    double phi=theta+1.25*one*one+.39*Sin(5*u-s*7+theta)+s*2.8;
    float ripple=.14f*Sin(theta*5+8*u-s*8)+.075f*Cos(9*theta-14*u+s*13)+.056f*Sin(18*theta+23*u-s*17);
    float r=(width*one*(1.19f-.88f*u)+2.2f)*(1+ripple)*scale*life;
    var center=Along(a,b,u);
    center.y+=Sin(u*Math.PI)*(Math.Min(33,length*.075f)+7*Sin(s*10-u*3));
    center=Plus(center,Times(axis,one*one*width*(.18f*Sin(theta*5+s*5)-.24f)*life));
    return Plus(center,Plus(Times(up,r*Sin(phi)),Times(side,r*Cos(phi))));
   }
   const int slices=48,rows=32;
   var skin=magic[27];
   skin.PrepareGrid(slices,rows,1);
   for(int row=0;row<=rows;row++){
    float v=row/(float)rows,u=tail+(head-tail)*v;
    for(int i=0;i<=slices;i++){
     float k=i/(float)slices;
     skin.points.Add(Path(u,k*(float)tau,1));
     skin.uv.Add(new Pt(k,v,0));
    }
   }
   for(int i=0;i<19;i++){
    float theta=i*2.39996f;
    float scale=.65f+.062f*(i%7);
    Tube(i%7==0?14:i%3==0?13:12,31,3,life*(i%3==0?.88f:.48f),
     v=>Path(tail+(head-tail)*v,theta,scale),true);
    float t=s*1.85f+i*.38197f;t-= (float)Math.Floor(t);
    float u=tail+(head-tail)*t*t;
    float streak=Math.Min(.115f,.022f+t*.108f);
    Tube(i%4==0?14:13,8,3,life*(.45f+1.23f*t),v=>Path(Math.Max(tail,u-streak*(1-v)),theta,1.025f),true);
   }
   // Fragments of the detached shell thin into a single point.
   for(int i=0;i<24;i++){
    float t=Unit((s-.07f-.018f*i)/.41f);
    if(t<=0||t>=1)continue;
    float u=t*t,angle=i*2.4f+t*.55f;
    float w=.016f+.017f*(i%4);
    var frag=magic[i%4==0?14:13];
    int n=frag.points.Count;
    frag.points.Add(Path(u,angle-w,1.13f));
    frag.points.Add(Path(u,angle+w,1.13f));
    frag.points.Add(Path(Math.Min(1,u+.037f*Sin(t*Math.PI)),angle,1.14f));
    frag.indices.Add(n);frag.indices.Add(n+1);frag.indices.Add(n+2);
   }
  }
  void GelBurst(Pt p,float t,bool returnFlow){
   if(t<=0||t>=1)return;
   float life=Window(t,0,.08f,.65f,1);
   for(int j=0;j<24;j++){
    float v=Unit((t-.012f*(j%7))/.88f);
    float flight=4*v*(1-v);
    float r=returnFlow?(1-Ease(v))*(29+j%6*5):v*(26+j%9*4);
    double b=j*2.4+(returnFlow?4.8*v:.62*v);
    var pos=Offset(p,r*Cos(b),flight*(18+j%7*5)+(returnFlow?19*v:5*(1-v)),r*Sin(b));
    float size=life*(.95f+j%5*.52f)*Sin(v*Math.PI);
    if(size<.04f)continue;
    Sphere(j%3==0?12:13,pos,size,4);
    Sphere(14,Offset(pos,-.35f*size,.45f*size,.72f*size),size*.45f,3);
   }
  }
  void VenomFlight(Sculpture actor,Pt dest,float s,bool miss){
   float launch=actor.clip==Sky.Motion.Venom?.30f:.25f;
   if(s<launch)return;
   if(s<Beat.Contact){
    float u=(s-launch)/(Beat.Contact-launch);
    foreach(var batch in actor.faces.Values){
     if(!(batch is Sky.JointBatch joint)||joint.atlas!=Sky.MortAtlas||joint.bone!=6)continue;
     Pt At(float v)=>Plus(new Pt(actor.x,actor.y,actor.z),actor.TurnPoint(joint.FlightPoint(actor,v)));
     float tail=Math.Min(u,launch==.30f?.5f:.25f);
     Tube(23,14,5,1.4f,v=>At(u-tail*(1-v)),true);
     for(int j=1;j<10;j++){
      float t=u-j*.038f;if(t<0)break;
      Sphere(j%3==0?22:24,Offset(At(t),Sin(j*4)*j*.39f,-j*j*.09f,Cos(j)*2),1.5f-j*.11f,3);
     }
     break;
    }
    return;
   }
   float q=Unit((s-Beat.Contact)/(1-Beat.Contact)),fade=1-Ease(q);
   var hit=Offset(dest,miss?38:0,52,0);
   for(int j=0;j<32;j++){
    double b=j*2.4;
    float r=(14+j%9*4)*q;
    var tip=Offset(hit,r*Cos(b),q*(17+j%7*5)-71*q*q,r*Sin(b));
    if(j%3!=0){Sphere(miss?22:j%2==0?24:23,tip,fade*(1+j%4*.63f),4);continue;}
    // Spinning shards have two independent axes, with a bright edge.
    var glass=magic[22];int start=glass.points.Count;
    for(int k=0;k<3;k++){
     double a=k*tau/3+j+q*10;
     glass.points.Add(Offset(tip,fade*3*Cos(a),fade*6*Sin(a),fade*3*Cos(a+q*13)));
     glass.indices.Add(start+k);
    }
   }
  }
  void BladeArc(Pt p,float s,int sign){
   float life=Window(s,.29f,.48f,.56f,.79f);
   if(life<=0)return;
   float sweep=Ease((s-.29f)/.49f);
   Pt Arc(float v,float r){
    double a=-1.55+2.8*sweep+(v-1)*1.84;
    return Offset(p,sign*r*Sin(a),40-24*Sin(a)+8*Cos(a),r*Cos(a));
   }
   Tube(25,22,5,4.4f*life,v=>Arc(v,32),true);
   Tube(26,22,4,1.1f*life,v=>Arc(v,35),true);
   if(s>Beat.Contact)for(int j=0;j<13;j++){
    float t=Unit((s-Beat.Contact)/.26f);
    Tube(j%2==0?26:24,3,3,.8f*life,v=>{
     float d=(t+.15f*v)*(19+j%5*6);
     return Offset(p,sign*d*Cos(j*2.4),38+d*Sin(j*2.4)-15*t*t,15+d*.27f);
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
   Suction=pullZ=shock=0;
   if(game==null||Ending)return;
   var active=Holding||RoundIntro?null:beat;
   float s=progress;
   Pt Body(int seat){var actor=sky.pawns[seat];return new Pt(actor.x,actor.y+7,actor.z);}
   for(int i=0;i<sky.pawns.Count;i++){
    var pawn=sky.pawns[i];if(pawn==null||gone[i]||pawn.sx<.03f)continue;
    var f=VisibleFighter(i);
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
    if(gold)shock=Window(s,.48f,.53f,.67f,.93f)*(.91f+.09f*Cos(88*s));
   }
   if(active.kind==Fx.Pull){
    Singularity(Sky.Island((int)places[active.a],roster.Length),s);
    shock=Window(s,.06f,.37f,.63f,.97f)*(.25f+.29f*Window(s,.30f,.49f,.52f,.72f))*(.91f+.09f*Cos(s*68));
   }
   float after=Unit((s-Beat.Contact)/(1-Beat.Contact));
   if(active.kind==Fx.Copy){
    Pt a=Offset(Body(active.a),0,40,0),b=Offset(Body(active.b),0,33,0);
    AbsorbSpace(a,b,s);
    if(!active.failed)GelBurst(b,Unit((s-.64f)/.35f),true);
   }
   if(active.kind==Fx.Rebirth)GelBurst(Body(active.a),Unit((s-.22f)/.58f),true);
   if(active.kind==Fx.Bounce&&roster[active.a]==Hero.Mimic)GelBurst(Body(active.b),after,false);
   if(active.kind==Fx.Blade)BladeArc(to[active.b],s,to[active.b].x>=to[active.a].x?1:-1);
   if(active.kind==Fx.Poison&&roster[active.a]==Hero.Mort)VenomFlight(sky.pawns[active.a],to[active.b],s,active.failed);
  }
 }
}
