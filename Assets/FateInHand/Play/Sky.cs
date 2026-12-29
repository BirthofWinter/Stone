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
 const int gold=0xE8BE71,stone=0x566581,navy=0x243451,white=0xF8EBD5;
 Sculpture New(float x,float y,float z){var s=new Sculpture{x=x,y=y,z=z};parts.Add(s);return s;}
 public static Pt Island(int i,int count)=>new Pt((i%2==0?-1:1)*217,0,count==2?32:i<2?-155:174);
 void Land(int i,int n){
  var pos=Island(i,n);var a=New(pos.x,0,pos.z);int r=n==2?173:131;
  a.Ring(0x29324C,0,-96,0,32,r-8,72,12);
  a.Ring(navy,0,-26,0,r-6,r,20);
  a.Ring(gold,0,-9,0,r+1,r+1,3);
  a.Ring(stone,0,-6,0,r,r-3,6);
  a.Ring(0x90B6C2,0,0,0,r-19,r-19,1);
  a.Ring(0x415875,0,1,0,r-22,r-22,1);
  a.Ring(0x637A90,0,2,0,r-43,r-43,1);
  a.Ring(0x536987,0,3,0,r-46,r-46,1);
  for(int j=0;j<12;j++){
   double angle=j*Math.PI/6;
   float dx=(float)Math.Sin(angle),dz=(float)Math.Cos(angle);
   a.Ring(0x39485F,dx*(r-8),-17,dz*(r-8),11,10,17,6);
   a.Ring(0x9C9C9A,dx*(r-8),0,dz*(r-8),9,8,2,6);
  }
  for(int j=0;j<8;j++){
   double t=j*Math.PI/4;
   float x=(float)Math.Cos(t)*(r-31),z=(float)Math.Sin(t)*(r-31);
   a.Ring(gold,x,2,z,6,5,2,4);
  }
  for(int j=0;j<3;j++){
   float x=(i%2==0?-1:1)*(r-31+j*8),z=-61+j*22;
   int h=(j==1?57:27)+(i+j)%3*6;
   a.Ring(0x233653,x,2,z,14,12,h,6);
   a.Ring(gold,x,h,z,13,12,5,6);
   a.Ring(0x73DCDB,x,h+6,z,9,0,19,5);
  }
  for(int j=0;j<12;j++){
   float x=(i%2==0?-1:1)*(r-32+(j%3)*8);
   float z=8+(j/3)*13;
   int h=8+(i*31+j*7)%16;
   a.Ring(j%3==1?0x6C9992:0x2B6C69,x,2,z,7,0,h,5,1,(j%4-2)*5,4);
  }
  for(int j=0;j<6;j++)a.Ring(0x354365,(j-3)*31,-63-(j*17+i*5)%31,50,0,28,60,5);
 }
 void Bridge(float x,float z,bool vertical){
  var s=New(x,-8,z);
  int half=vertical?1:(z==32?1:3);
  for(int i=-half;i<=half;i++){
   float x0=vertical?0:i*26,z0=vertical?i*21:0;
   s.Ring(i%2==0?0x8494A8:stone,x0,0,z0,vertical?31:19,vertical?31:19,7,4,vertical?.46f:1.75f);
   foreach(int sign in new[]{-1,1}){
    float a=x0+(vertical?sign*21:0),b=z0+(vertical?0:sign*22);
    s.Ring(navy,a,-7,b,5,5,19,6);
    s.Ring(0xDEBF89,a,12,b,5,4,3,6);
   }
  }
 }
 Sculpture Figure(Hero hero,Form form,int team,int seat,bool revived){
  var a=New(0,5,0);int tint=team==1?0x51CAFF:0xFA687B;
  a.Ring(tint,0,0,0,34,34,4,24);a.Ring(navy,0,4,0,30,29,3);
  if(hero==Hero.Ignis){
   float k=form==Form.Weak?.63f:form==Form.Complete?1.15f:1;
   a.Ring(0xA33136,0,6,0,26,18,42*k,9);
   a.Ring(0xEB7040,0,6+40*k,0,24,18,24*k,8);
   a.Ring(0xF09957,0,6+41*k,18,15,14,10,7);
   foreach(int side in new[]{-1,1}){
    a.Ring(white,side*13,6+58*k,0,6,0,18*k,5,1,side*8,-5);
    a.Ring(0xF2D264,side*10,6+52*k,17,4,3,5,6);
    a.Ring(0xB33148,side*13,18,-6,14,0,(form==Form.Complete?65:38)*k,4,1,side*35*k,-12);
   }
   if(form==Form.Weak){a.Ring(white,0,6,0,18,30,19,9);a.Ring(white,0,45,0,22,12,12,9);}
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
 public void Build(ICombatSession c,Hero[] roster){
  string key=string.Join("/",c.d.Fighters.Select(f=>$"{f.Hero}:{f.Place}:{f.Form}:{f.Revived}:{f.HP.Empty}"));
  if(key==signature)return;
  signature=key;
  parts.Clear();pawns.Clear();sparks.Clear();revision++;
  int n=roster.Length;
  MakeSparks();
  for(int i=0;i<n;i++)Land(i,n);
  Bridge(0,n==2?32:-155,false);
  if(n==4){Bridge(0,174,false);Bridge(-217,0,true);Bridge(217,0,true);}
  foreach(var f in c.d.Fighters){
   if(f.HP.Empty){pawns.Add(null);continue;}
   var a=Figure(f.Hero,f.Form,f.Team,f.Seat,f.Revived);
   var others=c.d.Fighters.Where(t=>t.Place==f.Place&&!t.HP.Empty).ToList();
   int k=others.IndexOf(f);
   Pt p=Island((int)f.Place,n);
   a.x=p.x+(others.Count==1?0:others.Count==3&&k==2?0:((k%2)*2-1)*(others.Count>2?50:57));
   a.z=p.z+(others.Count<=2?0:(k/2*2-1)*66);
   pawns.Add(a);
  }
 }
}
}
