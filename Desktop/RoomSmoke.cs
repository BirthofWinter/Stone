using System;
using System.Threading;
using System.Linq;
using System.Collections.Generic;
using FateInHand.Core;
using FateInHand.Play;
namespace FateInHand.Play {
 public partial class Table {
  internal LanLink.Room R=>link?.State;
  internal string Notice=>notice;
  internal bool Searching=>searching;
  internal int Listed=>directory?.Rooms(lanSize).Length??0;
  internal void ForceStart()=>link.Command(R,LanLink.Cmd.Start);
 }
}
class RoomSmoke {
 static readonly List<Table> all=new List<Table>();
 static readonly Silent ink=new Silent();
 static long time;
 static void Click(Table t,int x,int y){t.Paint(ink);t.Click(x,y);}
 static Table New(bool team=false){
  var t=new Table();all.Add(t);Click(t,204,560);t.PreviewLoopback();
  if(team)Click(t,850,95);
  return t;
 }
 static void Address(Table t,string pass=""){
  Click(t,850,398);
  foreach(char c in "127.0.0.1")t.TypeAddress(c);
  if(pass!=""){Click(t,270,493);foreach(char c in pass)t.TypeAddress(c);}
 }
 static void Reset(){foreach(var t in all)t.CloseLan();all.Clear();Thread.Sleep(80);}
 static void Pump(){Thread.Sleep(8);time+=30;foreach(var t in all){t.Tick(time);t.Paint(ink);}}
 static void Wait(Func<bool> check,string label){
  for(int i=0;i<420;i++){Pump();if(check()){Console.WriteLine("PASS "+label);return;}}
  throw new Exception(label+" "+string.Join("/",all.Select(t=>t.Notice)));
 }
 static void Assert(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("PASS "+label);}
 static void Ready(Table t)=>Click(t,650,594);
 static void Main(){
  try{
   var a=New(true);Click(a,240,535);
   var b=New(true);Address(b);Click(b,890,540);
   Wait(()=>a.R?.Mask==3&&b.R!=null,"two of four");
   string clipboard="";
   a.CopyAddress=ip=>clipboard=ip;Click(a,1020,149);Assert(clipboard=="127.0.0.1","copy address");
   b.CopyAddress=ip=>throw new InvalidOperationException();Click(b,1020,149);Assert(b.R!=null,"clipboard unavailable");
   a.ForceStart();Assert(!a.R.Started,"not full");
   Click(b,980,254);Wait(()=>b.R?.Seat==4&&a.R.Mask==9,"move to empty red seat");
   Click(a,980,255);Click(a,299,499);
   Wait(()=>b.R.From==1,"swap request");Click(b,721,509);
   Wait(()=>a.R.From==0&&a.R.Seat==1,"decline");
   Click(a,980,255);Click(a,500,499);
   Wait(()=>b.R.Owner,"transfer");Click(b,282,250);Click(b,505,495);
   Wait(()=>a.R.Owner,"transfer back");
   Click(a,980,255);Click(a,723,499);
   Wait(()=>b.Notice.Contains("移出")&&a.R.Mask==1,"kick");
   Reset();
   a=New();Click(a,220,393);foreach(char c in "0031")a.TypeAddress(c);Click(a,240,535);
   b=New();Click(b,273,161);for(int i=0;i<28;i++)Pump();Assert(b.Listed==0,"hidden room");
   Click(b,620,607);Address(b,"0032");Click(b,930,540);
   Wait(()=>b.Notice.Contains("密码"),"wrong PIN");
   Click(b,740,540);Address(b,"0031");Click(b,930,540);
   Wait(()=>a.R.Filled&&b.R!=null,"private join");
   Click(a,220,590);Wait(()=>b.Notice.Contains("解散"),"host leaves");
   Reset();
   a=New();Click(a,240,535);b=New();
   Click(b,267,160);Wait(()=>b.Listed==1,"public discovery");Click(b,670,604);
   Click(a,440,595);Click(b,973,162);for(int i=0;i<38;i++)Pump();
   Assert(b.Searching&&a.R.Mask==1,"matching disabled");
   Click(b,627,609);Click(a,447,595);for(int i=0;i<35;i++)Pump();
   Assert(!b.Searching&&a.R.Mask==1&&b.R==null,"cancel without ghost");
   Click(b,957,160);Wait(()=>a.R.Filled&&b.R!=null,"matching into room");
   a.ForceStart();Assert(!a.R.Started,"unready");
   Ready(b);Wait(()=>a.R.Prepared(2)&&b.R.Prepared(2),"ready");
   Ready(b);Wait(()=>a.R.Ready==0&&b.R.Ready==0,"cancel ready");
   Ready(a);Ready(b);Wait(()=>a.R.CanStart&&b.R.CanStart,"all ready without autostart");
   Click(b,563,485);Wait(()=>a.R.Ready==0&&a.R.Picks[1]==Hero.Aurien,"change clears ready");
   Click(a,758,240);Click(a,296,504);Wait(()=>b.R.To==2,"request exchange");
   Click(b,510,508);Wait(()=>a.R.Seat==2&&b.R.Seat==1&&a.R.Picks[0]==Hero.Aurien,"owner moves to P2");
   Ready(a);Ready(b);Wait(()=>a.R.CanStart&&b.R.CanStart,"ready again");
   b.ForceStart();for(int i=0;i<12;i++)Pump();Assert(!a.R.Started,"deny non-owner");
   Click(a,953,593);
   Wait(()=>a.game!=null&&b.game!=null&&a.Choosing&&b.Choosing,"start and reveal");
   Assert(a.game.Seat==2&&b.game.Seat==1,"seat mapping");
   Click(a,630,400);Click(a,640,530);Click(b,430,400);Click(b,640,530);
   Wait(()=>a.CanConfirm&&b.CanConfirm,"hands");Click(a,630,530);Click(b,630,530);
   Wait(()=>a.game.Mine&&!b.game.Mine&&b.game.d.Actor==2,"correct turn after swap");
   b.Menu();
   Wait(()=>a.game==null&&a.Notice.Contains("终止")&&a.screen==Front.Lan,"leave during swapped action");
   Click(a,960,156);Click(b,960,156);
   Wait(()=>a.R?.Filled==true&&b.R?.Filled==true,"quick rematch after aborted game");
   Reset();
   a=New(true);b=New(true);New(true);New(true);
   foreach(var player in all)Click(player,954,158);
   Wait(()=>all.All(player=>player.R?.Filled==true)&&all.Select(player=>player.R.Seat).Distinct().Count()==4,"four simultaneous quick searches");
   Reset();
   a=New();Click(a,956,158);Wait(()=>a.R?.Matching==true,"automatic public room");
   b=New();Click(b,268,161);Wait(()=>b.Listed==1,"listed auto room");Click(b,990,228);
   Wait(()=>a.R.Filled&&b.R!=null,"manual join from list");
  }catch(Exception e){Console.WriteLine("FAIL "+e.Message);Environment.ExitCode=1;}finally{Reset();}
 }
}

