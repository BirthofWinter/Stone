using System;
using System.Collections.Generic;
using FateInHand.Core;
namespace FateInHand.Play {
 public partial class Table {
  const double tau=Math.PI*2;
  static float Sin(double t)=>(float)Math.Sin(t);
  static float Cos(double t)=>(float)Math.Cos(t);
  static float Unit(float t)=>Math.Max(0,Math.Min(1,t));
  void ResetPose(){
   moteCount=0;
   for(int i=0;i<sky.pawns.Count;i++){
    var p=sky.pawns[i];if(p==null)continue;
    p.salute=p.bow=p.collapse=p.fallPitch=p.fallTurn=0;p.ringScale=1;
    p.clip=Sky.Motion.Idle;p.phase=0;p.clipWeight=1;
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
  void Fall(Sculpture body,Hero hero,Pt origin,float s){
   body.ringScale=1-Ease((s-.26f)/.42f);
   body.yaw=0;
   float buckle=Ease(s/.31f);
   float direction=origin.x>Sky.Island((int)places[beat.a],roster.Length).x?1:-1;
   if(hero==Hero.Mimic){
    // Stop the melt clip before its final dissolve. Only final death gets this pose.
    body.gelReborn=false;body.clip=Sky.Motion.Melt;
    body.phase=.63f*Ease(s/.87f);
    if(!Sky.GelAnimated){body.sy=1-.79f*buckle;body.sx=body.sz=1+.44f*buckle;}
    body.y+=2.8f*Ease(s/.72f);
    return;
   }
   bool dragon=hero==Hero.Ignis;
   body.clip=dragon?Sky.Motion.Defeat:Sky.Motion.Hit;
   if(body.ragdoll==null){
    bool adult=dragon&&game.d.Fighters[beat.a].Form==Form.Complete;
    float impulse=0;
    if(beat.impactSeat>=0){
     var source=to[beat.impactSeat];
     float dx=origin.x-source.x,dz=origin.z-source.z;
     impulse=(dx*.8f+dz*.6f)/Math.Max(1,(float)Math.Sqrt(dx*dx+dz*dz));
    }
    body.ragdoll=new Ragdoll(body,origin,direction,impulse,dragon,adult);
   }
   body.ragdoll.Advance(body,s);
  }
  void Pose(float s){
   ResetPose();
   int a=beat.a,b=beat.b;
   var actor=sky.pawns[a];var victim=sky.pawns[b];
   if(actor==null||victim==null)return;
   Pt src=to[a],dst=to[b];
   float dx=dst.x-src.x,dz=dst.z-src.z;
   float len=Math.Max(1,(float)Math.Sqrt(dx*dx+dz*dz));
   float v=Unit(s/Beat.Contact),after=Unit((s-Beat.Contact)/(1-Beat.Contact)),pulse=Sin(s*Math.PI),impact=Sin(after*Math.PI);
   Fx k=beat.kind;
   bool dragon=Sky.IgnisAnimated&&roster[a]==Hero.Ignis;
   if(dragon){
    actor.phase=s;
    if(k==Fx.Claw||k==Fx.Breath||k==Fx.Bounce)actor.clip=Sky.Motion.Strike;
    if(k==Fx.Transform){
     actor.clip=Sky.Motion.Transform;actor.clipWeight=Window(s,0,.036f,.91f,1);
     float start=game.d.Fighters[a].Form==Form.Normal?.555f:.365f;
     actor.phase=swapped?Unit((s-start)/(1-start)):Unit(s/.31f);
    }

   }
   bool slime=Sky.GelAnimated&&roster[a]==Hero.Mimic;
   if(k==Fx.Copy&&Sky.GelAnimated&&roster[b]==Hero.Mimic){
    victim.clip=Sky.Motion.Absorb;victim.phase=s;
   }
   bool doctor=k==Fx.Poison&&roster[a]==Hero.Mort;
   bool ranged=doctor&&game.d.Fighters[a].Place!=game.d.Fighters[b].Place;
   if(k==Fx.Blade||k==Fx.Poison||k==Fx.Bolt){
    actor.clip=k==Fx.Poison?Sky.Motion.Venom:Sky.Motion.Strike;
    actor.phase=s;
    if(doctor){
     actor.clip=ranged?Sky.Motion.Throw:Sky.Motion.Venom;
     // Both throws land at the start of the victim reaction.
     actor.phase=ranged
      ?(s<.25f?40*s:s<Beat.Contact?10+(s-.25f)*11/(Beat.Contact-.25f):21+18*after)/39
      :(s<.30f?10*s/.30f:s<Beat.Contact?10+(s-.30f)*7/(Beat.Contact-.30f):17+16*after)/33;
     actor.throwTarget=new Pt(dx+(beat.failed?38:0),dst.y-src.y+52,dz);
    }
   }
   if(a!=b&&!beat.failed&&s>=Beat.Contact&&(beat.Attack||k==Fx.Poison)){
    victim.clip=Sky.Motion.Hit;victim.phase=after;
    // Apply recoil before effect-specific early returns. Keep rigid equipment at full scale.
    if(beat.Attack){
     float recoil=impact*(1-after);
     float push=recoil*(k==Fx.Breath?28:k==Fx.Bolt?16:21);
     victim.x+=dx/len*push;victim.z+=dz/len*push;
     if(roster[b]!=Hero.Mimic)victim.y+=5*recoil;
    }
   }
   bool mage=roster[a]==Hero.Aurien;
   if(mage&&(k==Fx.Silence||k==Fx.Pull)){
    actor.clip=k==Fx.Pull?Sky.Motion.Pull:Sky.Motion.Silence;
     actor.clipWeight=Window(s,0,.065f,.9f,1);
    actor.phase=s;
   }
   if(k==Fx.Travel||k==Fx.Pull){
    float t=s*s*(3-2*s);
    for(int i=0;i<sky.pawns.Count;i++){
     var p=sky.pawns[i];if(p==null)continue;
     bool magic=k==Fx.Pull||roster[i]==Hero.Aurien||roster[i]==Hero.Mort;
     bool travel=from[i].x!=to[i].x||from[i].z!=to[i].z;
     if(!travel&&k!=Fx.Pull)continue;
     float w=magic?(s<.5f?0:1):t;
     p.x=from[i].x+(to[i].x-from[i].x)*w;p.z=from[i].z+(to[i].z-from[i].z)*w;
     if(k==Fx.Pull&&i!=a){
      // Draw the old seat into the singularity, then ease out to the assigned seat.
      Pt center=Sky.Island((int)places[a],roster.Length);
      Pt seat=s<.5f?from[i]:to[i];
      float u=s<.5f?Unit((s-.09f)/.41f):Unit((.96f-s)/.46f);
      float pull=u*u*(3-2*u),curl=Sin(pull*Math.PI)*.19f;
      float ox=seat.x-center.x,oz=seat.z-center.z;
      p.x=center.x+ox*(1-pull)-oz*curl;
      p.z=center.z+oz*(1-pull)+ox*curl;
      p.y+=pull*43;
      p.sx=p.sy=p.sz=1-pull*pull;
      continue;
     }
     if(magic){
      // Leave the wind-up visible before the caster changes platforms.
      float fade=k==Fx.Pull&&mage&&i==a?Sin(Unit((s-.34f)/.32f)*Math.PI):pulse;
      if(k==Fx.Pull){
       // Finish shrinking before switching platforms, then accelerate gently out of the portal.
       float scale=s<.5f?1-Ease((s-.34f)/.15f):Ease((s-.51f)/.17f);
       p.sx=p.sy=p.sz=scale;
      }else{p.sx=p.sz=1-fade;p.sy=1-fade*.83f;}
      if(k!=Fx.Pull)for(int j=0;j<10;j++){
       double angle=j*tau/10+s*7;
       Dot(roster[i]==Hero.Mort?4:2,p.x+Cos(angle)*31,p.y+8+pulse*(20+j%4*13),p.z+Sin(angle)*31,5*pulse,2);
      }
     }else{
      p.y+=4*t*(1-t)*(roster[i]==Hero.Ignis?45:30);
      if(roster[i]==Hero.Ignis){p.clip=Sky.Motion.Hop;p.phase=s;}
      if(roster[i]==Hero.Mimic&&Sky.GelAnimated){
       float air=Unit((s-.184f)/.513f);
       p.clip=Sky.Motion.Hop;p.phase=s;p.y=to[i].y;
       p.x=from[i].x+(to[i].x-from[i].x)*air;
       p.z=from[i].z+(to[i].z-from[i].z)*air;
      }else if(roster[i]==Hero.Mimic){
       // Land early to let the gel settle before handing off to the next beat.
       float air=Unit((s-.12f)/.66f),flight=4*air*(1-air);
       p.y=to[i].y+30*flight;
       float settle=Unit((s-.78f)/.22f);
       float squeeze=.16f*Sin(Unit(s/.15f)*Math.PI)+.22f*Sin(settle*tau)*(1-settle);
       p.sy=1+.23f*flight-squeeze;
       p.sx=p.sz=1/(float)Math.Sqrt(p.sy);
      }
     }
    }
    return;
   }
   if(k==Fx.Death){Fall(actor,roster[a],src,s);return;}
   if(k==Fx.Rebirth){
    bool revive=true;
    if(slime){
     actor.clip=revive?Sky.Motion.Rebirth:Sky.Motion.Melt;actor.phase=s;
     if(revive&&s>.345f&&s<.775f){
      float gather=Unit((s-.345f)/.43f);
      float radius=36*(1-gather)+4;
      for(int j=0;j<12;j++){
       double angle=j*tau/12+2.7*gather;
       Dot(j%3==0?5:2,src.x+Cos(angle)*radius,src.y+9+gather*7,src.z+Sin(angle)*radius,1.85f*Sin(gather*Math.PI));
      }
     }
     return;
    }
    if(dragon){
     float fade=1-Unit((s-.55f)/.41f);
     actor.sx=actor.sz=actor.sy=fade;
     Burst(src,0,Unit((s-.49f)/.51f));return;
    }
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
   if(k==Fx.Silence||k==Fx.Copy||k==Fx.Transform)return;
   if(k==Fx.Cleanse||k==Fx.Collapse){
    int color=4;
    Orbit(dst,color,s,28+23*pulse);
    for(int j=0;j<22;j++){
     double a1=j*2.4+s*6;
     float f=(s*2+j*.137f)%1;
     Dot(color==0?1:5,dst.x+Cos(a1)*37,dst.y+f*103,dst.z+Sin(a1)*37,(1-f)*9*pulse,2.9f);
    }

    if(k==Fx.Cleanse||k==Fx.Collapse)victim.sy=1-.35f*pulse;
    return;
   }
   if(doctor){
    if(s>=Beat.Contact)Burst(beat.failed?new Pt(dst.x+38,dst.y,dst.z):dst,beat.failed?3:4,after);
    return;
   }
   if(slime&&k==Fx.Bounce){
    actor.clip=Sky.Motion.Strike;actor.phase=s;
    // Hold contact while the gel compresses, then rebound and settle in place.
    float travel=s<Beat.Contact?Unit((s-.186f)/(Beat.Contact-.186f)):1-Unit((s-.565f)/.218f);
    float reach=Math.Max(0,len-40)*travel;
    actor.x+=dx/len*reach;actor.z+=dz/len*reach;
    Burst(dst,2,after,36);return;
   }
   bool contact=k==Fx.Claw||k==Fx.Blade||k==Fx.Bounce;
   if(contact){
    float t=s<Beat.Contact?v*v:1-after*after*(3-2*after);
    float distance=Math.Max(0,len-(k==Fx.Bounce?43:k==Fx.Blade?63:58));
    actor.x+=dx/len*distance*t;actor.z+=dz/len*distance*t;
    actor.y+=Sin(t*Math.PI)*(k==Fx.Bounce?33:10);
    if(k==Fx.Bounce){
     float rebound=Unit((s-.79f)/.21f);
     actor.sy=1+.26f*Sin(t*tau)-.17f*Sin(rebound*tau)*(1-rebound);
     actor.sz=actor.sx=1/(float)Math.Sqrt(actor.sy);
    }
   }else{
    if(k==Fx.Breath){
     if(slime){actor.clip=Sky.Motion.Absorb;actor.phase=s;}
     return; // PaintLight owns the shared breath for both casters.
    }
    if(k==Fx.Bolt&&mage){
     // Release at the forward wrist snap. Lock the projectile source at release.
     float phase=actor.phase;
     actor.phase=Math.Min(.30f,phase);
     var tip=Sky.StaffTip(actor);
     actor.phase=phase;
     if(s<.30f)Dot(2,tip.x,tip.y,tip.z,8*s/.30f);
     for(int j=0;j<15;j++){
      float u=(s-.30f)/(Beat.Contact-.30f)-j*.043f;
      if(u<0||u>1)continue;
      float arc=4*u*(1-u);
      Dot(j%3==0?5:2,tip.x+(dst.x-tip.x)*u,tip.y+(dst.y+48-tip.y)*u+12*arc,tip.z+(dst.z-tip.z)*u,j==0?10:5-j*.27f);
     }
     Burst(dst,2,after);return;
    }
    int count=k==Fx.Copy?34:17;
    for(int j=0;j<count;j++){
     float t=s/Beat.Contact-j*.018f;
     if(t<0||t>1)continue;
     double theta=t*14+j*2.4;
     float spread=k==Fx.Copy?18:4;
     float h=k==Fx.Poison?Math.Min(83,len*.19f):k==Fx.Bolt?26:7;
     float y=src.y+48+4*t*(1-t)*h;
     int color=k==Fx.Poison?4:k==Fx.Copy?j%6:2;
     float r=k==Fx.Copy?5:j==0?12:6-j*.27f;
     Dot(color,src.x+t*dx+Cos(theta)*spread,y+Sin(theta)*spread,src.z+t*dz+Sin(theta*.8)*spread,r,k==Fx.Poison?1.3f:1);
    }
   }
   if(beat.failed){Burst(dst,3,after,38);return;}
   if(k==Fx.Copy){Orbit(dst,2,s,40,26*pulse);if(victim.clip!=Sky.Motion.Absorb)victim.sy=1+.16f*pulse;return;}
   if(k==Fx.Poison){Burst(dst,4,after);return;}
   Burst(dst,k==Fx.Bolt?2:k==Fx.Blade?5:1,after);
  }
 }
}


