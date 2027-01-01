using System;
namespace FateInHand.Play {
 public partial class Sky {
  public const int MortAtlas=10;
  static GelPiece[] mort;
  public static bool MortLoaded=>mort!=null;
  static int mortHeight;
  // MRT2 stores the Blender skin matrices at 30 Hz, then the original MRT1 mesh.
  static float[][] motion;
  const int BoneCount=23, Stride=12*BoneCount;
  public static void LoadMort(byte[] data){
   float[][] clips=null;
   using(var r=new System.IO.BinaryReader(new System.IO.MemoryStream(data,false))){
    if(r.ReadUInt32()==0x3254524d){
     if(r.ReadInt32()!=BoneCount||r.ReadInt32()!=5)throw new System.IO.InvalidDataException("Mort rig");
     clips=new float[5][];
     for(int i=0;i<clips.Length;i++){
      int count=r.ReadInt32();
      if(count<2||count>600)throw new System.IO.InvalidDataException("Mort frames");
      var keys=clips[i]=new float[count*Stride];
      for(int j=0;j<keys.Length;j++){
       float value=r.ReadSingle();
       if(float.IsNaN(value)||float.IsInfinity(value))throw new System.IO.InvalidDataException("Mort pose");
       keys[j]=value;
      }
     }
     data=r.ReadBytes((int)(data.Length-r.BaseStream.Position));
    }
   }
   mort=ReadPaintedMesh(data,0x3154524D,768,clips==null?0:BoneCount-1,out mortHeight);
   motion=clips;dragonCache.Clear();
  }
  public enum Motion { Idle, Strike, Venom, Hit, Throw, Silence, Pull, Hop, Absorb, Rebirth, Melt, Transform, Defeat }
  public class JointBatch:SmoothGroup {
   public int bone;
   public float depthBase;
   public bool reserve;
   void SampleGel(Sculpture owner,double seconds,out Pt origin,out Pt x,out Pt y,out Pt z){
    var action=owner.gelReborn?Motion.Rebirth:owner.clip;
    if(reserve&&action!=Motion.Rebirth){
     origin=x=y=z=V(0,0,0);return;
    }
    int slot=action==Motion.Hop?1:action==Motion.Strike?2:action==Motion.Absorb?3:action==Motion.Hit?4:action==Motion.Rebirth?5:action==Motion.Melt?6:0;
    var keys=gelMotion[slot];
    double t=owner.gelReborn?1:slot==0?(seconds*.25+owner.idleOffset)%1:owner.phase;
    double frame=Math.Min(1,Math.Max(0,t))*(keys.Length/GelStride-1);
    int a=Math.Min((int)frame,keys.Length/GelStride-2),i=a*GelStride+bone*12;
    float f=(float)(frame-a);
    float M(int k)=>keys[i+k]+(keys[i+k+GelStride]-keys[i+k])*f;
    Pt Turn(float u,float v,float w){
     float d=w*cs-u*sn;
     return V(mirror*(u*cs+w*sn),v*ct+d*st,d*ct-v*st);
    }
    x=Mul(Turn(M(0),M(4),M(8)),mirror);
    y=Turn(M(1),M(5),M(9));z=Turn(M(2),M(6),M(10));
    origin=Sky.Add(V(0,7,depthBase),Mul(Turn(M(3),M(7),M(11)),size));
    if(this is Bubble bead&&bead.dragon&&slot!=5)
     origin=Sky.Add(origin,Mul(y,size*(bead.index==1?4.35f:bead.index==7?-1.25f:0)));
   }
   public float size,mirror,cs,sn,ct,st;
   // Express Blender motion in the same tilted, mirrored space as the cached bind mesh.
   public void Sample(Sculpture owner,double seconds,out Pt origin,out Pt x,out Pt y,out Pt z){
    if(atlas==MimicAtlas){SampleGel(owner,seconds,out origin,out x,out y,out z);return;}
    bool wizard=atlas==AurienAtlas;
    int slot=owner.clip==Motion.Silence?2:owner.clip==Motion.Pull?4:(int)owner.clip;
    bool dragon=atlas<8;
    if(dragon)slot=owner.clip==Motion.Hop?1:owner.clip==Motion.Strike?2:owner.clip==Motion.Hit?3:owner.clip==Motion.Transform?4:owner.clip==Motion.Defeat?5:0;
    var clip=dragon?dragonMotion[atlas%4][slot]:(wizard?aurienMotion:motion)[slot];
    int stride=dragon?192:wizard?AurienBones*12:Stride;
    double phase=owner.clip==Motion.Idle?(seconds*.25+owner.idleOffset)%1:owner.phase;
    double frame=Math.Max(0,Math.Min(1,phase))*(clip.Length/stride-1);
    int a=Math.Min((int)frame,clip.Length/stride-2);
    float f=(float)(frame-a);
    int offset=a*stride+bone*12;
    // Switch grip variants on a frame boundary instead of scaling them through each other.
    bool Hidden(int j)=>Math.Abs(clip[j])+Math.Abs(clip[j+1])+Math.Abs(clip[j+2])<.001f;
    if(bone!=22&&Hidden(offset)!=Hidden(offset+stride))f=f<.5f?0:1;
    // Ease in and out of the current idle cycle without jumping to its first frame.
    float weight=owner.clipWeight;
    var idle=dragon?dragonMotion[atlas%4][0]:wizard?aurienMotion[0]:null;
    int idleOffset=0;float mix=0;
    if(weight<1&&idle!=null){
     double t=(seconds*.25+owner.idleOffset)%1*(idle.Length/stride-1);
     int i=Math.Min((int)t,idle.Length/stride-2);
     idleOffset=i*stride+bone*12;mix=(float)(t-i);
    }
    float M(int k){
     int j=offset+k;
     float pose=clip[j]+(clip[j+stride]-clip[j])*f;
     if(weight>=1||idle==null)return pose;
     int i=idleOffset+k;
     float rest=idle[i]+(idle[i+stride]-idle[i])*mix;
     return rest+(pose-rest)*weight;
    }
    Pt Forward(float i,float j,float k){
     float depth=k*cs-i*sn;
     return V(mirror*(i*cs+k*sn),j*ct+depth*st,depth*ct-j*st);
    }
    Pt Axis(float i,float j,float k){
     float d=j*st+k*ct;
     float u=mirror*i*cs-d*sn,v=j*ct-k*st,w=mirror*i*sn+d*cs;
     return Forward(M(0)*u+M(1)*v+M(2)*w,M(4)*u+M(5)*v+M(6)*w,M(8)*u+M(9)*v+M(10)*w);
    }
    x=Axis(1,0,0);y=Axis(0,1,0);z=Axis(0,0,1);
    var shift=Forward(M(3),M(7),M(11));
    // Replace only the free-flight translation. Retain the baked spin and mirrored throw.
    bool close=owner.clip==Motion.Venom;
    int flight=close?7:11;
    if(!wizard&&!dragon&&bone==6&&(close||owner.clip==Motion.Throw)&&frame>=10&&frame<10+flight+.5){
     float t=(float)Math.Min(1,(frame-10)/flight);
     int j=10*Stride+bone*12;
     float Center(int row)=>20.75f*clip[j+row]+88.11f*clip[j+row+1]+10*clip[j+row+2]+clip[j+row+3];
     var from=Forward(Center(0),Center(4),Center(8));
     var anchor=Forward(20.75f,88.11f,10);
     var dst=owner.TurnPoint(owner.throwTarget,true);
     float arc=4*t*(1-t)*(close?13f:36+.1f*(float)Math.Sqrt(dst.x*dst.x+dst.z*dst.z));
     origin=V((1-t)*size*from.x+t*dst.x,(1-t)*(7+size*from.y)+t*dst.y+arc,(1-t)*(7+size*from.z)+t*dst.z);
     origin=Sky.Add(origin,Mul(x,-size*anchor.x));
     origin=Sky.Add(origin,Mul(y,-7-size*anchor.y));
     origin=Sky.Add(origin,Mul(z,-7-size*anchor.z));
     return;
    }
    if(wizard||dragon){
     origin=V(size*shift.x-7*y.x,size*shift.y+7-7*y.y,size*shift.z-7*y.z);
     return;
    }
    origin=V(size*shift.x-7*(y.x+z.x),size*shift.y+7-7*(y.y+z.y),size*shift.z+7-7*(y.z+z.z));
   }
  }

