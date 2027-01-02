using System;
using System.Collections.Generic;
using System.Linq;
using FateInHand.Core;
namespace FateInHand.Play {
public struct Pt {
 public float x,y,z;
 public Pt(float a,float b,float c){x=a;y=b;z=c;}
}
public class Sculpture {
 public Sky.Motion clip;
 public bool gelReborn;
 public Sculpture marker;
 internal Ragdoll ragdoll;
 public float phase,idleOffset,clipWeight=1;
 public Pt throwTarget;
 // Imported characters are already tilted towards the board camera. Rotate about their
 // actual up axis at the feet, including the mirrored facing of the second team.
 public float salute,bow,fallPitch,fallTurn,collapse,ringScale=1;
 // Pitch about the feet, then steer the falling body along the platform.
 Pt FallRotation(Pt v,bool inverse){
  float a=(float)Math.Cos(fallPitch),b=(float)Math.Sin(fallPitch);
  float c=(float)Math.Cos(fallTurn),d=(float)Math.Sin(fallTurn);
  if(inverse){
   float depth=v.x*d+v.z*c;
   return new Pt(v.x*c-v.z*d,v.y*a+depth*b,depth*a-v.y*b);
  }
  float z=v.y*b+v.z*a;
  return new Pt(v.x*c+z*d,v.y*a-v.z*b,z*c-v.x*d);
 }
 public float yaw,bindYaw,tilt,pivotZ;
 public Pt Rotate(Pt v,bool inverse=false){
  if(fallPitch!=0||fallTurn!=0)return FallRotation(v,inverse);
  if(yaw==0)return v;
  float c=(float)Math.Cos(yaw),s=(float)Math.Sin(inverse?-yaw:yaw);
  float h=(float)Math.Cos(tilt),t=(float)Math.Sin(tilt);
  float up=h*v.y-t*v.z,depth=t*v.y+h*v.z;
  float d=depth*c-v.x*s;
  return new Pt(v.x*c+depth*s,up*h+d*t,d*h-up*t);
 }
 public Pt TurnPoint(Pt v,bool inverse=false){
  if(yaw==0&&fallPitch==0&&fallTurn==0)return v;
  var q=Rotate(new Pt(v.x,v.y-7,v.z-pivotZ),inverse);
  return new Pt(q.x,q.y+7,q.z+pivotZ);
 }
 public float sx=1,sy=1,sz=1;
 public readonly Dictionary<int,List<Pt>> faces=new Dictionary<int,List<Pt>>();
 public float x,y,z;
 public void Ring(int color,float a,float h,float b,float bottom,float top,float height,int sides=12,float depth=1,float dx=0,float dz=0){
  if(!faces.TryGetValue(color,out var list))faces[color]=list=new List<Pt>();
  Pt P(int i,bool up){
   double angle=(i+.5)*Math.PI*2/sides;
   float r=up?top:bottom;
   return new Pt(a+(float)Math.Sin(angle)*r+(up?dx:0),h+(up?height:0),b+(float)Math.Cos(angle)*depth*r+(up?dz:0));
  }
  for(int i=0;i<sides;i++){
   var l=P(i,false);var r=P(i+1,false);var t=P(i,true);var u=P(i+1,true);
   if(bottom>0){list.Add(l);list.Add(r);list.Add(t);list.Add(l);list.Add(new Pt(a,h,b));list.Add(r);}
   if(top>0){list.Add(t);list.Add(r);list.Add(u);list.Add(t);list.Add(u);list.Add(new Pt(a+dx,h+height,b+dz));}
  }
 }
}
public partial class Sky {
 public readonly List<Sculpture> parts=new List<Sculpture>();
 public readonly List<Sculpture> pawns=new List<Sculpture>();
 public int revision;
 // Fallen figures stay in the render list only, never in the live seat list.
 internal readonly Sculpture[] fallen=new Sculpture[4];
 internal void NewMatch(){Array.Clear(fallen,0,fallen.Length);signature=null;}
 internal void LeaveBody(int seat){
  var body=pawns[seat];if(body==null)return;
  if(body.marker!=null){body.marker.sx=body.marker.sz=0;body.marker=null;}
  fallen[seat]=body;pawns[seat]=null;
 }
 const int gold=0xE8BE71,stone=0x566581,navy=0x243451,white=0xF8EBD5;
 Sculpture New(float x,float y,float z){var s=new Sculpture{x=x,y=y,z=z};parts.Add(s);return s;}
 public static float Radius(int n)=>n==2?186:151;
 public static float Depth(int n)=>n==2?.88f:.755f;
 public static Pt Island(int i,int count){
  if(count==2)return V(i==0?-233:233,0,10);
  return i==0?V(0,0,-196):i==3?V(0,0,198):V(i==1?311:-311,0,-12);
 }
 const int ivory=0xF3CDB3,shadeStone=0xBB8E88,trim=0xDB8F31,sun=0xFFE094;
 static void Panel(Sculpture a,int c,Pt p,Pt q,Pt r,Pt s){
  Face(a,c,p,q,r);Face(a,c,p,r,s);
 }
 static void Rod(Sculpture a,int color,Pt x,Pt y,float width,int count=6){
  Pt axis=UnitVec(Add(y,Mul(x,-1)));
  Pt u=UnitVec(Cross(axis,Math.Abs(axis.y)>.8f?V(1,0,0):V(0,1,0))),v=Cross(axis,u);
  Pt At(int i){double t=i*Math.PI*2/count;return Add(Mul(u,width*(float)Math.Cos(t)),Mul(v,width*(float)Math.Sin(t)));}
  for(int i=0;i<count;i++){var b=At(i);var c=At(i+1);Panel(a,color,Add(x,b),Add(x,c),Add(y,c),Add(y,b));}
 }
 // One transparent plane per seat, independent of vertical animation.
 void AttachMarker(Sculpture a,int team,float r){
  a.marker=New(a.x,4.6f,a.z);
  Tile(a.marker,team==1?5:6).Quad(V(-r,0,r),V(r,0,r),V(r,0,-r),V(-r,0,-r),0,0,1,1);
 }
 public void SyncMarkers(){
  foreach(var p in pawns){
   if(p==null||p.marker==null)continue;
   var m=p.marker;
   m.x=p.x;m.z=p.z;m.sx=m.sz=p.ringScale*Math.Min(1,Math.Abs(p.sx));
  }
 }
 static void LightPatch(Sculpture a,float x,float y,float z,float size,int tile){
  Pt At(float u,float v)=>V(x+size*u,y+size*.8f*v,z-size*.6f*v);
  Tile(a,tile).Quad(At(-1,-1),At(1,-1),At(1,1),At(-1,1),0,0,1,1);
 }
 static void Shade(Sculpture a,float x,float z,float w,float depth){
  Tile(a,2).Quad(V(x-w,4.18f,z+depth),V(x+w,4.18f,z+depth),V(x+w,4.18f,z-depth),V(x-w,4.18f,z-depth),0,0,1,1);
 }
 static void Jewel(Sculpture a,float x,float z,float y,float size,float lean){
  int[] tones={0x49E7FF,0x107BF9,0x2635B7,0x4762EB,0x31A6FF,0xB1F8FF};
  Pt Edge(int j)=>V(x+size*(float)Math.Sin(j*Math.PI/3)+lean*.48f,y+size*1.86f,z+size*(float)Math.Cos(j*Math.PI/3));
  for(int j=0;j<6;j++){
   var l=Edge(j);var r=Edge(j+1);
   var top=V(x+lean,y+size*3.5f,z);
   var basePoint=V(x,y,z);
   var facet=Add(Mul(Add(l,r),.32f),Mul(top,.36f));
   facet.x+=(facet.x-x-lean*.67f)*.18f;facet.z+=(facet.z-z)*.18f;
   Face(a,tones[j],l,r,facet);
   Face(a,j%2==0?0xADFFFF:0x317CF5,l,facet,top);
   Face(a,j%2==0?0x57CFFF:0x302688,facet,r,top);
   var inner=Add(Mul(l,.58f),Mul(basePoint,.42f));
   Face(a,tones[(j+2)%6],r,l,inner);
   Face(a,j%2==0?0x1E216F:0x2448B7,r,inner,basePoint);
   Rod(a,0x9EEDFF,l,V(x+lean,y+size*3.5f,z),size*.034f,4);
  }
  float cy=y+size*1.25f;
  Pt Corner(float u,float v)=>V(x+u*size,cy+v*size*.8f,z+size*(1-.6f*v));
  Tile(a,3).Quad(Corner(-2,-2),Corner(2,-2),Corner(2,2),Corner(-2,2),0,0,1,1);
 }
 static void Flowers(Sculpture a,float x,float z,int seed){
  var rand=new Random(seed+190);
  Shade(a,x,z,19,10);
  for(int j=0;j<19;j++){
   float px=x+rand.Next(-14,15),pz=z+rand.Next(-7,8);
   float h=rand.Next(6,15);
   a.Ring(new[]{0x436839,0x729848,0x384F36,0x91AC49}[j%4],px,4,pz,4,0,h-3,5,.77f,rand.Next(-7,8),rand.Next(-5,6));
   if(j%3!=0)continue;
   for(int k=0;k<5;k++){
    double t=k*Math.PI*.4;
    a.Ring(j%2==0?0xFFF6E2:0xD488EB,px+2*(float)Math.Sin(t),h,pz+2*(float)Math.Cos(t),1.6f,1,1.6f,5);
   }
   a.Ring(0xFFC645,px,h+.6f,pz,1.6f,1.1f,2,6);
  }
 }
 static void Rail(Sculpture a,float x,float z,float sign){
  Pt R(float t,float y)=>V(x+sign*t,y,z+.25f*t);
  for(int j=0;j<5;j++){
   float w=j*8;var v=R(w,0);
   a.Ring(ivory,v.x,5,v.z,3,1.6f,8,8);
   a.Ring(0xE6B69C,v.x,13,v.z,1.6f,3,7,8);
  }
  Rod(a,ivory,R(-3,20),R(37,20),3.2f);
  Rod(a,sun,R(-3,23),R(37,23),.85f);
  var end=R(37,0);
  a.Ring(ivory,end.x,4,end.z,7,6,19,4);
  a.Ring(trim,end.x,23,end.z,7,6,3,4);
  a.Ring(0x8A4B21,end.x,26,end.z,3,6,4,5);
  a.Ring(0xFFE8A3,end.x,30,end.z,4,5,9,5);
  a.Ring(trim,end.x,39,end.z,7,0,6,5);
  Rod(a,0x744026,V(end.x-4,29,end.z+3),V(end.x-5,39,end.z+3),.6f,4);
  Rod(a,0x744026,V(end.x+4,29,end.z+3),V(end.x+5,39,end.z+3),.6f,4);
  LightPatch(a,end.x,39,end.z+7,15,4);
 }
 static void Orbit(Sculpture a,Pt center,float radius,float tilt,float lean,float width){
  Pt Point(int j){
   double t=j*Math.PI/24;float x=radius*(float)Math.Cos(t),y=radius*(float)Math.Sin(t);
   return Add(center,V(x*(float)Math.Cos(lean)-y*tilt*(float)Math.Sin(lean),x*(float)Math.Sin(lean)+y*tilt*(float)Math.Cos(lean),y*(float)Math.Sqrt(1-tilt*tilt)));
  }
  for(int j=0;j<48;j++)Rod(a,j%24<12?0xC37525:0xFBC457,Point(j),Point(j+1),width,5);
 }
 void Land(int i,int n){
  var pos=Island(i,n);var a=New(pos.x,0,pos.z);float r=Radius(n);a.sz=Depth(n);
  var deck=Tile(a,0);
  Pt P(double theta,float radius,float y)=>V(radius*(float)Math.Sin(theta),y,radius*(float)Math.Cos(theta));
  void Stamp(Pt p){deck.Put(p,(i%2==0?.25f:.75f)+p.x*.247f/(r-3),(i<2?.24f:.736f)+p.z*.239f/(r-3));}
  var weather=new Random(591+i);
  for(int j=0;j<80;j++){
   double t=j*Math.PI/40,u=(j+1)*Math.PI/40;
   Stamp(V(0,4,0));Stamp(P(t,r-3,4));Stamp(P(u,r-3,4));
   Panel(a,j%2==0?0xE9B257:0xFFE29F,P(t,r-3,4),P(t,r,2),P(u,r,2),P(u,r-3,4));
   for(int row=0;row<2;row++){
    double l=t+row*.039+.001,h=u+row*.039-.001;
    float y=2-row*10;
    // Recessed mortar, variable stone relief and bevels catching the sunset.
    int light=(int)(2.35+1.8*Math.Sin(t+.6)+weather.NextDouble()*1.8)-row;
    int c=new[]{0x806888,0x957B96,0xAD8A99,0xC69D9C,0xD0ABA2,0xE6BDA6}[Math.Max(0,Math.Min(light,5))];
    float lip=r+.3f+(float)weather.NextDouble()*1.15f;
    double cut=(.6+weather.NextDouble()*1.3)/r;
    Pt tl=P(l+cut,lip,y-1),tr=P(h-.005,lip,y-.8f);
    Pt bl=P(l+.005,lip,y-8.7f),br=P(h-cut,lip,y-8.4f);
    Panel(a,c,tl,bl,br,tr);
    Panel(a,0xFFDAAF,P(l,r-.4f,y),tl,tr,P(h,r-.4f,y));
    Panel(a,0x805C73,bl,P(l,r-.4f,y-9.8f),P(h,r-.4f,y-9.8f),br);
    Panel(a,0x856D84,P(l,r-.4f,y),P(l,r-.4f,y-9.8f),bl,tl);
    Panel(a,c,tr,br,P(h,r-.4f,y-9.8f),P(h,r-.4f,y));
   }
   float mid=r*.92f;
   int tone=new[]{0x736887,0x8C7F99,0x60567A,0xA28B98}[(j*37+i)%4];
   Panel(a,tone,P(t,r-2,-19),P(t,mid,-45),P(u,mid,-45),P(u,r-2,-19));
   Panel(a,0x5F5778,P(t,mid,-45),P(t,r*.68f,-62),P(u,r*.68f,-62),P(u,mid,-45));
   Face(a,0x47466B,P(t,r*.68f,-62),V(0,-92,0),P(u,r*.68f,-62));
  }
  a.Ring(0x53435C,0,-18,0,r-.7f,r-.7f,19,80);
  a.Ring(trim,0,-22,0,r-1,r+.3f,4,80);
  a.Ring(0x79516B,0,-26,0,r-7,r-1,4,80);
  for(int sign=-1;sign<=1;sign+=2){
   for(int j=0;j<10;j++){
    Pt Trim(float f)=>V(sign*r*.48f*f,-59+37*(float)Math.Sqrt(f),r*(1.01f-.117f*f*f));
    Pt Inner(float f)=>V(sign*r*.48f*f,-21,r*(1-.117f*f*f));
    float start=j*.1f,end=(j+1)*.1f;
    Panel(a,j%2==0?0x635377:0x72638A,Trim(start),Trim(end),Inner(end),Inner(start));
    Rod(a,trim,Trim(j*.1f),Trim((j+1)*.1f),1.9f);
   }
  }
  Jewel(a,0,r+1,-55,5.4f,0);
  if(i==0){
   float z=-r+13;
   Shade(a,2,z+6,28,16);
   a.Ring(0x995626,0,4,z,17,13,5,16);
   a.Ring(trim,0,9,z,7,3,11,12);
   Shade(a,-10,z+16,30,14);
   var center=V(0,39,z);
   Orbit(a,center,23,1,0,1.6f);Orbit(a,center,23,.27f,1.15f,1.4f);Orbit(a,center,29,.16f,.48f,1.5f);
   Rod(a,trim,V(-21,20,z),V(21,58,z),1);
   Jewel(a,0,z,31,4.8f,0);
   Rail(a,33,z+6,1);Rail(a,-33,z+6,-1);
  }else if(i==1){
   Shade(a,60,-r+53,48,28);
   Shade(a,40,-r+65,30,14);
   LightPatch(a,64,32,-r+60,40,3);
   for(int j=0;j<6;j++)a.Ring(0x81778B,55+j*8,4,-r+42+(j%2)*8,11,5,9+j%3*3,6);
   Jewel(a,65,-r+36,6,19,9);Jewel(a,42,-r+38,5,11,-8);Jewel(a,88,-r+48,5,13,15);
  }else if(i==2){
   for(int s=-1;s<=1;s+=2)Flowers(a,-r+15,s*26,47+s);
  }else{
   for(int s=-1;s<=1;s+=2){
    a.Ring(shadeStone,57*s,4,-r+24,12,11,6,4);
    a.Ring(ivory,57*s,10,-r+24,7,6,26,10);
    a.Ring(sun,57*s,36,-r+24,9,10,4,4);
   }
   Orbit(a,V(0,31,-r+12),20,1,0,1.8f);
   for(int j=0;j<4;j++)Jewel(a,20*(float)Math.Sin(j*Math.PI/2),-r+12,27+20*(float)Math.Cos(j*Math.PI/2),2.6f,0);
   LightPatch(a,0,31,-r+15,26,4);
  }
  double[] beds=i==0?new[]{-2.12,2.12}:i==1?new[]{-2.4,1.04}:i==2?new[]{-2.42,-.6}:new[]{-.76,.76,2.52,-2.52};
  int b=0;
  foreach(double angle in beds){var q=P(angle,r-10,4);Flowers(a,q.x,q.z,71*i+b++);}
  if(n==2){var q=P(i==0?-.7:.68,r-8,4);Flowers(a,q.x,q.z,151+i);}
 }
 void Bridge(int from,int to,int n){
  Pt start=Island(from,n),end=Island(to,n);
  var dir=UnitVec(Add(end,Mul(start,-1)));var side=V(-dir.z,0,dir.x);
  float length=(float)Math.Sqrt(Math.Pow(start.x-end.x,2)+Math.Pow(start.z-end.z,2));
  float inset=Radius(n)/(float)Math.Sqrt(dir.x*dir.x+dir.z*dir.z/(Depth(n)*Depth(n)))-4;
  float half=length*.5f-inset,w=n==2?27:23;
  var s=New((start.x+end.x)/2,0,(start.z+end.z)/2);
  Pt B(float u,float v,float y)=>Add(Add(Mul(dir,u),Mul(side,v)),V(0,y,0));
  for(int j=0;j<12;j++){
   float l=half*(j/6f-1),h=l+half/6;
   float wear=Math.Abs(j-5.5f);
   Panel(s,wear>4?0xB59497:wear>3?0xD7AEA0:j%2==0?0xEFC8AC:0xE8BFA9,B(l,-w,4.5f),B(l,w,4.5f),B(h,w,4.5f),B(h,-w,4.5f));
   float Rise(float x)=>-5-19*(1-(float)Math.Sqrt(Math.Max(0,1-x*x/(half*half))));
   for(int sign=-1;sign<=1;sign+=2){
    float z=sign*w;
    Panel(s,shadeStone,B(l,z,5),B(h,z,5),B(h,z,Rise(h)),B(l,z,Rise(l)));
    Rod(s,trim,B(l,z,5),B(h,z,5),2.4f);Rod(s,trim,B(l,z,Rise(l)),B(h,z,Rise(h)),1.6f);
   }
  }
  for(int k=-1;k<=1;k+=2){
   for(int sign=-1;sign<=1;sign+=2){
    var p=B(k*(half-3),sign*w,0);
    s.Ring(ivory,p.x,-13,p.z,10,10,23,4);s.Ring(trim,p.x,10,p.z,10,8,3,4);
   }
   var t=B(18*k,0,6);
   Rod(s,0xFFF3BE,B(-half,k*(w-4),5.7f),B(half,k*(w-4),5.7f),1);
   for(int sideSign=-1;sideSign<=1;sideSign+=2){
    var post=B(k*(half-3),sideSign*w,0);
    s.Ring(ivory,post.x,13,post.z,7,7,1.1f,4);
    s.Ring(sun,post.x,14.1f,post.z,5,4,1,4);
   }
   Face(s,0x41BDE2,t,B(0,0,8),B(0,9,6));Face(s,0x2068C2,t,B(0,0,8),B(0,-9,6));
   Rod(s,trim,t,B(0,9,6),1.4f);Rod(s,trim,t,B(0,-9,6),1.4f);
  }
 }

