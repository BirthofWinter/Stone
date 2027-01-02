using System;
using System.Collections.Generic;
namespace FateInHand.Play {
 // A reduced-coordinate torso and position-based pendulums for the rigid skin
 // groups. All state belongs to a single dying seat, never to cached meshes.
 internal sealed class Ragdoll {
  const float dt=1f/120,gravity=560,deck=4.15f;
  const int frames=192;
  static Pt Add(Pt a,Pt b)=>new Pt(a.x+b.x,a.y+b.y,a.z+b.z);
  static Pt Sub(Pt a,Pt b)=>new Pt(a.x-b.x,a.y-b.y,a.z-b.z);
  static Pt Mul(Pt a,float s)=>new Pt(a.x*s,a.y*s,a.z*s);
  static float Dot(Pt a,Pt b)=>a.x*b.x+a.y*b.y+a.z*b.z;
  static Pt Cross(Pt a,Pt b)=>new Pt(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
  static float Len(Pt a)=>(float)Math.Sqrt(Dot(a,a));
  static Pt Unit(Pt a)=>Mul(a,1/Math.Max(.00001f,Len(a)));
  static float Smooth(float t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
  // Sparse surface support points, taken from rigid triangles only. Keep boots,
  // claws, feather tips and the staff from rotating through the deck.
  sealed class Hull {
   public Sky.JointBatch bone;
   public Pt[] points=new Pt[26];
   public Hull(Sky.JointBatch mesh){
    bone=mesh;
    int n=0;
    for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)for(int k=-1;k<=1;k++){
     if(i==0&&j==0&&k==0)continue;
     var d=new Pt(i,j,k);float best=float.MinValue;
     int step=Math.Max(1,mesh.Count/320);
     for(int h=0;h<mesh.Count;h+=step){
      float dot=Dot(mesh[h],d);
      if(dot>best){points[n]=mesh[h];best=dot;}
     }
     n++;
    }
   }
  }
  sealed class Link {
   public readonly List<Hull> hulls=new List<Hull>();
   public Sky.JointBatch joint;
   public Link parent;
   public Pt pivot,tip,last,velocity,axis,center;
   public float radius,cone,divisor=2;
   // Shortest arc rotation in the owner's local frame.
   public Pt Rotate(Pt p){
    var t=Cross(axis,p);
    return Add(Add(p,t),Mul(Cross(axis,t),1/divisor));
   }
   public Pt Point(Pt p)=>Add(center,Rotate(Sub(p,center)));
  }
  readonly List<Link> links=new List<Link>();
  readonly Link[] map=new Link[26];
  readonly Pt origin;
  readonly float turn,width,stop,lift,kick;
  readonly bool dragon;
  float angle,speed;
  int frame=-1;
  internal int Contacts {get;private set;}
  internal int Steps=>frame;
  internal float MaxSwing {get;private set;}
  static int Id(Sky.JointBatch b)=>b.boot==0?b.bone:24+b.boot;
  public Ragdoll(Sculpture body,Pt start,float side,float impulse,bool isDragon,bool adult){
   origin=start;dragon=isDragon;
   kick=impulse;
   turn=(dragon?1:-1)*side*(1.02f+.17f*kick);
   width=dragon?27:39;
   stop=body.tilt+(adult?1.215f:dragon?1.30f:-1.57f);
   lift=adult?14:dragon?8:7;
   speed=.76f+.23f*kick;
   var bones=new Sky.JointBatch[26];
   foreach(var part in body.faces.Values){
    if(part is Sky.DragonBatch d){Array.Copy(d.bones,bones,16);break;}
    if(part is Sky.JointBatch j)bones[Id(j)]=j;
   }
   Link Bind(int id,Pt pivot,Pt end,float r,float limit,Link parent,params int[] same){
    var b=bones[id];if(b==null)return null;
    Pt Local(Pt v){
     float z=v.z*b.cs-v.x*b.sn;
     return new Pt(b.size*b.mirror*(v.x*b.cs+v.z*b.sn),7+b.size*(v.y*b.ct+z*b.st),body.pivotZ+b.size*(z*b.ct-v.y*b.st));
    }
    var l=new Link{joint=b,pivot=Local(pivot),tip=Local(end),radius=r*b.size,cone=limit,parent=parent};
    links.Add(l);map[id]=l;
    foreach(int i in same)map[i]=l;
    return l;
   }
   if(dragon){
    bool egg=bones[0]!=null&&bones[0].atlas%4==1;
    Bind(3,new Pt(0,adult?2.12f:egg?.85f:1.55f,adult?.57f:.13f),new Pt(0,adult?2.92f:egg?1.2f:2.12f,adult?1.5f:.52f),.42f,.32f,null,4);
    for(int i=0;i<2;i++){
     int s=2*i-1;
     if(!egg){
      Bind(5+i,new Pt(.4f*s,adult?1.94f:1.49f,-.24f),new Pt((adult?2.25f:1.18f)*s,adult?3.3f:2.18f,-.5f),.07f,.47f,null,7+i);
      Bind(14+i,new Pt(.55f*s,.89f,adult?-.46f:0),new Pt(s*.62f,.17f,adult?-.4f:.28f),.15f,.41f,null);
     }
     Bind(12+i,new Pt(.5f*s,adult?1.62f:egg?.89f:1.48f,adult?.72f:.18f),new Pt(.64f*s,adult?.35f:egg?.68f:1.08f,adult?.94f:.56f),.16f,.49f,null);
    }
    if(!egg)Bind(9,new Pt(0,adult?1:.72f,adult?-.95f:-.56f),new Pt(adult?-1.32f:-.89f,adult?1.31f:.84f,adult?-2.34f:-1.36f),.1f,.56f,null,10,11);
   }else if(bones[23]!=null||bones[25]!=null){
    Bind(7,new Pt(0,65,0),new Pt(1,85,2),16,.35f,null,8,9);
    var left=Bind(4,new Pt(-12,58,0),new Pt(-16,42,7),6,.61f,null);
    Bind(3,new Pt(-16,42,7),new Pt(-14,31,15),5,.55f,left);
    Bind(5,new Pt(14,57,0),new Pt(26,54,14),6,.42f,null,6,10,11,12,13);
    for(int s=-1;s<=1;s+=2)Bind(24+s,new Pt(9*s,31,0),new Pt(10*s,6,2),7,.38f,null);
   }else{
    Bind(2,new Pt(0,68,0),new Pt(-4,86,0),16,.36f,null);
    var arm=Bind(3,new Pt(12,67,0),new Pt(19,60,0),5,.46f,null);
    Bind(4,new Pt(19,60,0),new Pt(22,80,9),6,.66f,arm,6,9,10,11,12,13,14,15,16,17);
    Bind(8,new Pt(-11,65,0),new Pt(-20,45,5),6,.64f,null,21,22);
    for(int s=-1;s<=1;s+=2)Bind(s<0?18:19,new Pt(7*s,36,0),new Pt(10*s,5,0),6,.42f,null);
   }
   foreach(var part in body.faces.Values){
    if(!(part is Sky.JointBatch mesh)||mesh.Count==0||mesh is Sky.DragonBatch skin&&skin.Blended)continue;
    var link=map[Id(mesh)];
    if(link!=null)link.hulls.Add(new Hull(mesh));
   }
  }
  public void Apply(Sky.JointBatch batch,ref Pt o,ref Pt x,ref Pt y,ref Pt z){
   var l=map[Id(batch)];if(l==null)return;
   var p=l.parent;
   if(p!=null){o=p.Point(o);x=p.Rotate(x);y=p.Rotate(y);z=p.Rotate(z);}
   o=l.Point(o);x=l.Rotate(x);y=l.Rotate(y);z=l.Rotate(z);
  }
  public void Advance(Sculpture b,float phase){
   int target=(int)Math.Round(phase*frames);
   while(frame<target){
    frame++;
    if(frame>0){
     speed+=(.94f+gravity/44*(float)Math.Sin(angle))*dt;
     angle+=speed*dt;
     if(angle>=Math.Abs(stop)){
      angle=Math.Abs(stop);speed=speed>.51f?-speed*.135f:0;
     }
    }
    Root(b);
    for(int i=0;i<links.Count;i++)Solve(b,links[i],i);
   }
   Root(b);
  }
  void Root(Sculpture b){
   float t=frame/(float)frames;
   float shift=Smooth(t/.56f);
   b.fallPitch=Math.Sign(stop)*angle;
   b.fallTurn=turn*Smooth(t/.51f);
   b.x=origin.x-width*(float)Math.Sin(turn)*(dragon?1:-1)*shift;
   b.z=origin.z+width*.43f*shift;
   b.y=origin.y+lift*Smooth(angle/Math.Abs(stop));
   b.collapse=t;b.phase=dragon?0:.17f*Smooth(t/.16f)*(1-Smooth((t-.16f)/.22f));
  }
  void Solve(Sculpture b,Link l,int index){
   l.joint.SampleBase(b,0,out var o,out var x,out var y,out var z);
   Pt Local(Pt v){
    var a=Add(o,Add(Mul(x,v.x),Add(Mul(y,v.y),Mul(z,v.z))));
    return l.parent==null?a:l.parent.Point(a);
   }
   l.center=Local(l.pivot);
   var anchor=Add(new Pt(b.x,b.y,b.z),b.TurnPoint(l.center));
   var rest=b.Rotate(Sub(Local(l.tip),l.center));
   float length=Len(rest);
   if(length<.01f)return;
   var dir=Mul(rest,1/length);
   if(frame==0){
    l.last=Add(anchor,rest);l.velocity=new Pt(24*kick,0,(index%2==0?1:-1)*13);
    return;
   }
   // Gravity and a weak angular restoring force. A cone limits each socket;
   // projection onto the sphere preserves the bone length on contact.
   var accel=Add(new Pt(0,-gravity,0),Mul(Sub(Add(anchor,rest),l.last),16));
   var v=Mul(Add(l.velocity,Mul(accel,dt)),frame>145?.84f:.966f);
   var q=Sub(Add(l.last,Mul(v,dt)),anchor);
   float floor=deck+l.radius-anchor.y;
   float cone=l.cone*Smooth(frame/30f);
   float cos=(float)Math.Cos(cone),sin=(float)Math.Sin(cone);
   bool hit=false;
   for(int i=0;i<4;i++){
    if(q.y<floor){hit=true;q.y=floor;}
    var n=Unit(q);float c=Dot(dir,n);
    if(c<cos){
     var tangent=Unit(Sub(n,Mul(dir,c)));
     n=Unit(Add(Mul(dir,cos),Mul(tangent,sin)));
    }
    q=Mul(n,length);
   }
   if(frame>36){
    // Compute the admissible angular correction from the lowest support
    // point. Existing compression of loose clothing must not pin the joint.
    var normal=b.Rotate(new Pt(0,1,0),true);
    l.axis=b.Rotate(Cross(dir,Unit(q)),true);
    l.divisor=1+Dot(dir,Unit(q));
    float allowed=1;
    foreach(var hull in l.hulls){
     hull.bone.SampleBase(b,0,out var p,out var u,out var w,out var r);
     if(Dot(u,u)<.001f)continue;
     var parent=l.parent;
     if(parent!=null){p=parent.Point(p);u=parent.Rotate(u);w=parent.Rotate(w);r=parent.Rotate(r);}
     p=Sub(p,l.center);
     foreach(var vertex in hull.points){
      var point=Add(p,Add(Mul(u,vertex.x),Add(Mul(w,vertex.y),Mul(r,vertex.z))));
      float before=anchor.y+Dot(normal,point)-deck;
      float after=anchor.y+Dot(normal,l.Rotate(point))-deck;
      if(after<-.4f&&after<before)
       allowed=Math.Min(allowed,Math.Max(0,before+.4f)/(before-after));
     }
    }
    if(allowed<1){
     hit=true;
     q=Mul(Unit(Add(rest,Mul(Sub(q,rest),allowed))),length);
    }
   }
   var next=Add(anchor,q);
   l.velocity=Mul(Sub(next,l.last),1/dt);
   if(hit){
    Contacts++;l.velocity.x*=.74f;l.velocity.z*=.74f;
    if(v.y<0)l.velocity.y=Math.Max(0,-.095f*v.y);
   }
   l.last=next;
   var end=Unit(q);
   l.axis=b.Rotate(Cross(dir,end),true);
   l.divisor=1+Dot(dir,end);
   MaxSwing=Math.Max(MaxSwing,Len(l.axis));
  }
 }
}
