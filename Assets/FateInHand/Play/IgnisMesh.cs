using System;
using System.IO;
using System.Collections.Generic;
using FateInHand.Core;
namespace FateInHand.Play {
 public partial class Sky {
  public class SmoothGroup:List<Pt> {
   public readonly List<Pt> normals=new List<Pt>();
   public readonly List<Pt> uv=new List<Pt>();
   public int atlas,firstTriangle;
   public void Vertex(Pt p,Pt normal,float u,float v){Add(p);normals.Add(normal);uv.Add(new Pt(u,v,0));}
  }
  sealed class DragonMesh {
   public Pt[] pos,norm;
   public int[] tris;
   public byte[] binding;
  }
  static DragonMesh[] ignis;
  static float[][][] dragonMotion;
  public static bool IgnisAnimated=>dragonMotion!=null;
  public sealed class DragonBatch:JointBatch {
   public int[] source,vertexIds;
   public byte[] binding;
   public JointBatch[] bones;
   public bool Blended=>binding!=null;
  }
  static DragonMesh aurien;
  const int AurienBones=14;
  static float[][] aurienMotion;
  static byte[] aurienGroups;
  public const int AurienAtlas=8;
  public static byte[] AurienMask{get;private set;}
  public static void LoadAurien(byte[] data){
   using(var r=new BinaryReader(new MemoryStream(data,false))){
    uint header=r.ReadUInt32();
    float[][] clips=null;
    if(header==0x32525541){
     if(r.ReadInt32()!=AurienBones||r.ReadInt32()!=5)throw new InvalidDataException("Aurien skeleton");
     clips=new float[5][];
     for(int j=0;j<5;j++){
      int frames=r.ReadInt32();
      if(frames<2||frames>600)throw new InvalidDataException("Aurien clip");
      var samples=clips[j]=new float[frames*AurienBones*12];
      for(int k=0;k<samples.Length;k++){
       float x=r.ReadSingle();
       if(float.IsInfinity(x)||float.IsNaN(x))throw new InvalidDataException("Aurien pose");
       samples[k]=x;
      }
     }
     header=r.ReadUInt32();
    }
    if(header!=0x31525541)throw new InvalidDataException("Aurien header");
    int n=r.ReadInt32(),m=r.ReadInt32();
    if(n<1||n>180000||m<1||m>220000||data.Length!=r.BaseStream.Position+24*n+(clips==null?13:14)*m)throw new InvalidDataException("Aurien size");
    var f=new DragonMesh{pos=new Pt[n],norm=new Pt[n],tris=new int[m*3]};
    Pt Read()=>V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    for(int i=0;i<n;i++){f.pos[i]=Read();f.norm[i]=Read();}
    for(int i=0;i<f.tris.Length;i++){
     int v=r.ReadInt32();
     if(v<0||v>=n)throw new InvalidDataException("Aurien index");
     f.tris[i]=v;
    }
    byte[] mask=r.ReadBytes(m),groups=clips==null?null:r.ReadBytes(m);
    if(groups!=null&&Array.Exists(groups,g=>g>=AurienBones))throw new InvalidDataException("Aurien weights");
    aurienMotion=clips;aurienGroups=groups;AurienMask=mask;aurien=f;dragonCache.Clear();
   }
  }
  static void BuildAurien(Sculpture body,int team,bool show,bool crowded){
   AddModel(body,aurien,AurienAtlas,!show&&team==2,show?.39f:.25f,show?.51f:.29f,show?1.13f:crowded?.68f:.81f);
  }
  // Follow the actual staff tip, including token scale and opposing-team mirroring.
  public static Pt StaffTip(Sculpture actor){
   foreach(var entry in actor.faces.Values){
    if(!(entry is JointBatch j)||j.atlas!=AurienAtlas||j.bone!=12)continue;
    j.Sample(actor,0,out var origin,out var x,out var y,out var z);
    float d=16*j.cs-26*j.sn;
    var local=Add(origin,Mul(x,j.mirror*j.size*(26*j.cs+16*j.sn)));
    local=Add(local,Mul(y,7+j.size*(98*j.ct+d*j.st)));
    local=Add(local,Mul(z,j.size*(d*j.ct-98*j.st)));
    return Add(V(actor.x,actor.y,actor.z),actor.TurnPoint(local));
   }
   return V(actor.x,actor.y+65,actor.z);
  }
  public static Pt DragonMouth(Sculpture actor){
   foreach(var item in actor.faces.Values)if(item is DragonBatch batch){
    Pt Lip(JointBatch b){
     b.Sample(actor,0,out var o,out var x,out var y,out var z);
     float d=2.22f*b.cs-.16f*b.sn;
     var anchor=Add(o,Mul(x,b.mirror*b.size*(.16f*b.cs+2.22f*b.sn)));
     anchor=Add(anchor,Mul(y,7+b.size*(2.55f*b.ct+d*b.st)));
     return Add(anchor,Mul(z,b.size*(d*b.ct-2.55f*b.st)));
    }
    var local=Add(Mul(Lip(batch.bones[3]),.45f),Mul(Lip(batch.bones[4]),.55f));
    return Add(V(actor.x,actor.y,actor.z),actor.TurnPoint(local));
   }
   return V(actor.x,actor.y+48,actor.z);
  }
  // IGN2: battle 0..3, showcase 4..7. Six floats per vertex, three indices per triangle.
  public static void LoadIgnis(byte[] data){
   var forms=new DragonMesh[8];float[][][] actions=null;
   using(var r=new BinaryReader(new MemoryStream(data,false))){
    if(r.ReadInt32()!=0x324E4749)throw new InvalidDataException("Ignis mesh header");
    for(int j=0;j<forms.Length;j++){
     int n=r.ReadInt32(),m=r.ReadInt32();
     if(n<=0||n>180000||m<=0||m>(j<4?150000:220000))throw new InvalidDataException("Ignis mesh size");
     var f=forms[j]=new DragonMesh{pos=new Pt[n],norm=new Pt[n],tris=new int[m*3]};
     for(int i=0;i<n;i++){
      f.pos[i]=V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
      f.norm[i]=V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
     }
     for(int i=0;i<m*3;i++){
      int v=r.ReadInt32();
      if(v<0||v>=n)throw new InvalidDataException("Ignis index");
      f.tris[i]=v;
     }
    }
    if(r.BaseStream.Position<data.Length){
     if(r.ReadUInt32()!=0x31475244)throw new InvalidDataException("Ignis rig");
     foreach(var form in forms){
      form.binding=r.ReadBytes(form.pos.Length*3);
      if(form.binding.Length!=form.pos.Length*3)throw new EndOfStreamException();
      for(int k=0;k<form.binding.Length;k+=3)
       if(form.binding[k]>=16||form.binding[k+1]>=16)throw new InvalidDataException("Ignis weight");
     }
     actions=new float[4][][];
     for(int form=0;form<4;form++){
      actions[form]=new float[6][];
      for(int slot=0;slot<6;slot++){
       int count=r.ReadInt32();
       if(count<2||count>600)throw new InvalidDataException("Ignis motion");
       var values=actions[form][slot]=new float[count*192];
       for(int k=0;k<values.Length;k++){
        float val=r.ReadSingle();
        if(float.IsNaN(val)||float.IsInfinity(val))throw new InvalidDataException("Ignis pose");
        values[k]=val;
       }
      }
     }
    }
    if(r.BaseStream.Position!=data.Length)throw new InvalidDataException("Ignis trailing data");
   }
   dragonMotion=actions;ignis=forms;dragonCache.Clear();
  }
  static void BuildIgnis(Sculpture a,Form form,int team,bool show,bool crowded){
   int atlas=(int)form+(show?4:0);var data=ignis[atlas];
   bool flip=!show&&team==2;
   float yaw=form==Form.Weak?.43f:.69f;
   float tilt=show?.45f:.26f;

   float size=(show?28.5f:crowded?17.8f:21.5f)*(form==Form.Complete?.82f:1);
   AddModel(a,data,atlas,flip,yaw,tilt,size);
  }
  static void AddModel(Sculpture a,DragonMesh data,int atlas,bool flip,float yaw,float tilt,float size){
   float cs=(float)Math.Cos(yaw),sn=(float)Math.Sin(yaw),ct=(float)Math.Cos(tilt),st=(float)Math.Sin(tilt);
   Pt Turn(Pt p){
    float z=p.z*cs-p.x*sn;
    return V((flip?-1:1)*(p.x*cs+p.z*sn),p.y*ct+z*st,z*ct-p.y*st);
   }
   var p=new Pt[data.pos.Length];var normals=new Pt[p.Length];
   for(int i=0;i<p.Length;i++){
    p[i]=Add(Mul(Turn(data.pos[i]),size),V(0,7,0));
    normals[i]=Turn(data.norm[i]);
   }
   var t=data.tris;
   // Split the expanded UV seams into batches below 65535 vertices for both renderers.
   SmoothGroup output=null;
   int triangles=t.Length/3;
   float height=4*((triangles+511)/512);
   const int batch=20000;
   if(data.binding!=null){
    // Preserve the original triangle IDs for the emissive mask. Only skin joint seams per vertex.
    var ids=new List<int>[17];var joints=new JointBatch[16];
    for(int j=0;j<17;j++){
     ids[j]=new List<int>();
     if(j<16)joints[j]=new JointBatch{atlas=atlas,bone=j,mirror=flip?-1:1,size=size,cs=cs,sn=sn,ct=ct,st=st};
    }
    var weights=data.binding;
    int Rigid(int v)=>weights[3*v+2]==0?weights[3*v]:16;
    for(int j=0;j<triangles;j++){
     int b=Rigid(t[j*3]);
     ids[b==Rigid(t[j*3+1])&&b==Rigid(t[j*3+2])?b:16].Add(j);
    }
    int id=0;
    for(int b=0;b<17;b++)for(int start=0;start<ids[b].Count;start+=batch){
     int n=Math.Min(batch,ids[b].Count-start);
     var mesh=new DragonBatch{bone=b,atlas=atlas,size=size,cs=cs,sn=sn,ct=ct,st=st,mirror=flip?-1:1,
      source=new int[n],vertexIds=b==16?new int[3*n]:null,bones=joints,binding=b==16?new byte[9*n]:null,Capacity=3*n};
     mesh.normals.Capacity=mesh.uv.Capacity=3*n;
     for(int j=0;j<n;j++){
      int f=mesh.source[j]=ids[b][start+j];
      for(int h=0;h<3;h++){
       int corner=flip&&h!=0?3-h:h,v=t[3*f+corner];
       if(b==16){mesh.vertexIds[3*j+h]=v;Buffer.BlockCopy(weights,3*v,mesh.binding,9*j+3*h,3);}
       mesh.Vertex(p[v],normals[v],(4*(f%512)+1.5f+(corner==1?1:0))/2048,(4*(f/512)+1.5f+(corner==2?1:0))/height);
      }
     }
     a.faces[0xFFFFFF-id++]=mesh;
    }
    return;
   }
   var groups=atlas==AurienAtlas?aurienGroups:null;
   // The two boots share the static group. Separate them under the robe for the fall.
   int Boot(int tri){
    if(groups==null||groups[tri]!=0)return 0;
    var v=data.pos[t[3*tri]];
    return v.y>26?0:v.x<0?-1:1;
   }
   int end=0,segment=0;
   for(int i=0;i<triangles;i++){
    if(i==end){
     end=Math.Min(i+batch,triangles);
     if(groups!=null){
      int j=i+1;
      while(j<end&&groups[j]==groups[i]&&Boot(j)==Boot(i))j++;
      end=j;
     }
     int capacity=3*(end-i);
     output=groups==null?new SmoothGroup():new JointBatch{boot=Boot(i),bone=groups[i],size=size,mirror=flip?-1:1,cs=cs,sn=sn,ct=ct,st=st};
     output.atlas=atlas;output.firstTriangle=i;output.Capacity=capacity;
     output.normals.Capacity=output.uv.Capacity=capacity;
     a.faces[0xFFFFFF-segment++]=output;
    }
    int u=t[3*i],v=t[3*i+1],w=t[3*i+2];
    float x=(i%512)*4+1.5f,y=(i/512)*4+1.5f;
    output.Vertex(p[u],normals[u],x/2048f,y/height);
    if(!flip)output.Vertex(p[v],normals[v],(x+1)/2048f,y/height);
    output.Vertex(p[w],normals[w],x/2048f,(y+1)/height);
    if(flip)output.Vertex(p[v],normals[v],(x+1)/2048f,y/height);
   }
  }
 }
}

