using System;
using System.Linq;
using FateInHand.Play;
using FateInHand.Core;

// Fixed seat layouts only for the preview and regression executables.
namespace FateInHand.Play {
 public partial class Table {
  internal bool CheckCounts(bool team)=>opportunities.Sum()==1&&opportunities[1]==1&&landed[1]==(team?2:1)&&choices[1,(int)Hand.Rock]==(team?2:1);
  internal bool CheckClean()=>opportunities.Sum()==0&&landed.Sum()==0&&choices.Cast<int>().Sum()==0;
  internal Move? TestPick=>pick;
  internal string TestTip=>tipMove.HasValue?Availability(tipMove.Value):"";
  internal string BadgeText=>statusTitle==null?"":statusTitle+statusLine+statusRule;
  internal int HoverX=>pointerX;internal int HoverY=>pointerY;
  internal string CheckHint()=>Plan().hint;
  internal string CheckTag(int seat)=>Plan().tags[seat-1];
  internal long GameClock=>now-start;
  internal void PreviewLoopback(){adapter=Array.IndexOf(interfaces,System.Net.IPAddress.Loopback);}
  internal Duel TestDuel=>((Combat)game).Rules;
  internal void RefreshTest()=>((Combat)game).Refresh();
  internal void SetupPreview(){RefreshTest();last=-1;Place();moved=now-1000;Animate();SaveState();}
 }
}
internal class Silent:Ink {
 public override void Box(int x,int y,int w,int h,int c){}
 public override void Label(int x,int y,int w,int h,string v,int s,int c){}
}
static class EffectTests {
 public static void SoundChecks(){
  var t=new Table();var ink=new Silent();
  var events=new System.Collections.Generic.List<string>();t.PlaySound+=events.Add;
  long clock=0;
  void Step(int ms){clock+=ms;t.Tick(clock);t.Paint(ink);}
  void Start(){
   t.Begin();var d=t.TestDuel;d.One.Place=d.Two.Place;d.One.HP=new Health(2,1);
   t.SetupPreview();Step(Table.RoundMs);Step(400);events.Clear();
  }
  void Fight(bool mine){
   Start();var d=t.TestDuel;
   d.Submit(d.Window,2,mine?Hand.Scissors:Hand.Rock,0);
   d.Submit(d.Window,1,mine?Hand.Rock:Hand.Scissors,0);
   Step(0);Step(1600);t.Click(635,530);Step(0);
   Check(!t.Showing&&t.game.Mine==mine&&events.SequenceEqual(new[]{"Reveal"}),"uniform reveal");
   events.Clear();
  }
  Check(t.MusicTrack=="Theme"&&t.LoopMusic,"home track");t.Menu();Check(t.MusicTrack=="Theme"&&t.LoopMusic,"select track");
  Start();Check(t.MusicTrack=="Theme"&&t.MusicLevel<.2f,"duck");
  t.Click(450,400);Step(0);t.Click(640,400);Step(0);t.Click(640,534);Step(0);
  Check(!t.Choosing&&events.Count==0,"no hand cue");
  Start();Step(9999);Check(t.Choosing&&events.Count==0,"early tick");
  for(int i=0;i<5;i++){Step(1);Step(999);Check(events.Count==i+1,"tick count");}
  Check(string.Join("/",events)=="Tick/Tick/Tick/Tick/Last","last 5");
  Fight(true);Check(t.MusicLevel>.3f,"normal volume");
  Step(10000);Step(300);Check(events.SequenceEqual(new[]{"Tick"}),"action tick");
  t.timerAudio=false;Step(1000);Check(events.Count==1,"tick muted");
  t.Preferences=3;Fight(false);
  var match=t.TestDuel;
  Check(match.Act(match.Window,2,Move.Attack,0,1),"bot strike");Step(0);
  Step(420);Check(events.Count==0,"before impact");Step(40);Step(40);
  Check(events.SequenceEqual(new[]{"Strike","Critical"}),"single critical cue");
  t.Preferences=51;Check(!t.timerAudio&&!t.battleAudio&&t.music&&t.revealSound,"mute groups");
  Fight(false);match=t.TestDuel;match.Act(match.Window,2,Move.Attack,0,1);Step(0);Step(670);
  Check(events.Count==0,"muted impact");
  t.Preferences=3;Start();t.TestDuel.One.HP=new Health(0,1);Step(10000);
  Check(events.Count==0,"observer silence");
  Console.WriteLine("PASS music states, 5 ticks, action, no private cue, impact sync, one critical, independent mute, observer");
 }

