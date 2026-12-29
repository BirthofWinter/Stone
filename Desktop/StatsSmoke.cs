using System;
using System.Linq;
using System.IO;
using FateInHand.Core;
using FateInHand.Play;
namespace FateInHand.Play {
 public partial class Table {
  internal string StatFeedback=>feedback;
  internal MatchRecord LastSaved=>lastStats;
  internal bool InSummary=>summary;
 }
}
class StatsSmoke {
 static void Check(bool ok,string message){
  if(!ok)throw new Exception(message);
  Console.WriteLine("PASS "+message);
 }
 static Duel Game(params Hero[] heroes){
  var g=Duel.Standard(new Random(807),heroes);g.EnableStatistics();return g;
 }
 static void Roll(Duel d,params int[] winners){
  int w=d.Window;
  foreach(int id in d.Participants.ToArray())
   if(!d.Submit(w,id,winners.Contains(id)?Hand.Paper:Hand.Rock,d.Deadline-15000))throw new Exception("vote");
 }
 static void Play(Duel d,Move m,int id=0){
  if(!d.Act(d.Window,d.Actor,m,d.Deadline-15000,id))throw new Exception("bad move "+m);
 }
 static void Rules(){
  var testSeats=Enumerable.Range(1,4).Select(i=>new PlayerInfo{Seat=i,HP=new Gauge{Empty=i==4}}).ToArray();
  Check(LanCombat.WaitingFor(testSeats,2,1<<1)=="等待 P3 就绪","exclude self, ready and eliminated seats");
  var d=Game(Hero.Ignis,Hero.Aurien);
  var f=d.Two;
  f.FrozenFrom=d.Round+1;f.FrozenUntil=d.Round+2;
  Check(Combat.Guide(d,f).Contains("下回合起静止 2"),"future silence duration");
  f.Fortune=5;f.FrozenFrom=d.Round;
  Check(Combat.Guide(d,f).Contains("眷顾暂存"),"frozen favor retained");
  f.FrozenFrom=f.FrozenUntil=f.Fortune=0;
  f.PoisonSource=1;f.PoisonRound=d.Round;
  Check(Combat.Guide(d,f).Contains("下回合起可排毒"),"exclude poisoning round");
  f.PoisonRound--;
  Check(Combat.Guide(d,f).Contains("还剩 5"),"five complete rounds");
  f.PoisonRound-=4;
  Check(Combat.Guide(d,f).Contains("顺延"),"last round without opportunity");
  f.HadDetoxTurn=true;
  Check(Combat.Guide(d,f).Contains("毒发"),"last round after opportunity");
  f.HadDetoxTurn=false;f.PoisonRound--;
  Check(Combat.Guide(d,f).Contains("额外排毒"),"grace warning");
  d=Game(Hero.Ignis,Hero.Aurien);
  d.Submit(d.Window,1,Hand.Paper,0);
  Check(d.Statistics().All(p=>p.Paper+p.Wins+p.HandTimeout==0),"no unrevealed input");
  d.Tick(15000);d.Tick(30000);
  var s=d.Statistics();
  Check(s[1].HandTimeout==1&&s[1].QualTimeout==1&&s[1].Longest==0&&s[0].ActionTimeout==1&&s[0].Played==0&&s[0].Turns==1,"two distinct timeouts");
  d=Game(Hero.Aurien,Hero.Mort);Roll(d,1);Play(d,Move.Silence,2);Roll(d);Roll(d,1);Roll(d,1);
  s=d.Statistics();
  Check(s[1].Frozen==1&&s[0].EnemyFreeze==2&&s[0].Checks[2]==2&&s[0].Passed[2]==2&&s[0].Ties==1,"skill redraw and freeze");
  Play(d,Move.End);Play(d,Move.End);
  Check(d.Statistics()[1].Frozen==2&&d.Statistics()[1].Longest==1,"frozen rounds excluded from streak");
  d=Game(Hero.Ignis,Hero.Aurien);
  for(int i=0;i<5;i++){Roll(d,1);Play(d,Move.End);}
  s=d.Statistics();
  Check(s[1].FavorFull==1&&s[1].FavorGranted==1&&s[1].FavorTurns==1&&s[1].Longest==5&&s[1].Granted==1,"favor charged, granted and reached");
  d=Game(Hero.Ignis,Hero.Aurien,Hero.Mort,Hero.Mimic);
  d.Fighters[2].HP=new Health(1,1);d.Fighters[2].Place=d.One.Place;
  Roll(d,1,3);Roll(d,1);Play(d,Move.Attack,3);s=d.Statistics();
  Check(s[2].SkippedDead==1&&s[2].Turns==0&&s[2].Granted==1&&s[2].AliveRounds==1&&s[0].Hits==1,"death before queued action");
  d=Game(Hero.Ignis,Hero.Aurien,Hero.Mimic,Hero.Mort);
  d.Fighters[2].HP=new Health(1,1);d.Fighters[2].Place=d.One.Place;
  Roll(d,1,3);Roll(d,1);Play(d,Move.Attack,3);s=d.Statistics();
  Check(s[2].Revives==1&&s[2].Turns==1&&s[2].SkippedDead==0&&d.Actor==3,"revival preserves seat");
  d=Game(Hero.Mort,Hero.Aurien);d.Two.Place=d.One.Place;Roll(d,1);Play(d,Move.Poison,2);Roll(d,2);Play(d,Move.Detox);s=d.Statistics();
  Check(s[0].Used[4]==1&&s[0].Checks[4]==0&&s[0].Poisoned==1&&s[1].DetoxChances==1&&s[1].Detox==1,"direct poison and detox");
  d=Game(Hero.Mort,Hero.Aurien);Roll(d,1);Play(d,Move.Poison,2);Roll(d,2);s=d.Statistics();
  Check(s[0].Checks[4]==1&&s[0].Passed[4]==0&&s[0].Poisoned==0,"failed ranged poison");
 }
 static int Main(string[] args){
  try{
   Rules();
   var dir=args[0];var samples=new Journal(dir).Load();var grouped=Journal.Unique(samples);
   Check(samples.Count==10&&grouped.Count==3&&grouped.Count(x=>x.Done)==2,"10 local seat records deduplicate to three matches");
   var team=grouped.Single(r=>r.Done&&r.Heroes.Length==4);
   Check(team.Players[1].AllyCopy==1&&team.Players[1].Copied==1&&team.Players[1].Used[6]==1&&team.Players[1].Used[0]==0,"copy ally and use learned skill");
   Check(samples.All(r=>r.Times.Sum()==r.Duration),"exclusive client timing");
   Check(samples.GroupBy(r=>r.Id).Where(g=>g.All(x=>x.Done)).All(g=>g.Select(r=>r.Winner).Distinct().Count()==1),"clients agree on outcome");
   Console.WriteLine(Reports.Export(dir,samples.Concat(samples)));
   var merged=Path.Combine(args[1],Guid.NewGuid().ToString("N"));Directory.CreateDirectory(merged);
   var teamRows=samples.Where(x=>x.Done&&x.Heroes.Length==4).Take(4).ToList();
   foreach(var row in teamRows)RoundNotes.Save(merged,row,new System.Collections.Generic.SortedSet<int>{106});
   var exported=Reports.Export(merged,teamRows.Concat(teamRows));
   Check(File.ReadAllLines(Path.Combine(exported,"08-回合反馈.csv")).Length==5,"one mark per seat after duplicate import");
   Check(File.ReadAllLines(Path.Combine(exported,"09-问题汇总.csv"))[1].Contains(",1,4,"),"one match four observations");
   File.WriteAllText(Directory.GetFiles(merged,"*.marks")[0],"corrupted");
   Check(File.Exists(Path.Combine(Reports.Export(merged,teamRows),"读取提示.txt")),"corrupt note does not block statistics");
   string test=Path.Combine(args[1],Guid.NewGuid().ToString("N"));
   var t=PlayerCheck.CreateTable();t.EnableHistory(test);
   var ink=new Silent();var check=new PlayerCheck(t,v=>{});
   bool opened=false;
   while(!check.Complete){
    t.Paint(ink);
    if(t.Settling&&!opened){
     void Tap(int x,int y){t.Paint(ink);t.Click(x,y);}
     Tap(792,25);Tap(208,209);Tap(376,271);
     Check(RoundNotes.Read(test,t.LastSaved).SetEquals(new[]{100}),"first round mark saved immediately");
     Tap(376,271);Check(RoundNotes.Read(test,t.LastSaved).Count==0,"undo without changing result");
     Tap(1060,210);Tap(371,394);
     Check(RoundNotes.Read(test,t.LastSaved).Contains(100*t.LastSaved.Round+6),"last round wait marker");
     Tap(190,89);t.Paint(ink);
     t.Click(1060,25);t.Paint(ink);Check(t.InSummary,"settlement summary");
     t.Click(1030,611);Check(t.StatFeedback.Contains("已导出"),"export current");
     t.Paint(ink);t.Click(195,88);t.Paint(ink);opened=true;
    }
    check.Next();
   }
   var book=new Journal(test);var rows=book.Load();
   Check(rows.Count==2&&rows.All(r=>!r.Lan&&r.Done&&r.First>=0&&r.Times.Sum()==r.Duration),"standalone 1v1 and 2v2 persisted");
   var interrupted=new Table();interrupted.EnableHistory(test);interrupted.Begin();interrupted.Menu();
   Check(book.Load().Count(x=>x.End==1)==1,"manual leave without winner");
   var pending=new Table();pending.EnableHistory(test);pending.Begin();
   Check(book.Load().Count(x=>x.End==5)==1,"incomplete game has no inferred winner");pending.CloseLan();
   Check(book.Load().Count(x=>x.End==4)==1,"window close replaces pending");
   File.WriteAllText(Path.Combine(test,"bad.json"),"{");
   Check(book.Load().Count==4&&book.Error!="","bad record isolated");
   var bad=new Table();bad.EnableHistory(Path.Combine(test,"bad.json"));bad.Begin();bad.Menu();
   bad.screen=Front.Home;bad.Paint(ink);bad.Click(765,665);bad.Paint(ink);bad.Click(1000,610);
   Check(bad.game==null&&bad.StatFeedback.Contains("导出失败"),"unwritable destination does not block return");
   return 0;
  }catch(Exception e){Console.WriteLine("FAIL "+e);return 1;}
 }
}
