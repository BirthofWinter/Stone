using System;
using System.Collections.Generic;
using FateInHand.Core;
namespace FateInHand.Play {
 public partial class Sky {
  static Pt V(float x,float y,float z)=>new Pt(x,y,z);
  static Pt Add(Pt a,Pt b)=>V(a.x+b.x,a.y+b.y,a.z+b.z);
  static Pt Mul(Pt a,float k)=>V(a.x*k,a.y*k,a.z*k);
  static Pt Cross(Pt a,Pt b)=>V(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
  static Pt UnitVec(Pt a)=>Mul(a,1f/(float)Math.Sqrt(a.x*a.x+a.y*a.y+a.z*a.z));
  static void Face(Sculpture model,int c,Pt p,Pt q,Pt r){
   if(!model.faces.TryGetValue(c,out var f))model.faces[c]=f=new List<Pt>();
   f.Add(p);f.Add(q);f.Add(r);
  }
 public sealed class Terrain:List<Pt>{
  public readonly List<Pt> uv=new List<Pt>();
  public readonly int tile;
  public Terrain(int index){tile=index;}
  public void Put(Pt point,float u,float v){Add(point);uv.Add(V(u,v,0));}
  public void Quad(Pt a,Pt b,Pt c,Pt d,float u,float v,float width,float height){
   if(a.y==b.y&&a.y==c.y&&a.y==d.y){
    Put(a,u,v);Put(b,u+width,v);Put(c,u+width,v+height);
    Put(a,u,v);Put(c,u+width,v+height);Put(d,u,v+height);
   }else{
    Put(a,u,v);Put(c,u+width,v+height);Put(b,u+width,v);
    Put(a,u,v);Put(d,u,v+height);Put(c,u+width,v+height);
   }
  }
 }
 static Terrain Tile(Sculpture a,int index){
  int key=-100-index;
  if(!a.faces.TryGetValue(key,out var list))a.faces[key]=list=new Terrain(index);
  return (Terrain)list;
 }
  static void PoseDragon(Sculpture a,float angle,float size){
   float cs=(float)Math.Cos(angle),sn=(float)Math.Sin(angle);
   Pt Pose(Pt v)=>V((cs*v.x+sn*v.z)*size,7+(v.y-7)*size,(cs*v.z-sn*v.x)*size);
   // Bake a small set of facet tones so the silhouette stays readable on both renderers.
   var raw=new Dictionary<int,List<Pt>>(a.faces);a.faces.Clear();
   foreach(var group in raw){
    int c=group.Key;var vs=group.Value;
    for(int i=0;i<vs.Count;i+=3){
     Pt p=Pose(vs[i]),q=Pose(vs[i+1]),r=Pose(vs[i+2]);
     var normal=Cross(Add(q,Mul(p,-1)),Add(r,Mul(p,-1)));
     if(Math.Abs(normal.x)+Math.Abs(normal.y)+Math.Abs(normal.z)<.00001f)continue;
     normal=UnitVec(normal);
     float light=-.53f*normal.x+.76f*normal.y+.35f*normal.z;
     float gain=light>.72f?1.2f:light>.32f?1.04f:light>-.08f?.88f:.72f;
     int channel(int shift)=>Math.Min(255,(int)(((c>>shift)&255)*gain));
     int color=(channel(16)<<16)|(channel(8)<<8)|channel(0);
     Face(a,color,p,q,r);
    }
   }
  }
  static void Dragon(Sculpture a,Form form){
   bool baby=form==Form.Initial,egg=form==Form.Weak,king=form==Form.Complete;
   int red=king?0xBC3020:0xE44D24,light=king?0xEF5228:0xFF7938,shade=king?0x63182A:0x972034;
   const int charcoal=0x301629,bone=0xFDE2A2,tan=0xE99945,eye=0xFFDD40,ivory=0xFFF1C6;
   // A tapered tube in an arbitrary local frame, used for horns, limbs and wing fingers.
   void Bone(int color,Pt p,Pt q,float r,float s,int n=6){
    var d=UnitVec(Add(q,Mul(p,-1)));
    var u=UnitVec(Cross(d,Math.Abs(d.y)<.96?V(0,1,0):V(1,0,0)));
    var v=Cross(d,u);
    Pt Wheel(int i){double t=i*Math.PI*2/n;return Add(Mul(u,(float)Math.Cos(t)),Mul(v,(float)Math.Sin(t)));}
    for(int i=0;i<n;i++){
     Pt b=Wheel(i),e=Wheel(i+1),x=Add(p,Mul(b,r)),y=Add(p,Mul(e,r)),z=Add(q,Mul(b,s)),w=Add(q,Mul(e,s));
     Face(a,color,x,y,z);Face(a,color,x,p,y);
     if(s>0){Face(a,color,y,w,z);Face(a,color,z,w,q);}
    }
   }
   void Oval(int color,float x,float y,float z,float w,float h,float depth,int n=9,int rows=5){
    Pt Point(int i,int j){
     double t=2*Math.PI*i/n,p=Math.PI*(j/(double)rows-.5),r=Math.Cos(p);
     return V(x+w*(float)(Math.Sin(t)*r),y+h*(float)Math.Sin(p),z+depth*(float)(Math.Cos(t)*r));
    }
    for(int i=0;i<n;i++)for(int j=0;j<rows;j++){
     Pt b=Point(i,j),e=Point(i+1,j),k=Point(i,j+1),l=Point(i+1,j+1);
     if(j>0)Face(a,color,b,e,k);
     if(j<rows-1)Face(a,color,k,e,l);
    }
   }
   float h=egg?42:baby?54:king?65:61;
   float w=egg?17:baby?22:king?17:18;
   float f=egg?11:baby?9:king?20:14;
   float body=egg?24:baby?26:king?30:28;
   if(!egg){
    Bone(shade,V(0,19,-7),V(22,12,-25),11,6);
    Bone(red,V(22,12,-25),V(36,14,-10),7,4);
    Bone(light,V(36,14,-10),V(38,24,4),4.5f,0);
   }
   Oval(red,0,body,-2,18,egg?15:21,16);
   Oval(tan,0,body,5,13,18,13);
   if(!egg){
    Bone(red,V(0,body,0),V(0,h,f),15,w*.71f,10);
    Bone(tan,V(0,body,9),V(0,h-3,f+5),10,8,9);
    for(int i=0;i<3;i++)Oval(bone,0,body-6+i*6,15+i,10-i,3.6f,4,8,4);
   }
   foreach(int s in new[]{-1,1}){
    Pt P(float x,float y,float z)=>V(s*x,y,z);
    if(!egg){
     Oval(shade,s*15,18,-1,11,12,13);
     Oval(red,s*16,12,9,11,6,13);
     for(int i=-1;i<=1;i++)Bone(bone,P(16+i*5,13,16),P(16+i*5,9,25-Math.Abs(i)*3),3,0);
     var wrist=P(king?21:16,king?14:24,king?23:18);
     Bone(red,P(12,body+8,3),wrist,7,4.5f);
     Oval(light,wrist.x,wrist.y,wrist.z,6,5,6,7,4);
     for(int i=-1;i<=1;i++)Bone(ivory,Add(wrist,V(i*3,0,3)),Add(wrist,V(i*3,-4,9)),1.8f,0);
     float span=king?48:baby?33:42,top=king?70:baby?40:56;
     Pt shoulder=P(10,body+3,-8),joint=P(span*.67f,top,-17),peak=P(span,top+4,-25);
     Pt[] tips={peak,P(span-5,top-12,-18),P(span+1,top-23,-12),P(span-10,top-26,-9),P(span-9,body-9,-12),shoulder};
     for(int i=0;i<tips.Length-1;i++){
      Pt left=tips[i],right=tips[i+1];
      Face(a,i%2==0?0xA82A31:0x7E1D32,joint,s==1?left:right,s==1?right:left);
      if(i%2==0)Bone(red,joint,left,2.4f,1);
     }
     Bone(shade,shoulder,joint,5,3);
     Bone(light,joint,peak,3,1);
     Bone(bone,joint,P(span*.74f,top+8,-19),3,0);
    }
    if(!egg){
     Pt root=P(w*.59f,h+8,f-4),bend=P(w*.96f,h+(baby?15:18),f-11);
     Bone(king?charcoal:tan,root,bend,6,3.7f);
     Bone(king?0x7B493C:bone,bend,P(w*(king?1.5f:1.14f),h+(baby?23:27),f-(king?27:20)),4,0);
     Bone(red,P(w*.66f,h,f),P(w+10,h+6,f-13),7,0);
     if(!baby)for(int i=0;i<2;i++)Bone(shade,P(w*.68f,h-i*6,f+2),P(w+9-i*2,h-i*8,f-9),5,0);
    }
   }
   Oval(red,0,h,f,w,egg?14:baby?19:16,17,12,7);
   float nose=f+(king?19:13);
   Oval(shade,0,h-7,nose,king?11:13,6,king?13:9);
   if(!egg)Oval(charcoal,0,h-4,nose+1,king?11:12,3,king?13:9);
   Oval(light,0,h-1,nose,king?11:13,6,king?14:10);
   for(int s=-1;s<=1;s+=2){
    float x=s*w*.56f,y=h+(egg?2:6),z=f+12;
    float size=baby?5.9f:egg?4.3f:4;
    Oval(charcoal,x,y,z,size+1,size+1,4,9,5);
    Oval(eye,x,y,z+1,size,size,4.3f,9,5);
    Oval(charcoal,x,y+.3f,z+4,size*.39f,size*.94f,2.1f,8,5);
    Oval(ivory,x-1,y+size*.5f,z+5,1.2f,1.3f,1.3f,6,4);
    Bone(king?shade:red,V(x-s*size,y+(egg?6:1),z+3),V(x+s*(size+3),y+(egg?1:6),z-1),1.6f,2.5f);
    Oval(charcoal,s*5,h+3,nose+(king?10:7),2,1.5f,2,7,4);
    if(!egg)Bone(ivory,V(s*8,h-2,nose+(king?9:7)),V(s*8,h-(king?10:7),nose+(king?10:8)),2.1f,0);
   }
   if(egg){
    for(int i=0;i<2;i++){
     int dir=i==0?1:-1,baseY=i==0?8:63;
     Pt Shell(int j,float radius,float height){
      double t=j*Math.PI/8;
      return V(radius*(float)Math.Sin(t),baseY+dir*height,(i==0?0:-1)+radius*(float)Math.Cos(t));
     }
     for(int j=0;j<16;j++){
      var p=Shell(j,12,0);var q=Shell(j+1,12,0);
      var r=Shell(j,21,11);var u=Shell(j+1,21,11);
      var v=Shell(j,22,12+(j%2)*(i==0?6:4));var b=Shell(j+1,22,12+((j+1)%2)*(i==0?6:4));
      void Shard(Pt one,Pt two,Pt three)=>Face(a,j%3==0?0xE4D7C1:0xFFF7E9,one,i==0?two:three,i==0?three:two);
      Shard(p,q,r);Shard(r,q,u);Shard(r,u,v);Shard(v,u,b);Shard(q,p,Shell(0,0,0));
     }
    }
   }else{
    for(int i=0;i<3;i++)Bone(light,V(0,h+12,f+1-6*i),V(0,h+18-i*2,f-4-7*i),4,0);
   }
  }
 }
}