 public static void Home(Table t,Ink ink,Action<string> capture=null){
  void Paint(){t.Paint(ink);}
  void Click(int x,int y){t.Click(x,y);Paint();}
  void Save(string id){capture?.Invoke(id);}
  Paint();Check(t.screen==Front.Home&&t.Preferences==3,"startup");
  Click(300,407);Click(950,670);Check(t.screen==Front.Codex,"codex");
  Click(1150,40);Check(t.screen==Front.Codex,"no background click");
  Click(244,172);Save("CodexDragon");Click(494,175);Save("CodexMage");
  Click(974,174);Save("CodexMort");Click(749,174);Save("Codex");Click(232,600);
  Check(t.screen==Front.Selection&&t.roster.Length==4&&t.roster[0]==Hero.Mimic,"codex to selection");
  Click(1020,30);Click(1150,667);Click(845,416);Save("Guide");
  Check(t.screen==Front.Guide&&t.game==null,"practice");
  Click(630,568);Click(418,382);Click(614,570);Click(651,367);
  Click(715,174);Save("GuideMoves");Click(1000,172);Save("GuideEnd");
  Click(505,171);Save("GuideOrder");Click(180,89);
  Click(1145,39);Click(764,176);Click(930,425);Click(938,485);
  Check(t.Preferences==14&&t.screen==Front.Settings,"settings");Save("Settings");
  Click(860,610);Click(185,489);Click(1005,620);t.Tick(Table.RevealMs);
  Check(t.game!=null&&t.records&&t.cam.mode==-2&&!t.music&&t.revealSound,"settings applied");
  t.Menu();Paint();Click(1000,32);Click(1145,39);Click(360,610);
  Check(t.Preferences==3,"defaults");
  Console.WriteLine("PASS home, mode selection, codex, practice, preferences and return");
 }
 public static void Selection(Table t,Ink ink,Action<string> capture=null){
  long time=0;
  void Step(int ms){time+=ms;t.Tick(time);t.Paint(ink);}
  void Click(int x,int y){t.Click(x,y);Step(0);}
  void Save(string id){capture?.Invoke(id);}
  Step(0);Click(202,482);Click(1051,402);Save("Dragon");
  Click(1000,620);Step(999);Check(t.Lineup&&t.game==null,"duel preview");Save("Duel");
  Click(1120,620);Check(t.RoundIntro&&t.TestDuel.One.Form==Form.Initial,"initial form");
  t.Menu();Step(0);Click(720,30);Step(120);
  Check(t.roster.Length==4,"team mode");Save("Team");
  Click(290,639);Save("Mage");Click(1110,460);Save("Skills");
  Click(1050,620);Check(!t.Lineup,"modal input");Click(640,570);
  Click(490,639);Click(120,400);Click(923,402);Save("Slime");
  Click(720,635);Click(140,220);Check(t.roster[3]==t.roster[0],"duplicate");
  Click(1020,621);Step(640);Save("Duplicates");
  Click(150,631);Check(!t.Lineup&&t.select==3,"return");
  Click(355,425);Save("Mort");Click(1010,621);Step(1550);Save("Lineup");
  Step(Table.RevealMs-1551);Check(t.game==null&&t.Lineup,"early start");
  Step(1);Check(t.RoundIntro&&!t.Lineup&&t.TestDuel.Fighters.Count==4,"team start");
  Check(!t.TestDuel.Fighters[2].Revived&&t.TestDuel.Fighters[3].Hero==Hero.Mort,"seat mapping");
  Step(Table.RoundMs);Step(400);
  Check(t.Choosing&&t.TestDuel.Deadline-t.GameClock==15000,"full draw timer");
  t.Menu();Step(0);Click(500,24);Click(410,108);Check(t.select==0&&t.roster.Length==2,"random and resize");
  Console.WriteLine("PASS seat edits, forms, duplicates, return, skip, auto-start, full timer");
 }
 public static void Finale(Table t,Ink ink,Action<string> capture=null){
  long wall=0;
  void Step(int ms){wall+=ms;t.Tick(wall);t.Paint(ink);}
  void Save(string id){capture?.Invoke(id);}
  for(int k=0;k<3;k++){
   bool team=k!=1;
   t.roster=team?new[]{Hero.Aurien,Hero.Ignis,Hero.Mort,Hero.Aurien}:new[]{Hero.Ignis,Hero.Mort};
   t.Begin();var d=t.TestDuel;
   foreach(var f in d.Fighters){
    f.Place=f.Seat==1&&team?Location.C:Location.A;
    if(f.Team==(team?2:1))f.HP=new Health(1,1);
   }
   if(team){d.Two.Form=Form.Complete;d.Two.Power=new Health(2,1);}
   t.SetupPreview();Step(Table.RoundMs);
   void Vote(params Hand[] hands){
    Step(400);
    foreach(int id in d.Participants.ToArray())Check(d.Submit(d.Window,id,hands[id-1],t.GameClock),"end vote");
    Step(0);Step(1600);t.Click(640,535);Step(0);
   }
   if(team)Vote(Hand.Rock,Hand.Rock,Hand.Scissors,Hand.Scissors);
   Vote(Hand.Scissors,Hand.Rock);
   Check(d.Actor==2,"end actor");
   if(k==2)d.One.HP=new Health(0,1);
   Check(d.Act(d.Window,2,Move.Attack,t.GameClock,team?3:1),"end attack");
   Step(0);
   for(int n=0;n<10&&t.Playing;n++)Step(t.Holding?Table.HoldMs:t.beat.time);
   Check(t.Ending&&!t.Settling&&d.WinningTeam==(team?1:2),"team outcome");
   Check(t.MusicTrack==(team?"Victory":"Defeat")&&!t.LoopMusic,"outcome music");
   Check(t.CheckCounts(team),"score counts");
   Step(1240);Save(new[]{"Victory","Defeat","SpectatorVictory"}[k]);
   Step(Table.CelebrationMs-1241);Check(!t.Settling,"early settlement");
   Step(1);Check(t.Settling,"settlement missing");
   Check(t.MusicTrack==(team?"Victory":"Defeat")&&!t.LoopMusic,"retain cue through settlement");
   Save(new[]{"Summary","DuelSummary","SpectatorSummary"}[k]);
   if(k==0){
    t.Click(920,30);Step(0);Check(t.records,"history");Save("SummaryHistory");
    t.Click(1000,620);Step(0);
    Check(t.RoundIntro&&!t.Ending&&!t.records&&t.CheckClean(),"rematch reset");
   }else if(k==1){
    t.Click(620,528);Check(t.game==null&&!t.Ending,"confirm");
   }else{
    Step(14999);Check(t.Settling,"premature exit");
    Step(1);Check(t.game==null&&!t.Ending&&t.roster.Length==4,"timeout");
   }
   Check(t.MusicTrack=="Theme"&&t.LoopMusic,"resume theme");
  }
  Console.WriteLine("PASS victory, defeat, eliminated teammate victory, counts, history, rematch, confirm and timeout");
 }

