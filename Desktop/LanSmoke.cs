using System;
using System.Threading;
using System.Linq;
using FateInHand.Core;
using FateInHand.Play;
using System.Net;

class LanSmoke:Ink {
 public override void Box(int x,int y,int w,int h,int c){}
 bool start;
 bool repeat=Environment.GetEnvironmentVariable("FIH_REMATCH")=="1";
 bool Rematch(Table t,int y){
  if(!repeat)return false;
  repeat=false;ready="";start=false;
  t.Click(880,y);
  if(t.game!=null||t.screen!=Front.Lan)throw new Exception("rematch");
  return true;
 }
 string ready="";
 void Lobby(Table t){
  if(start){t.Click(940,590);start=false;}
  else if(ready=="准 备"){t.Click(640,590);ready="";}
 }
 string message="",adapter="";
 public override void Label(int x,int y,int w,int h,string text,int sz,int c){
  if(y==420)adapter=text;
  if(y==596||y==133)message=text;
  if(y==568&&x==551)ready=text;
  if(y==515)start=text.Contains("全员已准备");
 }
 static int Team(string[] args){
  int seat=int.Parse(args[0]);string mode=args[1];
  var t=new Table();var ink=new LanSmoke();
  string output=Environment.GetEnvironmentVariable("FIH_TEST_DIRECTORY");
  if(!string.IsNullOrEmpty(output))t.EnableHistory(output);
  bool red=mode=="teamRed";int lead=red?3:1;
  int[] heroes=red?new[]{3,1,0,2}:new[]{0,2,3,1};
  void Click(int x,int y){t.Paint(ink);t.Click(x,y);}
  try{
   Click(200,565);Click(850,88);Click(235+240*heroes[seat-1],225);
   if(seat==1){
    t.Paint(ink);
    for(int i=0;i<32&&!ink.adapter.StartsWith("127.0.0.1");i++){Click(250,440);t.Paint(ink);}
    if(!ink.adapter.StartsWith("127.0.0.1"))throw new Exception("loopback");
    Click(250,528);
   }else{
    Click(810+119*(seat-2),345);
    foreach(char ch in "127.0.0.1")t.TypeAddress(ch);
    Click(901,540);
   }
   bool automaticReturn=false;
   int last=-1,orders=0,judges=0;bool sawDeath=false,copied=false;
   for(int i=0;i<3600;i++){
    Thread.Sleep(4);t.Tick(i*175);t.Paint(ink);
    var g=t.game;
    if(g==null){
     if(!t.Lineup)ink.Lobby(t);
     if(mode=="cancel"&&ink.message.Contains("已加入")){Click(210,590);Console.WriteLine("PASS canceled");return 0;}
     if(mode=="collision"&&ink.message.Contains("席位已有人")){Console.WriteLine("PASS occupied");return 0;}
     if(mode=="drop"&&last>0&&ink.message.Contains("终止")){Console.WriteLine("PASS disconnect");return 0;}
     if(i>3300||last>=0)throw new Exception("no match "+ink.message);
     continue;
    }
    if(automaticReturn&&last==-1&&t.Settling)continue;
    var d=g.d;
    if(g.Seat!=seat||d.Fighters.Count!=4||d.Me.Team!=(seat<3?1:2)||
     d.Fighters.Where((f,j)=>(int)f.Hero!=heroes[j]).Any())throw new Exception("seat mapping");
    if(mode=="drop"&&seat==3&&t.Choosing){t.Menu();return 0;}
    if(d.Window==1&&(d.RevealedHands.Length!=0||g.log.Count!=4))throw new Exception("early disclosure");
    if(d.Me.HP.Empty&&(t.CanConfirm||t.Choosing||g.Mine))throw new Exception("spectator controls");
    if(d.Actor!=seat&&d.Actions.Count!=0)throw new Exception("leaked actions");
    if(d.Window!=last){
     last=d.Window;Console.WriteLine(last+" "+d.Round+" "+d.Stage+" "+d.Actor+" "+d.DrawState.Stage);
     if(d.Stage==DuelPhase.Draw&&d.DrawState.Stage==Phase.Order)orders++;
     if(d.Stage==DuelPhase.Judge)judges++;
     if(!g.Done&&d.Fighters.Any(f=>f.HP.Empty))sawDeath=true;
     if(d.Fighters[lead].Has(Hero.Ignis))copied=true;
    }
    if(t.Settling){
     if(orders==0||judges<4||!copied||!sawDeath||d.WinningTeam!=(red?2:1))throw new Exception("coverage");
     Console.WriteLine("PASS team "+d.WinningTeam+" orders "+orders+" judgments "+judges+" copy spectate log "+g.log.Count);
     foreach(var line in g.log)Console.WriteLine(line);
     if(ink.repeat&&seat==4){
      // Let this seat time out while the other three return immediately.
      automaticReturn=true;ink.repeat=false;ink.ready="";ink.start=false;
      last=-1;orders=judges=0;copied=sawDeath=false;continue;
     }

     if(ink.Rematch(t,620)){last=-1;orders=judges=0;copied=sawDeath=false;continue;}
     t.Click(640,620);if(t.game!=null||t.screen!=Front.Lan)throw new Exception("settlement");
     return 0;
    }
    if(t.Playing||t.Ending)continue;
    if(t.Showing){if(t.CanConfirm&&i%(seat*2)==0){if(seat%2==0)t.Shortcut('\r');else t.Click(640,535);}continue;}
    if(t.Choosing){
     if(d.Round==1&&d.Stage==DuelPhase.Draw&&d.DrawState.Stage==Phase.Qualify&&seat==(red?1:4))continue;
     bool win=d.Stage==DuelPhase.Judge?seat==d.Skill.Source:
       d.DrawState.Stage==Phase.Order?seat==d.Participants.Min():
       seat==lead||seat==lead+1&&d.Fighters.All(f=>!f.HP.Empty)&&d.Participants.Contains(lead);
     if(d.Stage==DuelPhase.Judge&&d.Skill.Kind==SkillKind.Breath&&d.Skill.Index==1&&d.Round<=3)win=!win;
     if(d.Stage==DuelPhase.Draw&&d.Participants.All(j=>j!=lead)&&d.DrawState.Stage==Phase.Qualify)win=seat==d.Participants.Min();
     Click(win?630:435,400);Click(640,535);
     if(t.Choosing)throw new Exception("not locked");
    }else if(g.Mine){
     var ops=g.Options().ToArray();
     var enemy=d.Fighters.First(f=>f.Team!=d.Me.Team&&!f.HP.Empty);
     int k=Array.FindIndex(ops,o=>o.move==Move.End);
     if(seat==lead||seat==lead+1&&d.Round<3){
      k=Array.FindIndex(ops,o=>o.move==Move.Copy&&o.target==lead);
      if(k<0)k=Array.FindIndex(ops,o=>o.move==Move.Transform);
      if(k<0)k=Array.FindIndex(ops,o=>o.move==Move.Attack&&o.target==enemy.Seat);
      if(k<0)k=Array.FindIndex(ops,o=>o.move==Move.Travel&&o.place==enemy.Place);
      if(k<0)k=Array.FindIndex(ops,o=>o.move==Move.Travel);
     }
     t.CheckAction(ops[k]);
    }
   }
   throw new Exception("stalled "+ink.message);
  }catch(Exception ex){Console.WriteLine(ex);return 1;}finally{t.CloseLan();}
 }
 static int Main(string[] args){
  if(char.IsDigit(args[0][0]))return Team(args);
  var t=new Table();var ink=new LanSmoke();
  string output=Environment.GetEnvironmentVariable("FIH_TEST_DIRECTORY");
  if(!string.IsNullOrEmpty(output))t.EnableHistory(output);
  bool host=args[0]=="host",quit=args.Contains("quit");
  void Click(int x,int y){t.Paint(ink);t.Click(x,y);}
  try{
   Click(200,565);Click(host?245:1000,225);
   if(host){
    t.Paint(ink);
    for(int i=0;i<32&&!ink.adapter.StartsWith("127.0.0.1");i++){Click(250,440);t.Paint(ink);}
    if(!ink.adapter.StartsWith("127.0.0.1"))throw new Exception("loopback");
    Click(250,528);
   }else{
    foreach(char c in "127.0.0.1"){
     int i="1234567890.".IndexOf(c);Click(690+i%6*74,448+i/6*45);
    }
    Click(901,540);
   }
   int last=-1,reveals=0;
   for(int i=0;i<5000;i++){
    Thread.Sleep(5);t.Tick(i*100);t.Paint(ink);
    var g=t.game;
    if(g==null){
     if(!t.Lineup)ink.Lobby(t);
     if(quit&&host&&last>0&&ink.message.Contains("终止")){Console.WriteLine("PASS disconnect");return 0;}
     if(i>4700||last>=0)throw new Exception("no match "+ink.message);
     continue;
    }
    if(g.Seat!=(host?1:2)||g.d.Fighters[0].Hero!=Hero.Ignis||g.d.Fighters[1].Hero!=Hero.Mort)throw new Exception("wrong seats");
    if(g.d.Window!=last){
     last=g.d.Window;Console.WriteLine(last+" "+g.d.Round+" "+g.d.Stage+" "+g.d.Actor);
    }
    if(quit&&!host&&t.Choosing){t.Menu();return 0;}
    if(t.Settling){
     if(reveals<2||g.d.WinningTeam==0)throw new Exception("missing results");
     Console.WriteLine("PASS winner "+g.d.WinningTeam+" entries "+g.log.Count);
     foreach(var line in g.log)Console.WriteLine(line);
     if(ink.Rematch(t,530)){last=-1;reveals=0;continue;}
     t.Click(640,530);
     if(t.game!=null||t.screen!=Front.Lan)throw new Exception("settlement");
     return 0;
    }
    if(t.Playing||t.Ending)continue;
    if(t.Showing){if(t.CanConfirm&&(host||i%18==0)){reveals++;if(host)t.Shortcut('\r');else t.Click(640,535);}continue;}
    if(t.Choosing){
     if(g.d.Round==1&&host)continue;
     bool win=host==(g.d.Round!=1)&&!args.Contains("red")||!host&&args.Contains("red");
     if(g.d.Stage==DuelPhase.Judge)win=host!=args.Contains("red");
     Click(win?630:435,400);Click(640,535);
     if(t.Choosing)throw new Exception("not locked");
    }else if(g.Mine){
     var ops=g.Options().ToArray();
     int k=Array.FindIndex(ops,o=>o.move==Move.Transform);
     if(k<0)k=Array.FindIndex(ops,o=>o.move==Move.Attack);
     if(k<0)k=0;
     t.CheckAction(ops[k]);
    }
   }
   throw new Exception("stalled "+ink.message);
  }catch(Exception ex){Console.WriteLine(ex);return 1;}finally{t.CloseLan();}
 }
}