 // Only vertex lists are shared. Each seat owns its position and animation scale.
 static readonly Dictionary<int,Sculpture> dragonCache=new Dictionary<int,Sculpture>();
 Sculpture Figure(Hero hero,Form form,int team,int seat,bool revived,bool crowded=false,int kits=0,bool casting=false){
  var a=New(0,-1.5f,0);a.idleOffset=seat*.19f;
  if((hero==Hero.Mort&&mort!=null)||hero==Hero.Ignis||(hero==Hero.Aurien&&aurien!=null)){
   int id=(hero==Hero.Mort?60:hero==Hero.Aurien?48:(int)form*12)+(seat==0?team+2:team)+(crowded?6:0);
   if(!dragonCache.TryGetValue(id,out var model)){
    var body=new Sculpture();
    if(hero==Hero.Mort)BuildMort(body,team,seat==0,crowded);
    else if(hero==Hero.Aurien)BuildAurien(body,team,seat==0,crowded);
    else if(ignis!=null)BuildIgnis(body,form,team,seat==0,crowded);
    else{
     Dragon(body,form);
     PoseDragon(body,seat==0?(form==Form.Weak?.18f:.52f):team==1?.29f:-.29f,seat==0?1.04f:crowded?.82f:.91f);
    }
    foreach(var group in body.faces){
     if(!a.faces.TryGetValue(group.Key,out var batch))a.faces[group.Key]=group.Value;
     else batch.AddRange(group.Value);
    }
    dragonCache[id]=a;
   }else{
    a.faces.Clear();
    foreach(var group in model.faces)a.faces[group.Key]=group.Value;
   }
  }else if(hero==Hero.Mimic&&gel!=null){
   BuildMimic(a,team,seat==0,crowded,revived,form,kits,casting);
  }else if(hero==Hero.Mimic){
   a.Ring(0x14899D,0,6,0,27,33,18,12);
   a.Ring(revived?white:0x37D2CE,0,24,0,33,19,23,12);
   a.Ring(0x94F7E6,0,47,0,19,5,5,12);
   foreach(int side in new[]{-1,1})a.Ring(navy,side*10,22,30,4,3,14,6);
  }else{
   bool wizard=hero==Hero.Aurien;
   int cloth=wizard?0x4358AF:0x623974,glow=wizard?0x73EBFC:0xB9FC68;
   a.Ring(cloth,0,6,0,27,13,43,9);a.Ring(gold,0,28,0,21,20,4);
   a.Ring(cloth,0,43,0,23,13,11,8);
   a.Ring(wizard?white:cloth,0,50,0,20,16,23,9);
   a.Ring(wizard?white:cloth,0,73,0,16,0,wizard?8:22,9,1,0,-7);
   a.Ring(wizard?0xD99368:0x16213A,0,52,12,13,12,15,8);
   if(wizard)a.Ring(white,0,31,24,1,13,27,7);
   foreach(int side in new[]{-1,1})a.Ring(glow,side*6,61,23,3,3,4,5);
   a.Ring(gold,27,7,7,3,3,61,6);
   a.Ring(glow,27,67,7,2,9,11,5);a.Ring(glow,27,78,7,9,0,14,5);
  }
  return a;
 }
 string signature;
 readonly HashSet<int> prepared=new HashSet<int>();
 // Build only the possible battle variants for the current player scale and facing.
 public void WarmForms(ICombatSession session,Action<SmoothGroup> ready){
  if(session==null||ignis==null)return;
  foreach(var f in session.d.Fighters){
   if(f.Hero!=Hero.Ignis||f.HP.Empty)continue;
   bool crowded=session.d.Fighters.Count(x=>!x.HP.Empty&&x.Place==f.Place)>2;
   if(!prepared.Add(f.Team+(crowded?4:0)))continue;
   var staging=new Sky();
   foreach(var form in new[]{Form.Weak,Form.Normal,Form.Complete}){
    var actor=staging.Figure(Hero.Ignis,form,f.Team,f.Seat,false,crowded);
    foreach(var batch in actor.faces.Values)if(batch is SmoothGroup body)ready(body);
   }
  }
 }
 readonly Dictionary<int,Sculpture[]> landscapes=new Dictionary<int,Sculpture[]>();
 public void Build(ICombatSession c,Hero[] roster,int caster=0,int pending=0){
  string key=pending+"|"+caster+"|"+string.Join("/",c.d.Fighters.Select(f=>$"{f.Hero}:{f.Place}:{f.Form}:{f.Kits}:{f.Revived}:{f.HP.Empty}"));
  if(key==signature)return;
  signature=key;
  var prior=pending==0?null:pawns.ToArray();
  parts.Clear();pawns.Clear();revision++;
  int n=roster.Length;

  if(landscapes.TryGetValue(n,out var landscape))parts.AddRange(landscape);
  else{
   for(int i=0;i<n;i++)Land(i,n);
   Bridge(0,1,n);
   if(n==4){Bridge(0,2,n);Bridge(1,3,n);Bridge(2,3,n);}
   landscapes.Add(n,parts.ToArray());
  }
  foreach(var f in c.d.Fighters){
   if(f.HP.Empty){
    var body=fallen[f.Seat-1];
    // A move or a form swap can rebuild the board before a lethal poison beat.
    int index=f.Seat-1;
    if(body==null&&(pending&(1<<index))!=0&&index<prior.Length&&prior[index]!=null){
     body=prior[index];parts.Add(body);pawns.Add(body);
     if(body.marker!=null)parts.Add(body.marker);
     continue;
    }
    if(body!=null)parts.Add(body);
    pawns.Add(null);continue;
   }
   var others=c.d.Fighters.Where(t=>t.Place==f.Place&&!t.HP.Empty).ToList();
   int k=others.IndexOf(f);
   var a=Figure(f.Hero,f.Form,f.Team,f.Seat,f.Revived,others.Count>2,f.Kits,caster==f.Seat);
   foreach(var part in a.faces.Values)if(part is JointBatch bone){
    a.bindYaw=(float)Math.Atan2(bone.mirror*bone.sn,bone.cs);
    a.tilt=(float)Math.Atan2(bone.st,bone.ct);
    a.pivotZ=f.Hero==Hero.Mort?7:bone.depthBase;
    break;
   }
   Pt p=Island((int)f.Place,n);
   a.x=p.x+(others.Count==1?0:others.Count==3&&k==2?0:((k%2)*2-1)*(others.Count>2?50:57));
   a.z=p.z+(others.Count<=2?0:(k/2*2-1)*66);
   AttachMarker(a,f.Team,47);
   pawns.Add(a);
  }
 }
}
}

