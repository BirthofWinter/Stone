using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using FateInHand.Core;
using FateInHand.Play;

// Drive the same Table in two long-lived processes. The test runner releases
// each case only after both sides have returned to the lobby.
sealed class StabilitySmoke:Ink {
 readonly Table t=new Table();
 bool host,ready,start,warned;
 string adapter="",notice="";
 long ms;
 public override void Box(int x,int y,int w,int h,int c){}
 public override void Label(int x,int y,int w,int h,string text,int size,int c){
  if(y==420)adapter=text;
  if(y==596)notice=text;
  if(y==568&&x==551)ready=text=="准 备";
  if(x==819&&y==568&&text=="开始游戏")start=c==0x0A1424;
  if(text.Contains("暂无响应"))warned=true;
 }
 void Paint(){ready=start=false;t.Paint(this);}
 void Click(int x,int y){Paint();t.Click(x,y);}
 void Check(bool ok,string message){if(!ok)throw new Exception(message+" "+notice);}
 void Join(){
  if(t.screen==Front.Home)Click(210,565);
  Check(t.screen==Front.Lan&&t.game==null&&!t.Lineup,"dirty lobby");
  Click(host?234:994,235);
  if(host){
   Paint();
   for(int i=0;i<35&&!adapter.StartsWith("127.0.0.1");i++){Click(202,441);Paint();}
   Check(adapter.StartsWith("127.0.0.1"),"no loopback");Click(260,540);
  }else{
   Thread.Sleep(180);Click(831,399);Click(717,541);
   foreach(char ch in "127.0.0.1")t.TypeAddress(ch);
   Click(950,540);
  }
  notice="";warned=false;
 }
 void Run(string mode){
  Join();var timer=Stopwatch.StartNew();
  int lineupTicks=0;bool paused=false,wasPlaying=false,exited=false,settled=false,hadTimeout=false;
  int last=-1;int limit=45000;
  while(timer.ElapsedMilliseconds<limit){
   Thread.Sleep(4);
   ms+=(mode=="stall"||mode=="delay")&&t.game?.d.Window==1&&!t.RoundIntro?10:120;
   t.Tick(ms);Paint();
   var g=t.game;
   if(g==null){
    if(t.Lineup){
     wasPlaying=true;
     if(mode=="lineup"&&host&&++lineupTicks>14){Click(122,631);exited=true;break;}
     continue;
    }
    if(notice!=""){
     Check(notice.Contains("终止")||notice.Contains("中断")||notice.Contains("解散"),"unexpected return");
     Check(mode!="finish"&&mode!="delay"&&mode!="timeout","lost result");break;
    }
    if(ready)t.Click(640,590);else if(start)t.Click(940,590);
    continue;
   }
   wasPlaying=true;
   if(last!=g.d.Window){last=g.d.Window;Console.Error.WriteLine(mode+" "+timer.ElapsedMilliseconds+"ms window "+last+" "+g.d.Stage+" round "+g.d.Round+" warned="+warned);}
   if(mode=="stall"&&!host&&!paused&&t.Choosing){paused=true;Thread.Sleep(11500);continue;}
   if(mode=="delay"&&!host&&!paused&&t.Choosing){paused=true;Thread.Sleep(4200);continue;}
   if(mode=="finish"&&!host&&!paused&&g.d.Round>=3&&g.d.Stage==DuelPhase.Judge&&t.Choosing){
    Click(435,400);Click(640,535);paused=true;Thread.Sleep(1600);continue;
   }
   if(mode=="draw"&&!host&&t.Choosing||mode=="skill"&&host&&t.Choosing&&g.d.Stage==DuelPhase.Judge||
      mode=="animation"&&!host&&t.beat!=null&&t.beat.kind==Fx.Transform||
      mode=="action"&&host&&g.Mine&&!t.Showing&&!t.Playing||
      mode=="reveal"&&!host&&t.Revealed){
    Click(1050,32);exited=true;break;
   }
   if(t.Ending)Check(mode=="finish"||mode=="delay"||mode=="timeout","false celebration");
   if(t.Settling){
    Check(g.d.WinningTeam==1,"incorrect winner");
    if(mode=="timeout")Check(g.log.Any(line=>line.Contains("行动超时"))&&g.log.Any(line=>line.Contains("P2 超时")),"missing timeout");
    if(mode=="finish"&&!host)Check(paused,"final snapshot not delayed");
    if(mode=="delay"&&host)Check(warned,"missing slow warning");
    if(mode=="timeout"&&!host&&!hadTimeout){hadTimeout=true;ms+=15100;t.Tick(ms);}
    else Click(640,530);
    settled=true;break;
   }
   if(t.Playing||t.Ending)continue;
   if(t.Showing){if(t.CanConfirm)Click(640,535);continue;}
   if(t.Choosing){
    if(mode=="timeout"&&g.d.Round==1&&!host)continue;

    Click(host?630:435,400);Click(640,535);
   }else if(g.Mine){
    if(mode=="timeout"&&g.d.Round==1)continue;
    var ops=g.Options().ToArray();
    int k=Array.FindIndex(ops,o=>o.move==Move.Transform);
    if(k<0)k=Array.FindIndex(ops,o=>o.move==Move.Attack);
    if(k<0)k=0;
    t.CheckAction(ops[k]);
   }
  }
  Check((wasPlaying||mode=="lineup")&&t.screen==Front.Lan&&t.game==null&&!t.Playing&&!t.Showing&&!t.Lineup&&!t.Ending&&t.hand==0,"did not reset");
  if(mode=="stall"&&host)Check(warned,"stall not warned");
  Console.WriteLine("PASS "+mode+" "+(settled?"settled":exited?"exit":"aborted"));
 }
 static int Main(string[] args){
  var s=new StabilitySmoke{host=args[0]=="host"};
  try{
   string mode;while((mode=Console.ReadLine())!=null)s.Run(mode);
   return 0;
  }catch(Exception e){Console.WriteLine("FAIL "+e);return 1;}
  finally{s.t.CloseLan();}
 }
}

