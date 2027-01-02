using System;
using System.IO;
using System.Collections.Generic;
using FateInHand.Core;
namespace FateInHand.Play {
 public partial class Sky {
  public const int MimicAtlas=9;
  // Body, sleeping spirit, rebirth, idle eyes, drake eyes, three jewels, drake ornaments, whiskers, drifting bubbles.
  sealed class GelPiece {public int group,first; public Pt[] p;public int[] indices;}
  // Motion is local to the pawn so it follows squashing, mirroring and travel.
  public sealed class Bubble:JointBatch {
   public int index;

   public bool dragon;
   public Pt Offset(double seconds,int seed){
    double t=seconds*(.73+.077*((index*7)%9))+index*2.39996+seed*.91;
    double amplitude=index==8?2.35:index==11?2.02:index==5?1.75:index==1||index==9||index==13?1.37:.48+.13*(index%4);
    float rise=(float)(size*amplitude*(.82*Math.Sin(t)+.18*Math.Sin(.47*t+.52)));
    float drift=(float)(size*Math.Min(.55,.34*amplitude)*Math.Sin(.61*t+1.31));
    // Leave space for the raised tail on the left of the transformed body.
    if(dragon&&index==1)rise+=size*4.35f;
    if(dragon&&index==7)rise-=size*1.25f;
    return new Pt(drift,ct*rise,-st*rise);
   }
  }
  const int GelStride=25*12;
  static float[][] gelMotion;
  static byte[] gelBones;
  public static bool GelAnimated=>gelMotion!=null;
  static GelPiece[] gel;
  static int gelHeight;
  static readonly Dictionary<int,SmoothGroup> gelCache=new Dictionary<int,SmoothGroup>();
  public static void LoadMimic(byte[] data){
   float[][] clips=null;byte[] weights=null;
   using(var r=new BinaryReader(new MemoryStream(data,false))){
    if(r.ReadUInt32()==0x324D494D){
     if(r.ReadInt32()!=25||r.ReadInt32()!=7)throw new InvalidDataException("Gel rig");
     clips=new float[7][];
     for(int j=0;j<7;j++){
      int n=r.ReadInt32();
      if(n<2||n>600)throw new InvalidDataException("Gel clip");
      var values=clips[j]=new float[n*GelStride];
      for(int k=0;k<values.Length;k++){
       float v=r.ReadSingle();
       if(float.IsNaN(v)||float.IsInfinity(v))throw new InvalidDataException("Gel sample");
       values[k]=v;
      }
     }
     int count=r.ReadInt32();
     if(count<1||count>256)throw new InvalidDataException("Gel bindings");
     weights=r.ReadBytes(count);
     if(Array.Exists(weights,b=>b>=25))throw new InvalidDataException("Gel bone");
     data=r.ReadBytes((int)(r.BaseStream.Length-r.BaseStream.Position));
    }
   }
   var mesh=ReadPaintedMesh(data,0x314D494D,256,10,out int height);
   if(weights!=null&&weights.Length!=mesh.Length)throw new InvalidDataException("Gel weight count");
   gel=mesh;gelHeight=height;gelMotion=clips;gelBones=weights;
   gelCache.Clear();
  }
  static GelPiece[] ReadPaintedMesh(byte[] data,uint signature,int maxPieces,int maxGroup,out int height){
   using(var reader=new BinaryReader(new MemoryStream(data,false))){
    if(reader.ReadUInt32()!=signature)throw new InvalidDataException("Painted mesh mesh");
    int count=reader.ReadInt32(),first=0;
    if(count<=0||count>maxPieces)throw new InvalidDataException("Painted mesh pieces");
    var parts=new GelPiece[count];
    for(int k=0;k<count;k++){
     int group=reader.ReadInt32(),n=reader.ReadInt32(),m=reader.ReadInt32();
     if(group<0||group>maxGroup||n<1||n>60000||m<1||m>50000||first+m>220000)throw new InvalidDataException("Painted mesh sizes");
     var part=parts[k]=new GelPiece{group=group,first=first,p=new Pt[n],indices=new int[3*m]};
     for(int j=0;j<n;j++)part.p[j]=V(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
     for(int j=0;j<m*3;j++){
      int ix=reader.ReadInt32();
      if(ix<0||ix>=n)throw new InvalidDataException("Painted mesh index");
      part.indices[j]=ix;
     }
     first+=m;
    }
    if(reader.BaseStream.Position!=data.Length)throw new InvalidDataException("Painted mesh trailing data");
    height=4*((first+511)/512);return parts;
   }
  }
  // The drake slime has no jaw joint. Anchor the shared jet on its front
  // surface below the eyes, using the same deforming body as the gel renderer.
  public static Pt GelBreathOrigin(Sculpture actor){
   var root=V(actor.x,actor.y,actor.z);
   foreach(var part in actor.faces.Values){
    if(!(part is JointBatch body)||body.atlas!=MimicAtlas||body.bone!=0||body.reserve)continue;
    body.Sample(actor,0,out var o,out _,out var up,out var front);
    var muzzle=Add(o,Add(Mul(up,27*body.size),Mul(front,26*body.size)));
    return Add(root,actor.TurnPoint(muzzle));
   }
   return Add(root,actor.TurnPoint(V(0,40,21)));
  }
  static void BuildMimic(Sculpture a,int team,bool show,bool crowded,bool revived,Form form,int kits,bool casting){
   bool dragon=form!=Form.Initial;
   int jewels=(kits&3)|((kits&8)>>1);
   int count=(jewels&1)+((jewels>>1)&1)+(jewels>>2);
   int rank=0,slot=0;
   bool flip=!show&&team==2;
   int pose=show?0:(crowded?3:1)+(flip?1:0);
   float size=show?1.38f:crowded?.83f:1f;
   float tilt=show?.54f:.40f,yaw=show?.12f:.16f;
   float cs=(float)Math.Cos(yaw),sn=(float)Math.Sin(yaw),ct=(float)Math.Cos(tilt),st=(float)Math.Sin(tilt);
   float w=revived?15:27;
   Tile(a,2).Quad(V(-w,7.1f,w),V(w,7.1f,w),V(w,7.1f,-w),V(-w,7.1f,-w),0,0,1,1);
   for(int g=0;g<=10;g++){
    bool active=revived?g==2:g<2||(GelAnimated&&g==2)||g==10||g==(dragon?4:3)||(g==8&&dragon)||(g==9&&casting)||(g>=5&&g<=7&&(jewels&(1<<(g-5)))!=0);
    if(!active)continue;
    bool jewel=g>=5&&g<=7;
    int place=jewel?rank++:0;
    float x=jewel?(place-(count-1)*.5f)*(count==2?28:14):0;
    if(jewel&&count==1)x=g==5?-14:14;
    float z=jewel?(x==0?26.3f:22.8f):0;
    float y=jewel&&x==0?-2.4f:0;
    Pt Turn(Pt v){
     float side=(v.x+x)*cs+(v.z+z)*sn,depth=(v.z+z)*cs-(v.x+x)*sn;
     return V((flip?-1:1)*size*side,7+size*((v.y+y)*ct+depth*st),(show?7:9)+size*(depth*ct-(v.y+y)*st));
    }
    int key=((pose*11+g)*3+(int)(x/14)+1)*2+(y<0?1:0);
    if(g==10&&dragon)key+=512;
    if(g==2&&!revived)key+=1024;
    int segment=0;
    for(int part=0;part<gel.Length;part++){
     var piece=gel[part];
     if(piece.group!=g)continue;
     for(int start=0;start<piece.indices.Length;start+=60000){
      int id=key*256+segment++;
      if(!gelCache.TryGetValue(id,out var batch)){
       batch=g==10?(SmoothGroup)new Bubble{dragon=dragon,index=segment-1,size=size,ct=ct,st=st}:GelAnimated?(SmoothGroup)new JointBatch():new SmoothGroup();
       if(GelAnimated){
        var joint=(JointBatch)batch;
        joint.bone=gelBones[part];joint.mirror=flip?-1:1;joint.size=size;
        joint.ct=ct;joint.st=st;joint.cs=cs;joint.sn=sn;
        joint.depthBase=show?7:9;joint.reserve=g==2&&!revived;
       }
       batch.atlas=MimicAtlas;
       int limit=Math.Min(start+60000,piece.indices.Length);
       for(int j=start;j<limit;j++){
        int t=piece.first+j/3,c=j%3;
        if(flip&&c!=0)c=3-c;
        var v=piece.p[piece.indices[j-j%3+c]];
        var p=GelAnimated?V((flip?-1:1)*size*(v.x+x),size*(v.y+y),size*(v.z+z)):Turn(v);
        batch.Vertex(p,V(0,0,1),((t%512)*4+1.5f+(c==1?1:0))/2048,((t/512)*4+1.5f+(c==2?1:0))/gelHeight);
       }
       gelCache.Add(id,batch);
      }
      a.faces[0xD00000+slot++]=batch;
     }
    }
   }
  }
 }
}

