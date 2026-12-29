using System;
using System.Collections.Generic;
using FateInHand.Core;
namespace FateInHand.Play {
 public partial class Sky {
  public readonly List<Sculpture> sparks=new List<Sculpture>();
  public void MakeSparks(){
   sparks.Clear();
   foreach(int color in new[]{0xFF632A,0xFFDF78,0x82F6FF,0xB190FF,0xABF648,0xE5FAFF}){
    for(int i=0;i<24;i++){
     var v=New(0,0,0);
     v.Ring(color,0,-1,0,0,1,1,5);
     v.Ring(color,0,0,0,1,0,1,5);
     v.sx=v.sy=v.sz=0;sparks.Add(v);
    }
   }
  }
 }
 public partial class Table {
  const double tau=Math.PI*2;
  readonly int[] used=new int[6];
  static float Sin(double t)=>(float)Math.Sin(t);
  static float Cos(double t)=>(float)Math.Cos(t);
  static float Unit(float t)=>Math.Max(0,Math.Min(1,t));
  void Dot(int color,float x,float y,float z,float r,float stretch=1){
   if(used[color]>=24||r<=0)return;
   var v=sky.sparks[color*24+used[color]++];
   v.x=x;v.y=y;v.z=z;
   v.sx=v.sz=r;v.sy=r*stretch;
  }
  void ResetPose(){
   Array.Clear(used,0,used.Length);
   foreach(var v in sky.sparks)v.sx=v.sy=v.sz=0;
   for(int i=0;i<sky.pawns.Count;i++){
    var p=sky.pawns[i];if(p==null)continue;
    p.x=to[i].x;p.y=to[i].y;p.z=to[i].z;p.sx=p.sy=p.sz=gone[i]?0:1;
   }
  }
  void Burst(Pt c,int color,float s,float range=63){
   if(s<=0||s>=1)return;
   for(int i=0;i<18;i++){
    double a=i*2.4;
    float r=range*(.40f+.65f*s)*(.65f+i%4*.12f);
    Dot(i%3==0?5:color,c.x+Cos(a)*r,c.y+44+s*(56-i%5*9)-40*s*s,c.z+18+Sin(a)*r,6*(1-s),1.7f);
   }
  }
  void Orbit(Pt p,int color,float s,float radius,float lift=0){
   for(int i=0;i<18;i++){
    double a=tau*i/18+s*3.6;
    Dot(color,p.x+Cos(a)*radius,p.y+9+lift+Sin(3*a+s*5)*4,p.z+Sin(a)*radius,i%3==0?4:2,i%3==0?2.2f:1);
   }
  }
  void Pose(float s){
   ResetPose();
   int a=beat.a,b=beat.b;
   var actor=sky.pawns[a];var victim=sky.pawns[b];
   if(actor==null||victim==null)return;
   Pt src=to[a],dst=to[b];
   float dx=dst.x-src.x,dz=dst.z-src.z;
   float len=Math.Max(1,(float)Math.Sqrt(dx*dx+dz*dz));
   float v=Unit(s/.53f),after=Unit((s-.53f)/.47f),pulse=Sin(s*Math.PI),impact=Sin(after*Math.PI);
   Fx k=beat.kind;
   if(k==Fx.Travel||k==Fx.Pull){
    float t=s*s*(3-2*s);
    for(int i=0;i<sky.pawns.Count;i++){
     var p=sky.pawns[i];if(p==null)continue;
     bool magic=k==Fx.Pull||roster[i]==Hero.Aurien||roster[i]==Hero.Mort;
     bool travel=from[i].x!=to[i].x||from[i].z!=to[i].z;
     if(!travel&&k!=Fx.Pull)continue;
     float w=magic?(s<.5f?0:1):t;
     p.x=from[i].x+(to[i].x-from[i].x)*w;p.z=from[i].z+(to[i].z-from[i].z)*w;
     if(magic){
      p.sx=p.sz=1-pulse;p.sy=1-pulse*.83f;
      for(int j=0;j<10;j++){
       double angle=j*tau/10+s*7;
       Dot(k==Fx.Pull?2+j%2:roster[i]==Hero.Mort?4:2,p.x+Cos(angle)*31,p.y+8+pulse*(20+j%4*13),p.z+Sin(angle)*31,5*pulse,2);
      }
     }else{
      p.y+=4*t*(1-t)*(roster[i]==Hero.Ignis?45:30);
      if(roster[i]==Hero.Mimic){p.sy=1+.36f*pulse;p.sx=p.sz=1-.17f*pulse;}
     }
    }
    return;
   }
   if(k==Fx.Rebirth||k==Fx.Death){
    bool revive=k==Fx.Rebirth;
    float f=revive?Unit((s-.32f)/.59f):1-Unit(s*1.37f);
    actor.sx=actor.sz=f;actor.sy=f*(1+.25f*Sin(f*tau));
    for(int j=0;j<38;j++){
     double angle=j*2.4+s*3;
     float q=revive?1-s:s,r=q*(45+j%4*14);
     Dot(revive?2+j%2:3+2*(j%2),src.x+Cos(angle)*r,src.y+q*(62+j%7*10),src.z+Sin(angle)*r,(revive?pulse:1-s)*5,1.8f);
    }
    if(revive)Orbit(src,5,s,46*(1-s)+6);
    return;
   }
   if(k==Fx.Transform||k==Fx.Silence||k==Fx.Cleanse||k==Fx.Collapse){
    int color=k==Fx.Transform?0:k==Fx.Silence?3:4;
    Orbit(dst,color,s,28+23*pulse);
    for(int j=0;j<22;j++){
     double a1=j*2.4+s*6;
     float f=(s*2+j*.137f)%1;
     Dot(color==0?1:color==3?2:5,dst.x+Cos(a1)*37,dst.y+f*103,dst.z+Sin(a1)*37,(1-f)*9*pulse,2.9f);
    }
    if(k==Fx.Transform)actor.y+=25*pulse;
    if(k==Fx.Silence){
     for(int i=0;i<13;i++)Dot(3,dst.x-38+6*i,dst.y+67,dst.z+20,3*pulse);
     victim.sy=1-pulse*.15f;
    }
    if(k==Fx.Cleanse||k==Fx.Collapse)victim.sy=1-.35f*pulse;
    return;
   }
   bool contact=k==Fx.Claw||k==Fx.Blade||k==Fx.Bounce;
   if(contact){
    float t=s<.53f?v*v:1-after*after*(3-2*after);
    float distance=Math.Max(0,len-(k==Fx.Bounce?43:58));
    actor.x+=dx/len*distance*t;actor.z+=dz/len*distance*t;
    actor.y+=Sin(t*Math.PI)*(k==Fx.Bounce?33:10);
    if(k==Fx.Bounce){actor.sy=1+.33f*Sin(t*tau);actor.sz=actor.sx=1-.14f*Sin(t*tau);}
    else for(int i=0;i<24;i++){
     float u=Unit((s-.23f)*2.3f-i*.018f);
     double angle=u*2.75-1.3;
     float r=Sin(u*Math.PI)*4;
     Dot(k==Fx.Claw?i%2:5,dst.x+Sin(angle)*49,dst.y+54+Cos(angle)*26-u*50,dst.z+28,r,1.6f);
    }
   }else{
    int count=k==Fx.Breath?46:k==Fx.Copy?34:17;
    for(int j=0;j<count;j++){
     float t=s/.54f-j*(k==Fx.Breath?.014f:.018f);
     if(t<0||t>1)continue;
     double theta=t*14+j*2.4;
     float spread=k==Fx.Breath?6+t*21:k==Fx.Copy?18:4;
     float h=k==Fx.Poison?Math.Min(83,len*.19f):k==Fx.Bolt?26:7;
     float y=src.y+48+4*t*(1-t)*h;
     int color=k==Fx.Breath?j%2:k==Fx.Poison?4:k==Fx.Copy?j%6:2;
     float r=k==Fx.Breath?9+7*t:k==Fx.Copy?5:j==0?12:6-j*.27f;
     Dot(color,src.x+t*dx+Cos(theta)*spread,y+Sin(theta)*spread,src.z+t*dz+Sin(theta*.8)*spread,r,k==Fx.Poison?1.3f:1);
    }
   }
   if(beat.failed){Burst(dst,3,after,38);return;}
   if(k==Fx.Copy){Orbit(dst,2,s,40,26*pulse);victim.sy=1+.16f*pulse;return;}
   if(k==Fx.Poison){Burst(dst,4,after);return;}
   float recoil=impact*(1-after);
   victim.x+=dx/len*recoil*23;victim.z+=dz/len*recoil*23;
   victim.y+=9*recoil;victim.sy=1-.28f*recoil;victim.sx=victim.sz=1+.14f*recoil;
   Burst(dst,k==Fx.Bolt?2:k==Fx.Breath?0:1,after);
  }
 }
}

