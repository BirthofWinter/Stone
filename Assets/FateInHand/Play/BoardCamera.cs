using System;
using FateInHand.Core;
namespace FateInHand.Play {
 public sealed class BoardCamera {
  public int mode=-1; // -1 overview, -2 follow, otherwise fixed island
  public float x,z,zoom=1;
  float x0,z0,k0,tx,tz,tk;
  long began;
  public int target=-1;
  public void Reset(int size=0){x=x0=tx=0;z=z0=tz=size==4?110:68;zoom=k0=tk=size==2?1.12f:1;mode=target=-1;began=-1000;}
  public void Tick(ICombatSession game,long now,bool wide=false){
   int n=game.d.Fighters.Count;
   int seat=game.d.Actor;
   int desired=mode;
   if(mode==-2){
    if(seat==0 || game.d.Fighters[seat-1].HP.Empty)seat=game.Seat;
    desired=game.d.Fighters[seat-1].HP.Empty?-1:(int)game.d.Fighters[seat-1].Place;
   }
   if(wide)desired=-1;
   int occupants=0;
   if(desired>=0)foreach(var unit in game.d.Fighters)
    if(!unit.HP.Empty&&(int)unit.Place==desired)occupants++;
   bool close=occupants==1||occupants==2;
   float goal=desired<0?(n==2?1.12f:1):close?2.95f:n==2?1.95f:2.08f;
   if(desired!=target||tk!=goal){
    x0=x;z0=z;k0=zoom;began=now;target=desired;
    var p=target<0?new Pt(0,0,0):Sky.Island(target,n);
    tx=p.x;tz=target<0?(n==4?110:68):p.z+(close?-32:25);tk=goal;
   }
   ContinuePan(now);
  }
  public void ContinuePan(long now){
   float f=Math.Min(1,Math.Max(0,(now-began)/460f));
   f=f*f*(3-2*f);
   x=x0+(tx-x0)*f;z=z0+(tz-z0)*f;zoom=k0+(tk-k0)*f;
  }
  public int X(float world)=>640+(int)Math.Round((world-x)*zoom);
  public int Y(float height,float depth)=>360+(int)Math.Round((.6*(depth-z)-.8*height)*zoom);
 }
}


