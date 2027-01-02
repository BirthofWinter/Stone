using System;
using System.Linq;
using FateInHand.Core;
using FateInHand.Play;
class Smoke:Ink {
 public override void Box(int x,int y,int w,int h,int c){}
 public readonly string[] rows=new string[6];
 string upper,lower;
 public override void Label(int x,int y,int w,int h,string v,int s,int c){
  if(x==16&&w==256&&h==49)rows[(y-201)/50]=v;
  if(x==997&&h==52)rows[(y-165)/53]=v;
  if(x==997&&h==30&&y==468)upper=v;
  if(x==997&&h==30&&y==499)lower=v;
 }
 static void HistoryOrderTests(){
  var t=new Table();var ink=new Smoke();t.Begin();t.Tick(Table.FirstRoundMs+1);
  t.Tick(Table.FirstRoundMs+751);t.Paint(ink);t.Click(310,30);
  t.records=true;
  var log=t.game.log;log.Clear();
  for(int i=1;i<=14;i++)log.Add("事件 "+i);
  void Page(int n){
   t.Paint(ink);
   for(int i=0;i<6;i++)Check(ink.rows[i]=="事件 "+(n+i),"row "+i);

  }
  Page(9);t.ScrollHistory(-1);Page(8);log.Add("事件 15");Page(8);
  t.Click(1080,510);Page(2);t.Click(1150,510);Page(8);
  t.Click(1020,510);Page(1);t.Click(1230,510);Page(10);
  log.Add("事件 16");Page(11);t.records=false;t.Paint(ink);Check(ink.upper==log[log.Count-2]&&ink.lower==log.Last(),"battle summary");
  Console.WriteLine("PASS oldest to newest, summaries, paging, pinned scroll and follow");
 }
 static void Check(bool valid,string msg){if(!valid)throw new Exception(msg);}
 static void PanelTests(){
  var ink=new Smoke();
  var t=new Table();t.Begin();t.Tick(Table.FirstRoundMs);
  t.Tick(Table.FirstRoundMs+749);t.Paint(ink);t.Click(450,404);Check(t.hand==0,"opening");
  t.Tick(Table.FirstRoundMs+750);t.Paint(ink);t.Click(450,404);t.Paint(ink);
  Check(t.hand==Hand.Scissors,"preselection");
  void Tap(int x,int y){t.Paint(ink);t.Click(x,y);}
  int saved=t.Preferences;
  void SettingsPass(){
   t.PointAt(1242,30);t.Paint(ink);Check(t.GearVisible,"hover open");
   Tap(1100,128);Tap(1100,170);Tap(1100,215);Tap(1100,257);
   Tap(1240,418);Check(!t.records,"no log through panel");
   t.PointAt(900,455);t.Paint(ink);Check(!t.GearVisible,"hover exit");
  }
  SettingsPass();
  Check(!t.music&&!t.battleAudio&&!t.revealSound&&!t.timerAudio,"shared settings");
  Check(t.hand==Hand.Scissors&&t.Choosing,"preserve hand");
  Tap(310,30);Check(t.Preferences!=saved,"persist on peek");
  SettingsPass();Tap(800,521);Check(t.Preferences==saved,"same field settings");
  t.Paint(ink);
  Console.WriteLine("PASS hover settings, shared switches, click isolation, retained hand and return");
  t.Click(642,398);t.Paint(ink);
  Check(t.hand==Hand.Rock,"change");
  t.Click(310,30);t.Paint(ink);
  t.Tick(Table.FirstRoundMs+1200);t.Paint(ink);t.Click(800,521);t.Paint(ink);
  Check(t.Choosing&&t.hand==Hand.Rock,"peek");
  t.Click(641,536);t.Paint(ink);
  Check(!t.Choosing&&t.TestDuel.Submitted(1)&&!t.Showing,"lock");
  t.Click(850,400);Check(t.hand==Hand.Rock,"locked change");
  t.Tick(Table.FirstRoundMs+1650);t.Paint(ink);Check(t.Showing,"all submitted");
  t.Click(640,535);Check(t.Showing,"premature close");
  t.Tick(Table.FirstRoundMs+3700);Check(t.CanConfirm,"flip");
  t.Tick(Table.FirstRoundMs+9700);Check(!t.Showing,"auto");
  t=new Table();t.Begin();t.Tick(Table.FirstRoundMs);t.Tick(Table.FirstRoundMs+1750);t.Paint(ink);t.Click(641,404);
  t.Paint(ink);t.Click(1242,30);
  t.Tick(Table.FirstRoundMs+15749);Check(!t.Showing,"early timeout");
  t.Tick(Table.FirstRoundMs+15750);Check(t.draw.Hands[1]==Hand.Timeout,"unconfirmed timeout");
  t.Tick(Table.FirstRoundMs+17800);t.Paint(ink);t.Click(641,535);Check(!t.Showing&&t.TestDuel.Actor==2,"timeout award");
  t=new Table();t.Begin();t.Tick(Table.FirstRoundMs);t.Tick(Table.FirstRoundMs+750);
  var d=t.TestDuel;
  d.Submit(d.Window,2,Hand.Scissors,0);
  t.Paint(ink);t.Click(640,400);t.Paint(ink);t.Click(640,536);
  t.Tick(Table.FirstRoundMs+7250);t.Paint(ink);t.Click(640,536);
  Check(t.game.Mine&&!t.Showing,"award");
  t.Tick(Table.FirstRoundMs+22249);Check(t.game.Mine,"reading time charged");
  t.Tick(Table.FirstRoundMs+22250);Check(!t.game.Mine,"action time");
  Console.WriteLine("PASS 750ms opening, change, lock, peek, timeout, 2050ms flip, auto-close, full 15s");
 }
 static void RecordTests(){
  var t=new Table();var ink=new Smoke();t.Begin();t.Tick(Table.FirstRoundMs);
  long wall=Table.FirstRoundMs;
  var d=t.TestDuel;
  for(int i=0;i<125;i++){
   wall+=Table.OpenMs;t.Tick(wall);t.Paint(ink);
   if(i==0){
    t.Click(1240,419);t.Paint(ink);Check(t.records,"open while choosing");
   }
   if(i==100){t.Click(1030,676);t.Paint(ink);Check(t.HistoryEnd==6,"first page");}
   int count=t.PublicCount;
   d.Submit(d.Window,2,Hand.Rock,0);
   t.Click(630,400);t.Paint(ink);t.Click(640,535);t.Paint(ink);
   Check(t.Showing&&t.records&&t.PublicCount==count,"hidden during flip");
   wall+=Table.FlipMs;t.Tick(wall);t.Paint(ink);
   Check(t.CanConfirm&&t.PublicCount>count,"living confirms and log visible");
   t.Click(640,535);
  }
  Check(t.HistoryEnd==6&&t.PublicCount>125&&t.game.log[0].Contains("开局"),"retention and anchor");
  t.ScrollHistory(1);Check(t.HistoryEnd==7,"scroll");
  t.Paint(ink);t.Click(1230,676);Check(t.HistoryEnd==t.PublicCount,"latest");
  t.Begin();Check(t.RoundIntro&&t.PublicCount==2&&!t.records,"new game resets history");
  Console.WriteLine("PASS 125 consecutive draws, private until reveal, full history, pinned page, scroll, rematch");
 }
 static void SeatTests(){
  var h=new MatchHost(new[]{Hero.Ignis,Hero.Aurien,Hero.Mimic,Hero.Mort},70);
  var p=Enumerable.Range(1,4).Select(h.Bind).ToArray();
  var s=p[0].Read();int w=s.Window;
  Check(p[0].Submit(w,Hand.Scissors)&&!p[0].Submit(w,Hand.Paper),"lock");
  s.Fighters.Clear();s.Events[0].Text="tampered";
  for(int i=0;i<4;i++){
   var v=p[i].Read(s.Cursor);
   Check(v.Me.Seat==i+1&&v.Me.Team==(i<2?1:2)&&v.Deadline==15000&&v.Ask==(i!=0),"identity");
   Check(v.Locked.SequenceEqual(new[]{1})&&v.RevealedHands.Length==0&&v.Events.Length==0&&v.Actions.Count==0,"privacy");
  }
  Check(p[0].Read().Events[0].Text!="tampered","snapshot isolation");
  Check(p[1].Submit(w,Hand.Scissors)&&p[2].Submit(w,Hand.Rock)&&p[3].Submit(w,Hand.Rock),"qualify");
  var order=p[3].Read(s.Cursor);
  Check(order.RevealedHands.Length==4&&order.Events.Length>0&&!p[2].Submit(w,Hand.Paper)&&!p[1].Submit(order.Window,Hand.Paper),"order");
  Check(p[2].Submit(order.Window,Hand.Rock)&&p[3].Submit(order.Window,Hand.Paper),"sort");
  var action=p[3].Read();w=action.Window;
  foreach(var port in p){
   var v=port.Read(action.Cursor);
   Check(v.Actor==4&&v.Mine==(v.Seat==4)&&v.Mine==(v.Actions.Count>0)&&v.Events.Length==0,"permissions");
  }
  Check(!p[0].Act(w,Move.End)&&!p[3].Act(w,Move.Poison,3)&&p[3].Act(w,Move.End)&&!p[3].Act(w,Move.End),"validate");
  Check(p[2].Read().Mine,"queue");
  h.Advance(p[2].Read().Deadline);
  Check(!p[2].Read().Mine&&p[2].Read().Round==2,"timeout");
  Console.WriteLine("PASS same match P1-P4, privacy, immutable host, event cursor, stale/duplicate input, targets, queue, timeout");
 }
 static void Main(){try{
   Sky.LoadMort(System.IO.File.ReadAllBytes("FateInHand/Assets/Resources/Mort.bytes"));
   Sky.LoadMimic(System.IO.File.ReadAllBytes("FateInHand/Assets/Resources/Mimic.bytes"));
   Sky.LoadAurien(System.IO.File.ReadAllBytes("FateInHand/Assets/Resources/Aurien.bytes"));
   Sky.LoadIgnis(System.IO.File.ReadAllBytes("FateInHand/Assets/Resources/Ignis.bytes"));
   Run();}catch(Exception e){Console.WriteLine(e.Message);Console.WriteLine(e.StackTrace);Environment.ExitCode=1;}} static void Run(){
  SeatTests();
  var playerTable=PlayerCheck.CreateTable();
  var check=new PlayerCheck(playerTable,Console.WriteLine);
  var dummy=new Smoke();
  while(!check.Complete){playerTable.Paint(dummy);check.Next();}
  EffectTests.SoundChecks();
  EffectTests.Home(new Table(),new Smoke());
  EffectTests.Selection(new Table(),new Smoke());
  EffectTests.Run(new Table(),new Smoke());
  EffectTests.Finale(new Table(),new Smoke());
  HistoryOrderTests();
  RecordTests();
  PanelTests();
  var ink=new Smoke();var rng=new Random(106);
  int results=0,order=0,skill=0,watch=0,ties=0;
  for(int k=0;k<128;k++){
   var t=new Table();t.Paint(ink);
   t.Click(k%2==0?100:300,400);t.Paint(ink);t.Click(210,480);
   for(int i=0;i<t.roster.Length;i++)t.roster[i]=(Hero)((k/2+i)%4);
   int mySeat=k%2==0?1+k/2%2:1+k/2%4;
   t.Paint(ink);t.Click(50+(4-t.roster.Length)*102+(mySeat-1)*204,630);
   t.Paint(ink);t.Click(710,575);Check(t.localSeat==mySeat,"seat control");
   t.Paint(ink);t.Click(1000,620);Check(t.Lineup,"lineup");t.Tick(Table.RevealMs);
   if(t.game==null)throw new Exception("menu");
   t.cam.mode=k%2==0?-2:k%4;
   for(int i=0;i<6000&&(!t.game.Done||t.Showing||t.Playing);i++){
    t.Tick(Table.RevealMs+i*650);t.Paint(ink);
    var g=t.game;
    if(t.Playing)continue;
    if(t.cam.zoom<.99 || t.cam.zoom>2.951f||float.IsNaN(t.cam.zoom))throw new Exception("lens");
    if(t.Showing){
     if(!t.CanConfirm)continue;
     results++;
     if(t.draw.Title.Contains("顺序"))order++;
     if(t.draw.Source!=0)skill++;
     if(!t.draw.Seats.Contains(g.Seat))watch++;
     if(t.draw.Summary.Contains("平局"))ties++;
     if(t.draw.Badges.Count!=t.draw.Seats.Length)throw new Exception("missing badge");
     t.Click(640,535);
     if(t.Showing)throw new Exception("confirm");
     continue;
    }
    if(t.cam.mode==-2 && !g.Done&&g.Mine&&t.cam.target!=(int)g.d.Me.Place)throw new Exception("actor");
    if(t.Choosing){
     t.Click(440+184*rng.Next(3),400);t.Paint(ink);t.Click(640,535);
    }else if(g.Mine){
     var ops=g.Options().ToArray();
     int a=Array.FindIndex(ops,x=>x.move!=Move.End&&x.move!=Move.Travel);
     if(a<0)a=rng.Next(ops.Length-1);
     t.CheckAction(ops[a]);
    }
   }
   if(!t.game.Done)throw new Exception("stuck "+k);
   Check(t.Ending,"missing finale");
   t.Tick(5000000);t.Paint(ink);
   Check(t.Settling,"settlement");
   t.Click(t.records?1000:880,t.roster.Length==2?530:620);
   Check(t.game!=null&&!t.game.Done&&t.RoundIntro,"replay");
  }
  Console.WriteLine($"results {results} order {order} skills {skill} watch {watch} ties {ties}");
  Console.WriteLine("PASS 128 matches, menu, hands, moves, results and replay");
 }
}