  static void BuildMort(Sculpture body,int team,bool show,bool crowded){
   bool flip=!show&&team==2;
   float tilt=show?.56f:.48f,size=show?1.31f:crowded?.83f:1.0f;
   float ct=(float)Math.Cos(tilt),st=(float)Math.Sin(tilt);
   float yaw=show?0:.11f,cs=(float)Math.Cos(yaw),sn=(float)Math.Sin(yaw);
   Tile(body,2).Quad(V(-24,7.1f,22),V(24,7.1f,22),V(24,7.1f,-22),V(-24,7.1f,-22),0,0,1,1);
   SmoothGroup batch=null;
   int segment=0;
   foreach(var piece in mort){
    if(motion!=null)batch=null;
    for(int j=0;j<piece.indices.Length;j++){
     if(batch==null||batch.Count==60000){
      batch=piece.group==0?new SmoothGroup{atlas=MortAtlas}:new JointBatch{atlas=MortAtlas,bone=piece.group,size=size,mirror=flip?-1:1,cs=cs,sn=sn,ct=ct,st=st};
      body.faces[0xEC0000+segment++]=batch;
     }
     int t=piece.first+j/3,c=j%3;
     if(flip&&c!=0)c=3-c;
     var v=piece.p[piece.indices[j-j%3+c]];
     float depth=v.z*cs-v.x*sn;
     var pt=V((flip?-1:1)*size*(v.x*cs+v.z*sn),7+size*(v.y*ct+depth*st),7+size*(depth*ct-v.y*st));
     batch.Vertex(pt,V(0,0,1),((t%512)*4+1.5f+(c==1?1:0))/2048,((t/512)*4+1.5f+(c==2?1:0))/mortHeight);
    }
   }
  }
 }
}