 static void Check(bool ok,string what){if(!ok)throw new Exception("Effects: "+what);}
 public static void Run(Table t,Ink ink,Action<string> capture=null){
  long now=0;
  void Paint(){t.Tick(now);t.Paint(ink);}
  void Advance(int ms){now+=ms;Paint();}
  void Save(string id){if(capture!=null)capture(id);}
  void Resolve(params Hand[] hands){
   var d=t.TestDuel;var seats=d.Participants.ToArray();
   int w=d.Window;
   foreach(int seat in seats)Check(d.Submit(w,seat,hands[seat-1],d.Deadline-15000),"submit");
   Paint();Advance(1650);Check(t.CanConfirm,"confirmation");
   t.Click(640,536);Paint();
  }
  void Begin(Hero hero,bool dragon=false,bool ranged=false){
   t.roster=new[]{hero,Hero.Aurien,Hero.Mimic,Hero.Mort};
   t.Begin();var d=t.TestDuel;
   d.One.Place=Location.A;d.Two.Place=Location.C;
   d.Fighters[2].Place=ranged?Location.B:Location.A;d.Fighters[3].Place=Location.A;
   if(dragon){
    d.One.Form=Form.Complete;d.One.Power=new Health(2,1);
    d.Fighters[2].HP=new Health(1,1);
   }
   t.SetupPreview();
   Check(t.RoundIntro&&!t.Choosing,"intro");
   Advance(Table.RoundMs-1);Check(t.RoundIntro&&t.GameClock==0,"intro timer");
   Advance(1);Check(!t.RoundIntro&&t.GameClock==0,"opening timer");
   Advance(400);
   Resolve(Hand.Rock,Hand.Rock,Hand.Scissors,Hand.Scissors);
   Advance(400);Resolve(Hand.Rock,Hand.Scissors);
   Check(t.game.Mine,"P1 action");
  }
  void Preview(Move move,int target,string id,string expected,bool execute=false){
   var d=t.TestDuel;
   var ops=t.game.Options().ToList();
   int i=ops.FindIndex(v=>v.move==move&&v.target==target);
   Check(i>=0,"missing action "+id);
   int w=d.Window;long time=t.GameClock;
   t.CheckAction(ops[i],false,id=="PlanBreath");
   int x=t.HoverX,y=t.HoverY;
   t.PointAt(x,y);Paint();Save(id);
   Check(t.CheckHint().Contains(expected)&&d.Window==w&&time==t.GameClock,"passive "+id);
   Check(t.TurnCaption().Contains("P2 待行动"),"queue");
   if(id=="PlanBreath")Check(t.CheckTag(3)=="第 1 位"&&t.CheckTag(4)=="第 2 位","target order");
   if(execute)t.Click(x,y);else t.CancelAction();
   t.PointAt(-1,-1);Paint();
   if(!execute)Check(t.CheckHint()==null,"exit hover");
  }
  void Act(Move move,int target=0){
   var d=t.TestDuel;
   Check(d.Act(d.Window,1,move,d.Deadline-15000,target),"action "+move);
   Paint();
  }
  void Expect(Fx fx,int at,string name){
   Check(t.Playing&&t.beat.kind==fx,"expected "+name);
   int duration=t.beat.time,w=t.TestDuel.Window;
   Advance(at);Save(name);
   t.Click(175,610);
   Check(t.Playing&&t.TestDuel.Window==w,"action during animation");
   Advance(duration-at);
  }
  void Hold(string name){
   Check(t.Holding&&!t.RoundIntro&&t.draw==null,"hold "+name);
   long time=t.GameClock;
   Advance(1000);Save(name+"End");
   Advance(999);Check(t.Holding&&t.GameClock==time,"hold timer");
   Advance(1);Check(!t.Holding&&t.GameClock==time,"resume");
  }
  Begin(Hero.Aurien);
  t.PointAt(460,578);Paint();Check(t.TestTip.Contains("按 1"),"silence hover");Save("SkillInfo");
  t.Shortcut('1');Paint();Check(t.TestPick==Move.Silence,"skill hotkey");
  t.Shortcut('2');Paint();Check(t.TestPick==Move.Pull&&t.game.Mine,"confirm required");
  t.Shortcut('M');Paint();Check(t.TestPick==Move.Travel,"move key");
  t.Shortcut('A');Paint();Check(t.TestPick==Move.Attack,"attack key");
  t.CancelAction();
  t.TestDuel.One.StartCooldown(SkillKind.Silence,t.TestDuel.Round-1,2);
  t.TestDuel.One.Fortune=4;t.RefreshTest();Paint();t.Shortcut('1');
  Check(!t.TestPick.HasValue&&t.TestTip.Contains("第 "+(t.TestDuel.Round+2)+" 回合恢复"),"cooldown lock");Save("Cooldown");
  t.PointAt(50,207);Paint();Check(t.BadgeText.Contains("4 / 5"),"fortune hover");Save("FavorInfo");
  t.PointAt(-1,-1);Paint();
  Console.WriteLine("PASS HUD hotkeys, two-step confirmation, cooldown lock, favor tooltip");
  Begin(Hero.Ignis);
  var demo=t.TestDuel;
  demo.One.PoisonSource=4;demo.One.PoisonRound=0;
  demo.One.FrozenFrom=2;demo.One.FrozenUntil=3;demo.One.Form=Form.Complete;
  var slime=demo.Fighters[2];slime.PoisonSource=1;slime.PoisonRound=1;
  slime.FrozenFrom=1;slime.FrozenUntil=2;
  t.RefreshTest();
  void Inspect(int x,string label){
   t.PointAt(x,102);Paint();Check(t.BadgeText.Contains(label),"status "+label);
  }
  Inspect(126,"还剩 5");Check(!t.BadgeText.Contains("静止"),"single effect");Save("StatusPoison");
  Inspect(162,"第 3 回合");Save("StatusFreeze");Inspect(198,"龙息");
  Inspect(1154,"下回合起可排毒");Inspect(1118,"无法争夺");Inspect(1082,"青色副条");Save("StatusRevive");
  t.PointAt(126,138);Paint();Check(t.BadgeText=="","status exit");
  Console.WriteLine("PASS mirrored horizontal status rows, poison, pending/active freeze, form, revival and pointer exit");
  // Exercise real hit regions through both renderers' shared input path.
  Begin(Hero.Ignis);
  var preview=t.TestDuel;
  preview.One.HP=new Health(2,1);preview.One.PoisonSource=4;preview.One.PoisonRound=0;
  t.RefreshTest();Paint();
  Check(t.game.d.Me.HealthFill==.5f&&t.game.d.Fighters[2].HealthFill==.75f&&t.game.d.Fighters[2].ReserveFill==.25f,"four-unit meters");
  var attack=t.game.Options().First(v=>v.move==Move.Attack&&v.target==4);
  int originalWindow=preview.Window;
  t.CheckAction(attack,false,true);Paint();Save("AttackTarget");
  t.Click(65,300);Paint();Check(preview.Window==originalWindow,"ally rejected");
  t.CancelAction();Paint();t.Click(1195,310);Paint();Check(preview.Window==originalWindow,"cancelled target ignored");
  t.CheckAction(attack,false);t.CheckAction(t.game.Options().First(v=>v.move==Move.Travel),false);
  Advance(260);Check(preview.Window==originalWindow&&preview.Deadline-t.GameClock==14740,"switch keeps deadline");
  t.CancelAction();Paint();t.CheckAction(attack,true,true);
  Check(preview.Window!=originalWindow||t.Playing,"model attack");
  Begin(Hero.Ignis);
  var viaCard=t.game.Options().First(v=>v.move==Move.Attack&&v.target==4);
  t.CheckAction(viaCard);Check(t.Playing,"portrait attack");
  Begin(Hero.Ignis);var travel=t.game.Options().First(v=>v.move==Move.Travel);
  t.CheckAction(travel);Check(t.TestDuel.One.Place==travel.place,"map destination");
  Begin(Hero.Aurien);t.CheckAction(t.game.Options().First(v=>v.move==Move.Pull));
  Check(t.Playing,"pull requires confirm");
  Begin(Hero.Mort);t.TestDuel.One.PoisonSource=3;t.TestDuel.One.PoisonRound=0;t.RefreshTest();
  t.CheckAction(t.game.Options().First(v=>v.move==Move.Detox));Check(!t.TestDuel.One.Poisoned,"confirm detox");
  Console.WriteLine("PASS model and portrait attack, ally rejection, cancel, switch, timer, destination, pull, detox and HP");
  // Last action in a duel must show the finished model before the round banner.
  t.roster=new[]{Hero.Ignis,Hero.Mort};
  t.Begin();Advance(Table.RoundMs);Advance(400);
  Resolve(Hand.Rock,Hand.Scissors);
  Act(Move.Transform);
  for(int i=0;i<2;i++){Advance(400);Resolve(Hand.Rock,Hand.Scissors);}
  Expect(Fx.Transform,600,"DuelTransform");
  Hold("DuelTransform");
  Check(t.RoundIntro&&t.TestDuel.Round==2&&t.draw==null,"duel transition");
  Advance(750);Save("DuelRound");Advance(750);Advance(400);
  Check(t.Choosing&&t.TestDuel.Deadline-t.GameClock==15000,"duel decision");
  Console.WriteLine("PASS duel transform -> 2000ms hold -> 1500ms round -> 400ms opening -> 15000ms choice");
  Begin(Hero.Ignis,true);
  Preview(Move.Attack,4,"PlanReverse","P4 莫尔特");
  Preview(Move.Attack,3,"PlanBreath","直接命中",true);
  Expect(Fx.Breath,540,"Breath");Expect(Fx.Rebirth,1110,"Rebirth");Expect(Fx.Breath,640,"Second");
  Hold("Rebirth");
  Check(!t.Playing&&t.TestDuel.Actor==2&&t.TestDuel.Fighters[2].Revived,"sequence end");
  long available=t.TestDuel.Deadline-t.GameClock;
  Check(available==15000,"next timer "+available);
  Check(!t.TurnCaption().Contains("待行动"),"queue advanced");
  Begin(Hero.Aurien);Preview(Move.Pull,0,"PlanPull","随机");
  Preview(Move.Silence,4,"PlanSilence","下一回合");Act(Move.Pull);Expect(Fx.Pull,510,"Pull");Hold("Pull");
  Begin(Hero.Mort,false,true);
  Preview(Move.Travel,0,"PlanMove","移动");
  Preview(Move.Poison,4,"PlanNear","直接中毒");
  t.records=true;Paint();Preview(Move.Poison,3,"PlanPoison","异地判定",true);t.records=false;Advance(400);Resolve(Hand.Rock,0,Hand.Scissors);
  Expect(Fx.Poison,302,"Poison");Hold("Poison");
  foreach(var hero in new[]{Hero.Ignis,Hero.Aurien,Hero.Mimic}){
   Begin(hero);
   if(hero==Hero.Mimic)Preview(Move.Copy,2,"PlanCopy","队友");
   if(hero==Hero.Ignis)Preview(Move.Transform,0,"PlanTransform","两名敌人");
   Act(hero==Hero.Ignis?Move.Transform:hero==Hero.Aurien?Move.Silence:Move.Copy,3);
   for(int i=0;i<2;i++){Advance(400);Resolve(Hand.Rock,0,Hand.Scissors,Hand.Scissors);}
   var fx=hero==Hero.Ignis?Fx.Transform:hero==Hero.Aurien?Fx.Silence:Fx.Copy;
   int rev=t.sky.revision;
   Expect(fx,570,fx.ToString());
   if(hero==Hero.Ignis)Check(t.sky.revision>rev&&t.TestDuel.One.Form==Form.Complete,"new model visible");
   Hold(fx.ToString());
   var d=t.TestDuel;
   Check(d.Act(d.Window,2,Move.End,t.GameClock),"end second action");Paint();
   Check(t.RoundIntro&&d.Round==2&&t.draw==null,"second intro");
   Advance(750);Save("RoundTwo");Advance(750);
   Check(t.draw!=null&&!t.RoundIntro&&d.Deadline-t.GameClock==15000,"round timer");
  }
  foreach(var hero in new[]{Hero.Ignis,Hero.Aurien,Hero.Mimic,Hero.Mort}){
   Begin(hero);Act(Move.Attack,3);
   var fx=new[]{Fx.Claw,Fx.Bolt,Fx.Bounce,Fx.Blade}[(int)hero];
   Expect(fx,565,fx.ToString());Check(!t.Playing,"ordinary attack pacing");
  }
  Begin(Hero.Mort);t.TestDuel.One.PoisonSource=3;t.TestDuel.One.PoisonRound=0;t.TestDuel.One.HP=new Health(1,1);Paint();
  Preview(Move.Detox,0,"PlanDetox","阵亡");
  t.CheckAction(t.game.Options().First(v=>v.move==Move.Detox),false);
  Advance(400);Check(t.CheckHint()!=null&&t.TestDuel.Deadline-t.GameClock==14600,"hover countdown");
  t.PointAt(-1,-1);
  Console.WriteLine("PASS hover, queue, travel, poison range, detox warning, ally copy and click-through");
  Console.WriteLine("PASS four attacks, transform, silence, pull, copy, ranged poison, breath-revive-breath, full next timer");
 }
}



