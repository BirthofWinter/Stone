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
  internal bool GearVisible=>gear;
  internal int TrainingStep=>lessonStep;
  internal SeatState LessonState=>lessonFight?.d;
  internal PlayerInfo CardAt(int i)=>VisibleFighter(i);
  internal string BadgeText=>statusTitle==null?"":statusTitle+statusLine+statusRule;
  internal int HoverX=>pointerX;internal int HoverY=>pointerY;
  internal string CheckHint()=>Plan().hint;
  internal string CheckTag(int seat)=>Plan().tags[seat-1];
  internal long GameClock=>now-start;
  internal void CheckLight(Ink ink){
   if(beat==null||RoundIntro)return;
   var prior=g;
   try{g=ink;PaintLight();}finally{g=prior;}
  }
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
 sealed class LightCheck:Silent {
  public int total;
  public readonly System.Collections.Generic.HashSet<LightShape> shapes=new System.Collections.Generic.HashSet<LightShape>();
  public override void Light(LightShape shape,int color,float x,float y,float w,float h,float opacity,float angle){
   Check(color>=0&&color<LightArt.Colors.Length&&w>0&&h>0&&opacity>0&&opacity<=1&&
    Math.Abs(x)+Math.Abs(y)+w+h+Math.Abs(angle)<10000,"valid light parameters");
   Check(++total<240,"effect draw budget");shapes.Add(shape);
  }
 }

 public static void SoundChecks(){
  var t=new Table();var ink=new Silent();
  var events=new System.Collections.Generic.List<string>();t.PlaySound+=events.Add;
  long clock=0;
  void Step(int ms){clock+=ms;t.Tick(clock);t.Paint(ink);}
  void Start(){
   t.Begin();var d=t.TestDuel;d.One.Place=d.Two.Place;d.One.HP=new Health(2,1);
   t.SetupPreview();Step(Table.FirstRoundMs);Step(Table.OpenMs);events.Clear();
  }
  void Fight(bool mine){
   Start();var d=t.TestDuel;
   d.Submit(d.Window,2,mine?Hand.Scissors:Hand.Rock,0);
   d.Submit(d.Window,1,mine?Hand.Rock:Hand.Scissors,0);
   Step(0);Step(Table.FlipMs);t.Click(635,530);Step(0);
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
  Step(t.beat.turnMs+420);Check(events.SequenceEqual(new[]{"Scalpel"}),"blade windup before impact");Step(40);Step(40);
  Check(events.SequenceEqual(new[]{"Scalpel","BladeHit","Critical"}),"single critical cue");
  t.Preferences=51;Check(!t.timerAudio&&!t.battleAudio&&t.music&&t.revealSound,"mute groups");
  Fight(false);match=t.TestDuel;match.Act(match.Window,2,Move.Attack,0,1);Step(0);Step(t.beat.turnMs+670);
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
  var rosterBefore=t.roster.ToArray();
  void Key(char key){t.Shortcut(key);Paint();}
  void Vote(char key){Key(key);Key('\r');}
  Click(575,671);Check(t.screen==Front.Training&&t.game==null,"enter training");
  Vote('W');Check(t.LessonState.Ask&&t.LessonState.Round==1,"training tie");
  Vote('Q');Check(t.LessonState.Ask&&t.LessonState.Round==2,"training loss");
  for(int wins=0;wins<=2;wins++){
   Click(1080,90);Check(t.TrainingStep==0&&t.LessonState.Round==1,"training reset");
   Click(450,512);Click(820,511);Save("LearnVote");Click(630,605);
   Check(t.LessonState.Mine,"training move ready");
   Key('M');t.CancelAction();Paint();Click(900,272);
   Check(t.TrainingStep==0,"cancel movement");
   Click(450,512);Save("LearnMove");Click(871,259);
   Check(t.TrainingStep==1&&t.LessonState.Me.Place==t.LessonState.Fighters[1].Place,"training moved");
   Vote('E');Key('A');Save("LearnAttack");Click(790,276);Check(t.TrainingStep==1,"no ally attack");
   Click(978,276);Check(t.LessonState.Fighters[1].HealthFill==.75f,"training attack");
   Vote('E');Key('1');Save("LearnTransform");Click(633,604);
   Check(t.LessonState.Stage==DuelPhase.Judge,"training judge");
   Vote('W');Vote(wins>0?'E':'Q');Save("LearnJudge");
   Vote(wins>1?'E':'Q');
   Check(t.TrainingStep==3&&t.LessonState.Me.Form==(wins==0?Form.Weak:wins==1?Form.Normal:Form.Complete),"training form");
   Save("LearnFinish");
  }
  Click(182,92);Check(t.screen==Front.Home&&t.LessonState==null&&t.game==null&&t.roster.SequenceEqual(rosterBefore),"training leave");
  Click(1150,667);Click(1030,90);Check(t.screen==Front.Training,"guide entry");Click(180,89);
  Console.WriteLine("PASS training input, cancel, movement, attack, three forms, reset, exit and roster");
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
  void Hover(int x,int y){t.PointAt(x,y);Paint();}
  Hover(1100,38);Click(1100,38);
  Check(!t.GearVisible&&t.screen==Front.Home&&t.roster[t.localSeat-1]==Hero.Mimic,"no portrait action after selection");
  Save("HomeAfterSelection");
  Hover(1100,135);Check(!t.GearVisible,"no invisible panel");
  Hover(1242,30);Check(t.GearVisible,"open on hover");Click(1242,30);Check(t.GearVisible,"click not toggle");
  Hover(1180,46);Hover(1100,132);Check(t.GearVisible,"diagonal bridge");
  Click(1100,130);Click(1100,298);Click(1100,341);
  Check(t.Preferences==14&&t.screen==Front.Home&&t.GearVisible,"settings");Save("Settings");
  Hover(-1,-1);Check(!t.GearVisible,"leave window");
  Click(185,489);Hover(1242,30);Check(t.GearVisible,"selection hover");Save("SelectSettings");Hover(600,400);Click(1005,620);t.Tick(Table.RevealMs);
  Check(t.game!=null&&t.records&&t.cam.mode==-2&&!t.music&&t.revealSound,"settings applied");
  t.Menu();Paint();Click(1000,32);Hover(1242,30);Click(1100,413);Hover(500,400);
  Check(t.Preferences==3,"defaults");
  Console.WriteLine("PASS home, mode selection, codex, practice, preferences and return");
 }
 public static void Selection(Table t,Ink ink,Action<string> capture=null){
  long time=0;
  void Step(int ms){time+=ms;t.Tick(time);t.Paint(ink);}
  void Click(int x,int y){t.Click(x,y);Step(0);}
  void Save(string id){capture?.Invoke(id);}
  Step(0);Click(202,482);for(int j=0;j<4;j++){Click(718+j*110,402);Save("Ignis"+j);
   Click(1144,350);Check(t.Inspecting&&t.cam.zoom>1.3f,"inspect");
   var batches=t.sky.pawns[0].faces.Values.OfType<Sky.SmoothGroup>().ToArray();
   if(batches.Length>0)Check(batches.All(b=>b.atlas==4+j&&b.Count<=60000)&&batches.Sum(b=>b.Count)>=450000,"showcase detail");
   if(Sky.IgnisAnimated){
    var pieces=batches.OfType<Sky.DragonBatch>().ToArray();
    Check(pieces.Length>0&&pieces.Any(part=>part.Blended),"Ignis rig");
    var dragon=t.sky.pawns[0];
    foreach(var clip in new[]{Sky.Motion.Idle,Sky.Motion.Hop,Sky.Motion.Strike,Sky.Motion.Hit,Sky.Motion.Transform,Sky.Motion.Defeat}){
     dragon.clip=clip;
     for(int k=0;k<=20;k++){
      dragon.phase=k/20f;
      foreach(var joint in pieces[0].bones){
       joint.Sample(dragon,k*.2,out var pos,out var x,out var y,out var z);
       float norm=x.x*x.x+x.y*x.y+x.z*x.z;
       Check(norm>.55f&&norm<1.65f&&Math.Abs(pos.y)<200,"Ignis joint transform");
      }
     }
    }
    dragon.clip=Sky.Motion.Idle;dragon.phase=0;
   }
   Save("Inspect"+j);Click(423,645);Check(t.Inspecting,"change inspected form");
   if(j%2==0)t.CancelAction();else Click(1060,29);
   Step(0);Check(!t.Inspecting&&t.cam.zoom==1,"leave inspection");}
  Click(1051,402);Save("Dragon");
  Click(1000,620);Step(999);Check(t.Lineup&&t.game==null,"duel preview");Save("Duel");
  Click(1120,620);Check(t.RoundIntro&&t.TestDuel.One.Form==Form.Initial,"initial form");
  t.Menu();Step(0);Click(720,30);Step(120);
  Check(t.roster.Length==4,"team mode");Save("Team");
  Click(290,639);Save("Mage");Click(1144,350);
  Check(t.Inspecting,"mage inspect");
  var mage=t.sky.pawns[0].faces.Values.OfType<Sky.SmoothGroup>().ToArray();
  if(Sky.AurienMask!=null)Check(mage.All(b=>b.atlas==Sky.AurienAtlas&&b.Count<=60000)&&mage.Sum(b=>b.Count)==3*Sky.AurienMask.Length,"mage geometry");
  Save("InspectAurien");t.CancelAction();Step(0);Click(1110,460);Save("Skills");
  Click(1050,620);Check(!t.Lineup,"modal input");Click(640,570);
  Click(490,639);Click(120,400);Save("MimicSelect");Click(1144,350);
  Check(t.Inspecting,"Mimic inspection");
  for(int j=0;j<5;j++){
   Click(330+j*148,642);Save("InspectMimic"+j);
  }
  t.CancelAction();Step(0);Click(760,402);Save("Slime");
  Click(720,635);Click(140,220);Check(t.roster[3]==t.roster[0],"duplicate");
  Click(1020,621);Step(640);Save("Duplicates");
  Click(150,631);Check(!t.Lineup&&t.select==3,"return");
  Click(355,425);Save("MortSelect");Click(1144,350);
  Check(t.Inspecting,"Mort inspection");
  var doctor=t.sky.pawns[0].faces.Values.OfType<Sky.SmoothGroup>().ToArray();
  if(Sky.MortLoaded)Check(doctor.Length>0&&doctor.All(b=>b.atlas==Sky.MortAtlas&&b.Count<=60000)&&doctor.Sum(b=>b.Count)>450000,"Mort model");
  Save("InspectMort");t.CancelAction();Step(0);Click(1010,621);Step(1550);Save("Lineup");
  Step(Table.RevealMs-1551);Check(t.game==null&&t.Lineup,"early start");
  Step(1);Check(t.RoundIntro&&!t.Lineup&&t.TestDuel.Fighters.Count==4,"team start");
  Check(!t.TestDuel.Fighters[2].Revived&&t.TestDuel.Fighters[3].Hero==Hero.Mort,"seat mapping");
  Check(t.sky.pawns.All(a=>a.sx==0),"empty battlefield");
  int gateSounds=0;
  void CountGate(string id){if(id=="Arrival")gateSounds++;}
  t.PlaySound+=CountGate;
  Step(820);Save("ArenaOpen");
  Check(gateSounds==0,"no teleport before rune");
  Step(1390);Save("Arrival");
  Check(t.sky.pawns.All(a=>a.sx>0&&a.sy>0)&&t.GameClock==0,"party in transit");
  Step(2000);Save("Landed");
  Check(gateSounds==1,"one shared teleport cue");t.PlaySound-=CountGate;
  Check(t.sky.pawns.All(a=>a.sx==1&&a.ringScale==1)&&t.GameClock==0,"party arrived");
  Step(Table.FirstRoundMs-4210);Step(Table.OpenMs);
  Check(t.Choosing&&t.TestDuel.Deadline-t.GameClock==15000,"full draw timer");
  t.Menu();Step(0);Click(500,24);Click(410,108);Check(t.select==0&&t.roster.Length==2,"random and resize");
  Console.WriteLine("PASS seat edits, forms, duplicates, return, skip, auto-start, full timer");
 }
 public static void Finale(Table t,Ink ink,Action<string> capture=null){
  long wall=0;
  void Step(int ms){wall+=ms;t.Tick(wall);t.Paint(ink);}
  void Save(string id){capture?.Invoke(id);}
  for(int k=0;k<4;k++){
   bool team=k==0||k==2;
   t.roster=team?new[]{Hero.Aurien,Hero.Ignis,Hero.Mort,Hero.Aurien}:new[]{Hero.Ignis,k==3?Hero.Mimic:Hero.Mort};
   t.Begin();var d=t.TestDuel;
   foreach(var f in d.Fighters){
    f.Place=f.Seat==1&&team?Location.C:Location.A;
    if(f.Team==(team?2:1))f.HP=new Health(1,1);
   }
   if(team){d.Two.Form=Form.Complete;d.Two.Power=new Health(2,1);}
   t.SetupPreview();Step(Table.FirstRoundMs);
   void Vote(params Hand[] hands){
    Step(Table.OpenMs);
    foreach(int id in d.Participants.ToArray())Check(d.Submit(d.Window,id,hands[id-1],t.GameClock),"end vote");
    Step(0);Step(Table.FlipMs);t.Click(640,535);Step(0);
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
   Step(1240);Save(new[]{"Victory","Defeat","SpectatorVictory","GelVictory"}[k]);
   var victor=t.sky.pawns[1];
   if(team)Check(victor.clip==Sky.Motion.Transform&&(k==2||t.sky.pawns[0].clip==Sky.Motion.Pull),"team victory motions");
   else Check(t.cam.zoom>1.8f&&(k==3?victor.y>30:victor.salute>.35f),"solo celebration pose");
   if(k==2)Check(t.sky.pawns[0]==null,"eliminated teammate hidden");
   Step(Table.CelebrationMs-1241);Check(!t.Settling,"early settlement");
   Step(1);Check(t.Settling,"settlement missing");
   Check(t.MusicTrack==(team?"Victory":"Defeat")&&!t.LoopMusic,"retain cue through settlement");
   Save(new[]{"Summary","DuelSummary","SpectatorSummary","GelSummary"}[k]);
   if(k==0){
    t.Click(920,30);Step(0);Check(t.records,"history");Save("SummaryHistory");
    t.Click(1000,620);Step(0);
    Check(t.RoundIntro&&!t.Ending&&!t.records&&t.CheckClean(),"rematch reset");
   }else if(!team){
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
  int chainSounds=0;
  void HearChain(string key){if(key=="ChainDrag")chainSounds++;}
  t.PlaySound+=HearChain;
  var spellCues=new System.Collections.Generic.List<string>();
  void SpellCue(string id){if(id=="Singularity"||id.StartsWith("Vortex"))spellCues.Add(id);}
  long now=0;
  void Paint(){t.Tick(now);t.Paint(ink);}
  void Advance(int ms){now+=ms;Paint();}
  void Save(string id){
   var light=new LightCheck();if(id=="StatusFreeze")t.Paint(light);else t.CheckLight(light);
   void Require(LightShape shape){Check(light.shapes.Contains(shape),id+" missing "+shape);}
   if(id=="Rebirth"){Require(LightShape.Drop);Require(LightShape.Rune);}
   if(id=="MistPoisonTouch"||id=="MistPoison")Require(LightShape.Fog);
   if(id=="Breath"||id=="GelBreath"){Require(LightShape.Flame);Require(LightShape.Cinder);}
   if(id=="Miss")Check(!light.shapes.Contains(LightShape.Ring),"no blast on miss");
   if(id=="Silence"||id=="SilenceLock"||id=="SilenceStart")Check(t.links.Count>0,"chain mesh");
   if(id=="StatusFreeze")Require(LightShape.Link);
   if(id=="SilenceEnd")Check(t.links.Count>0,"persistent chains");
   if(id=="PoisonTouchEnd")Check(t.magic[15].points.Count>0,"persistent venom");
   if(id=="Copy")Check(t.magic[13].points.Count>0,"copy strands");
   if(id.EndsWith("Ignite"))Require(LightShape.Tongue);
   if(id.EndsWith("Cover"))Check(t.magic[17].uv.Count+t.magic[18].uv.Count>1000,"vortex surface");
   if(id.EndsWith("Unwind")||id.EndsWith("Fade")){
    var shell=t.magic[t.TestDuel.One.Form==Form.Complete?18:17];
    Check(shell.burn>0&&shell.burn<291&&t.magic[7].points.Count>0,"burn and sparks");
   }
   if(id.EndsWith("Cinders"))Check(t.magic[17].points.Count+t.magic[18].points.Count==0&&t.magic[9].points.Count>0,"only sparks remain");
   if(id=="Pull"){Check(t.PullFocus&&t.shock>.25f,"pull peak");Check(t.magic[19].uv.Count>3500,"orbital mesh");Require(LightShape.Star);Require(LightShape.Lens);
    var disk=t.magic[19].points;
    var rim=disk.Take(112).Select(p=>.6f*p.y+.8f*p.z);
    Check(rim.Max()-rim.Min()>Sky.Radius(t.roster.Length)*1.8f,"disk depth");
    Check(t.magic[3].Visible&&t.magic[3].orbitScale>Sky.Radius(t.roster.Length),"horizon covers platform");Check(t.magic[3].points.Count>0,"hole");}
   if(id=="WindPair12")Require(LightShape.Star);
   if(id=="Pair01"||id=="Pair30")Require(LightShape.Edge);
   if(t.Holding||t.RoundIntro)Check(light.total==0,"effect leaked into hold or intro");
   if(capture!=null)capture(id);
  }
  void Resolve(params Hand[] hands){
   var d=t.TestDuel;var seats=d.Participants.ToArray();
   int w=d.Window;
   foreach(int seat in seats)Check(d.Submit(w,seat,hands[seat-1],d.Deadline-15000),"submit");
   Paint();t.Shortcut('\r');Check(t.Showing,"no skipping flip");
   Advance(Table.FlipMs);Check(t.CanConfirm,"confirmation");
   if(t.draw.Source!=0)for(int j=0;j<t.roster.Length;j++)
    Check(t.CardAt(j)==t.draw.BeforeRoll[j],"skill reveal uses pre-effect cards");
   t.PointAt(1242,30);t.Shortcut('\r');Check(t.Showing,"hover blocks result confirmation");
   t.PointAt(-1,-1);t.Shortcut('\r');Paint();Check(!t.Showing,"Enter confirms result");
  }
  void Begin(Hero hero,bool dragon=false,bool ranged=false,Hero? opponent=null){
   t.roster=new[]{hero,Hero.Aurien,opponent??Hero.Mimic,Hero.Mort};
   if(opponent.HasValue){
    var others=new[]{Hero.Ignis,Hero.Aurien,Hero.Mimic,Hero.Mort}.Where(h=>h!=hero&&h!=opponent.Value).ToArray();
    t.roster[1]=others[0];t.roster[3]=others[1];
   }
   t.Begin();var d=t.TestDuel;
   d.One.Place=Location.A;d.Two.Place=Location.C;
   d.Fighters[2].Place=ranged?Location.B:Location.A;d.Fighters[3].Place=opponent.HasValue?Location.B:Location.A;
   if(dragon){
    d.One.Form=Form.Complete;d.One.Power=new Health(2,1);
    d.Fighters[2].HP=new Health(1,1);
   }
   t.SetupPreview();
   Check(t.RoundIntro&&!t.Choosing,"intro");
   Advance(Table.FirstRoundMs-1);Check(t.RoundIntro&&t.GameClock==0,"intro timer");
   Advance(1);Check(!t.RoundIntro&&t.GameClock==0,"opening timer");
   Advance(Table.OpenMs);
   Resolve(Hand.Rock,Hand.Rock,Hand.Scissors,Hand.Scissors);
   Advance(Table.OpenMs);Resolve(Hand.Rock,Hand.Scissors);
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
   Check(d.Act(d.Window,1,move,t.GameClock,target),"action "+move);
   Paint();
  }
  void Expect(Fx fx,int at,string name){
   Check(t.Playing&&t.beat.kind==fx,"expected "+name);
   if(fx==Fx.Transform||fx==Fx.Pull){
    var form=t.TestDuel.One.Form;
    string wanted=fx==Fx.Pull?"Singularity":form==Form.Complete?"VortexGold":form==Form.Normal?"VortexNormal":"VortexWeak";
    Check(spellCues.Count==1&&spellCues[0]==wanted,"spell sound "+wanted+" got "+string.Join(",",spellCues)+" enabled "+t.battleAudio+" at "+name);
    spellCues.Clear();
   }
   int duration=t.beat.time,w=t.TestDuel.Window;
   if(fx==Fx.Transform||fx==Fx.Pull){
    float prev=0;
    for(int n=0;n<=duration;n++){
     float phase=t.beat.Phase(n);
     Check(phase>=prev-.000001f&&phase-prev<.001f,"smooth phase "+name);
     prev=phase;
    }
    Check(prev==1,"motion reaches end");
   }
   if(fx==Fx.Transform){
    if(t.TestDuel.One.Form==Form.Complete)Check(t.beat.time==8100&&Math.Abs(t.beat.PhaseMs(.46f)-4101)<=1,"extended roar only");
    int first=t.beat.PhaseMs(.06f);at=t.beat.PhaseMs(.14f);
    Advance(first);Save(name+"Ignite");Advance(at-first);
   }else if(fx==Fx.Silence||fx==Fx.Pull){
    int start=fx==Fx.Pull?duration/4:t.beat.PhaseMs(.2f);
    at=t.beat.PhaseMs(.43f);
    Advance(start);Save(name+"Start");Advance(at-start);
   }else{
    at+=t.beat.turnMs;Advance(at);
   }
   Save(name);
   if(Sky.GelAnimated){
    if(fx==Fx.Bounce)Check(t.sky.pawns[t.beat.a].clip==Sky.Motion.Strike,"Mimic strike");
    if(fx==Fx.Copy)Check(t.sky.pawns[t.beat.b].clip==Sky.Motion.Absorb,"Mimic copy");
    if(fx==Fx.Rebirth)Check(t.sky.pawns[t.beat.a].clip==Sky.Motion.Rebirth,"Mimic rebirth");
   }
   if(Sky.IgnisAnimated&&t.roster[t.beat.a]==Hero.Ignis&&(fx==Fx.Breath||fx==Fx.Claw||fx==Fx.Transform)){
    var source=t.sky.pawns[t.beat.a];
    Check(source.clip==(fx==Fx.Transform?Sky.Motion.Transform:Sky.Motion.Strike),"Ignis clip "+name);
    if(fx==Fx.Breath)Check(Sky.DragonMouth(source).y>source.y+10,"breath origin");
   }
   if(t.roster[t.beat.a]==Hero.Aurien&&(fx==Fx.Bolt||fx==Fx.Silence||fx==Fx.Pull)){
    var caster=t.sky.pawns[t.beat.a];
    Check(caster.clip==(fx==Fx.Bolt?Sky.Motion.Strike:fx==Fx.Pull?Sky.Motion.Pull:Sky.Motion.Silence)&&caster.phase>0&&caster.phase<1,"Aurien motion "+name);
    if(caster.faces.Values.OfType<Sky.JointBatch>().Any()){
     var tip=Sky.StaffTip(caster);
     Check(tip.y>caster.y+30&&tip.y<caster.y+150,"Aurien focus "+name);
    }
   }
   if(fx==Fx.Poison||fx==Fx.Blade){
    var pawn=t.sky.pawns[t.beat.a];
    var expected=fx==Fx.Blade?Sky.Motion.Strike:name=="PoisonTouch"?Sky.Motion.Venom:Sky.Motion.Throw;
    Check(pawn.clip==expected,"Mort clip "+name);
    if(expected==Sky.Motion.Venom){
     Check(pawn.phase*33>10&&pawn.phase*33<17,"short toss in flight");
     var target=t.sky.pawns[t.beat.b];
     Check(Math.Abs(pawn.x+pawn.throwTarget.x-target.x)<.01&&Math.Abs(pawn.z+pawn.throwTarget.z-target.z)<.01,"short toss aimed at victim");
    }
   }
   t.Click(175,610);
   Check(t.Playing&&t.TestDuel.Window==w,"action during animation");
   if(fx==Fx.Poison){
    Advance(775+t.beat.turnMs-at);at=775+t.beat.turnMs;Save("Mist"+name);
   }
   if(fx==Fx.Silence||fx==Fx.Pull){
    if(fx==Fx.Silence){
     Check(t.links.Select(l=>l.strand).Distinct().Count()==4,"four separate chains");
     int wrapping=t.beat.PhaseMs(.65f);
     int earlier=t.links.Count;
     Advance(wrapping-at);at=wrapping;Save("SilenceWrap");
     Check(t.links.Count>earlier,"chains extend");
    }
    int locked=fx==Fx.Pull?t.beat.PhaseMs(.69f):t.beat.PhaseMs(.94f);
    Advance(locked-at);at=locked;Save(name+"Lock");
    if(fx==Fx.Silence){
     Check(t.links.Count>=32,"full binding");
     foreach(var link in t.links){
      Pt a=link.axis,b=link.side;
      Check(Math.Abs(a.x*b.x+a.y*b.y+a.z*b.z)<.001f&&a.x*a.x+a.y*a.y+a.z*a.z>.0001f,"orthogonal rigid link");
     }
    }
   }
   if(fx==Fx.Transform){
    Advance(t.beat.PhaseMs(.20f)-at);at=t.beat.PhaseMs(.20f);Save(name+"Rising");
    Advance(t.beat.PhaseMs(.30f)-at);at=t.beat.PhaseMs(.30f);Save(name+"Cover");
    Advance(t.beat.PhaseMs(.38f)-at);at=t.beat.PhaseMs(.38f);Save(name+"Unwind");
    Advance(t.beat.PhaseMs(.42f)-at);at=t.beat.PhaseMs(.42f);Save(name+"Fade");
    Advance(t.beat.PhaseMs(.46f)-at);at=t.beat.PhaseMs(.46f);Save(name+"Cinders");
    bool full=t.TestDuel.One.Form==Form.Complete;
    Check(full?t.RoarFlash<0:t.RoarFlash==0,"dark impact frame");
    Advance(70);at+=70;
    Check(full?t.RoarFlash>0:t.RoarFlash==0,"light impact frame");
    Advance(t.beat.PhaseMs(.60f)-at);at=t.beat.PhaseMs(.60f);Save(name+"Roar");
    Check((t.shock>0)==(t.TestDuel.One.Form==Form.Complete),"roar shock");
   }
   if(fx==Fx.Copy){
    Advance(duration/2-at);at=duration/2;Save("CopyPeak");
    var skin=t.magic[27];
    Check(t.Suction>.95f&&skin.Visible&&skin.uv.Count==skin.points.Count&&skin.indices.All(i=>i>=0&&i<skin.points.Count),"spatial absorption");
    Advance(duration*4/5-at);at=duration*4/5;Save("CopyIn");
   }
   int cardIndex=t.beat.b;
   Advance(duration-at-1);
   var pending=t.CardAt(cardIndex);
   if(fx==Fx.Poison)Check(!pending.Poisoned&&t.game.d.Fighters[cardIndex].Poisoned,"poison stays pending");
   if(fx==Fx.Silence)Check(chainSounds==1&&!pending.Frozen&&!pending.Marked,"single chain cue and pending badge");
   if(fx==Fx.Rebirth)Check(!pending.Revived&&pending.ReserveFill>0,"reserve until rebirth ends");
   if(fx==Fx.Transform)Check(pending.Form==Form.Initial,"form badge stays pending");
   Advance(1);
   var published=t.CardAt(cardIndex);
   if(fx==Fx.Copy)Check(t.Suction==0&&!t.magic[27].Visible,"rift removed");
   if(fx==Fx.Silence)Check(published.Marked||published.Frozen,"chain badge after lock");
   if(fx==Fx.Poison)Check(published.Poisoned,"poison badge after shatter");
   if(fx==Fx.Rebirth)Check(published.Revived&&published.ReserveFill==0,"rebirth published");
   if(fx==Fx.Pull)Check(t.shock==0&&!t.PullFocus,"pull focus cleanup");
   if(fx==Fx.Pull)Check(!t.magic[3].Visible&&!t.magic[20].Visible&&!t.magic[21].Visible,"pull cleared");
   if(fx==Fx.Transform)Check(t.shock==0&&t.magic[9].points.Count==0,"morph cleanup");
  }
  void Hold(string name){
   Check(t.Holding&&!t.RoundIntro&&t.draw==null,"hold "+name);
   long time=t.GameClock;
   Advance(1000);Save(name+"End");
   Advance(999);Check(t.Holding&&t.GameClock==time,"hold timer");
   Advance(1);Check(!t.Holding&&t.GameClock==time,"resume");
  }
  t.roster=Enumerable.Repeat(Hero.Ignis,4).ToArray();t.Begin();
  foreach(var f in t.TestDuel.Fighters){f.Place=Location.A;f.Form=Form.Complete;}
  t.SetupPreview();Advance(Table.FirstRoundMs);Advance(Table.OpenMs);
  Resolve(Hand.Rock,Hand.Rock,Hand.Scissors,Hand.Scissors);
  Advance(Table.OpenMs);Resolve(Hand.Rock,Hand.Scissors);Advance(500);Save("FourDragons");
  Check(t.sky.pawns.Count==4&&t.sky.pawns.All(a=>a.faces.Values.All(g=>g.Count<65535)&&a.faces.Values.Sum(g=>g.Count)<451000),"four dragons mesh budget");
  t.cam.mode=0;Advance(1);Advance(480);Save("FourDragonsClose");
  t.Shortcut('A');Paint();
  var target=t.sky.pawns[2];
  int tagX=t.cam.X(target.x)-(int)(41*t.cam.zoom);
  int tagY=t.cam.Y(target.y,target.z)-2*(int)(41*t.cam.zoom)-9+(int)(41*t.cam.zoom)/2;
  t.Click(tagX,tagY);Paint();Check(!t.game.Mine,"crowded dragon label click");
  if(t.sky.pawns[0].faces.Values.Any(batch=>batch is Sky.SmoothGroup))
   Check(t.sky.pawns[0].faces.Values.Sum(batch=>batch.Count)>=240000,"refined adult mesh");
  Console.WriteLine("PASS four Ignis on same island, triangles per dragon "+t.sky.pawns[0].faces.Sum(pair=>pair.Value.Count)/3);
  foreach(int count in new[]{2,4}){
   var sim=new Combat(Enumerable.Repeat(Hero.Mimic,count).ToArray(),88);
   Check(sim.d.Fighters.All(f=>f.HealthFill==1f&&f.ReserveFill==.25f),"Mimic 4 + 1");
   var m=sim.Rules.One;
   Check(m.MaxHP==4,"Mimic max");m.HP=new Health(0,1);
   Check(m.TryRevive()&&m.MaxHP==1,"Mimic revive");sim.Refresh();
   Check(sim.d.Me.HealthFill==.25f&&sim.d.Me.ReserveFill==0,"Mimic revived bars");
  }
  Console.WriteLine("PASS Mimic 1v1 and 2v2 full initial HP, reserve, revival and meters");
  Begin(Hero.Ignis,true,true);t.cam.mode=0;Advance(1);Advance(480);
  Check(Math.Abs(t.cam.zoom-2.95f)<.001,"two on island zoom");Save("PairClose");
  t.cam.mode=-1;Advance(1);Advance(480);Check(t.cam.zoom==1,"restore overview");
  {
   var heroes=new[]{Hero.Mimic,Hero.Ignis,Hero.Aurien,Hero.Mort};
   var sim=new Combat(heroes,119);
   var board=new Sky();
   var m=sim.Rules.One;
   int Geometry(int caster=0){
    sim.Refresh();board.Build(sim,heroes,caster);
    return board.pawns[0].faces.Values.OfType<Sky.SmoothGroup>().Where(q=>q.atlas==Sky.MimicAtlas).Sum(q=>q.Count);
   }
   int original=Geometry();
   if(original>0){
    var beads=board.pawns[0].faces.Values.OfType<Sky.Bubble>().ToArray();
    Check(beads.Length==18,"gel bubbles");
    foreach(var bead in beads){
     float lo=100,hi=-100;
     for(int sample=0;sample<=240;sample++){
      var delta=bead.Offset(sample*.1,0);
      lo=Math.Min(lo,delta.y);hi=Math.Max(hi,delta.y);
      Check(Math.Abs(delta.x)<1&&Math.Abs(delta.y)<3.5,"gel drift bounds");
     }
     Check(hi-lo>.35,"gel drift");
    }
    m.ApplyCopy(sim.Rules.Two,1);Check(Geometry()==original,"reserve only");
    m.ApplyCopy(sim.Rules.Two,2);int single=Geometry();Check(single>original,"dragon jewel");
    m.ApplyCopy(sim.Rules.Fighters[2],2);int dual=Geometry();Check(dual>single,"mage jewel");
    m.Form=Form.Complete;int drake=Geometry();Check(drake>dual,"dragon parts");
    Check(Geometry(1)>drake&&Geometry()==drake,"temporary beard");
    m.ApplyCopy(sim.Rules.Fighters[3],2);Check(Geometry()>drake,"third jewel");
    m.HP=new Health(0,1);Check(m.TryRevive()&&Geometry()<original&&Geometry()>0,"rebirth model");
    Check(!board.pawns[0].faces.Values.OfType<Sky.Bubble>().Any(),"gel cleared on revival");
    Console.WriteLine("PASS 18 floating bubbles, motion bounds and removal on revival");
    Console.WriteLine("PASS Mimic reserve, copied cores, drake, cast and revived mesh");
   }
  }
  Begin(Hero.Mort);Save("MortBattle");
  Begin(Hero.Mimic);Save("MimicInitial");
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
  Check(t.game.d.Me.HealthFill==.5f&&t.game.d.Fighters[2].HealthFill==1f&&t.game.d.Fighters[2].ReserveFill==.25f,"four-unit meters");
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
  t.Begin();Advance(Table.FirstRoundMs);Advance(Table.OpenMs);
  Resolve(Hand.Rock,Hand.Scissors);
  Save("DuelArena");
  t.PlaySound+=SpellCue;
  Act(Move.Transform);
  for(int i=0;i<2;i++){Advance(Table.OpenMs);Resolve(Hand.Rock,Hand.Scissors);}
  Expect(Fx.Transform,600,"DuelTransform");
  Hold("DuelTransform");
  Check(t.RoundIntro&&t.TestDuel.Round==2&&t.draw==null,"duel transition");
  Advance(Table.RoundMs/2);Save("DuelRound");Advance(Table.RoundMs/2);Advance(Table.OpenMs);
  Check(t.Choosing&&t.TestDuel.Deadline-t.GameClock==15000,"duel decision");
  t.Shortcut('\r');Check(t.Choosing&&t.hand==0,"enter without selection");
  t.Shortcut('Q');Paint();Check(t.hand==Hand.Scissors&&t.Choosing,"select scissors");
  t.PointAt(1240,30);Paint();t.Shortcut('W');t.Shortcut('\r');
  Check(t.hand==Hand.Scissors&&t.Choosing,"settings block vote");t.PointAt(500,400);Paint();
  t.Click(300,30);Paint();t.Shortcut('E');t.Shortcut('\r');
  Check(t.hand==Hand.Scissors&&t.Choosing,"peek block vote");t.CancelAction();Paint();
  t.Shortcut('W');Paint();Check(t.hand==Hand.Rock&&t.Choosing,"change rock");Save("DrawChoice");
  t.Shortcut('E');Paint();Check(t.hand==Hand.Paper&&t.Choosing,"change paper");
  t.Shortcut('\r');Paint();Check(!t.Choosing,"lock key");
  t.Shortcut('Q');t.Shortcut('\r');Check(t.hand==Hand.Paper,"locked remains paper");
  Console.WriteLine("PASS draw keyboard change, settings, peek, explicit confirmation and lock");
  Console.WriteLine("PASS duel transform -> 2000ms hold -> 2100ms round -> 750ms opening -> 15000ms choice");
  if(Sky.IgnisAnimated){
   foreach(var form in new[]{Form.Weak,Form.Normal}){
    Begin(Hero.Ignis);t.TestDuel.One.Form=form;t.SetupPreview();Act(Move.Attack,3);
    Advance(421);Check(t.sky.pawns[0].clip==Sky.Motion.Strike,"Ignis form attack");
    Save(form==Form.Weak?"Egg":"Normal");Advance(419);
   }
   Console.WriteLine("PASS Ignis weak and normal attack clips");
  }
  for(int wins=0;wins<2;wins++){
   Begin(Hero.Ignis);Act(Move.Transform,3);
   for(int i=0;i<2;i++){
    Advance(Table.OpenMs);var other=i<wins?Hand.Scissors:Hand.Paper;Resolve(Hand.Rock,0,other,other);
   }
   string form=wins==0?"Weak":"Normal";
   Expect(Fx.Transform,400,form);Hold(form);
  }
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
  Begin(Hero.Mort);Act(Move.Poison,4);
  Expect(Fx.Poison,450,"PoisonTouch");Hold("PoisonTouch");
  Begin(Hero.Mort,false,true);
  Preview(Move.Travel,0,"PlanMove","移动");
  Preview(Move.Poison,4,"PlanNear","直接中毒");
  t.records=true;Paint();Preview(Move.Poison,3,"PlanPoison","异地判定",true);t.records=false;Advance(Table.OpenMs);Resolve(Hand.Rock,0,Hand.Scissors);
  Expect(Fx.Poison,410,"Poison");Hold("Poison");
  foreach(var hero in new[]{Hero.Ignis,Hero.Aurien,Hero.Mimic}){
   Begin(hero);
   if(hero==Hero.Mimic)Preview(Move.Copy,2,"PlanCopy","队友");
   if(hero==Hero.Ignis)Preview(Move.Transform,0,"PlanTransform","两名敌人");
   Act(hero==Hero.Ignis?Move.Transform:hero==Hero.Aurien?Move.Silence:Move.Copy,3);
   for(int i=0;i<2;i++){Advance(Table.OpenMs);Resolve(Hand.Rock,0,Hand.Scissors,Hand.Scissors);}
   var fx=hero==Hero.Ignis?Fx.Transform:hero==Hero.Aurien?Fx.Silence:Fx.Copy;
   int rev=t.sky.revision;
   Expect(fx,570,fx.ToString());
   if(hero==Hero.Ignis)Check(t.sky.revision>rev&&t.TestDuel.One.Form==Form.Complete,"new model visible");
   Hold(fx.ToString());
   var d=t.TestDuel;
   Check(d.Act(d.Window,2,Move.End,t.GameClock),"end second action");Paint();
   Check(t.RoundIntro&&d.Round==2&&t.draw==null,"second intro");
   Advance(Table.RoundMs/2);Save("RoundTwo");Advance(Table.RoundMs/2);
   Check(t.draw!=null&&!t.RoundIntro&&d.Deadline-t.GameClock==15000,"round timer");
  }
  foreach(var hero in new[]{Hero.Ignis,Hero.Aurien,Hero.Mimic,Hero.Mort}){
   Begin(hero);Act(Move.Attack,3);
   var fx=new[]{Fx.Claw,Fx.Bolt,Fx.Bounce,Fx.Blade}[(int)hero];
   Expect(fx,565,fx.ToString());Check(!t.Playing,"ordinary attack pacing");
  }
  Begin(Hero.Mimic,false,true,Hero.Mort);
  var distant=t.TestDuel;
  distant.One.Place=Location.C;
  distant.Two.Place=Location.A;
  distant.Fighters[3].Place=Location.D;
  t.SetupPreview();
  Act(Move.Copy,3);
  for(int i=0;i<2;i++){Advance(Table.OpenMs);Resolve(Hand.Rock,0,Hand.Scissors);}
  Check(t.beat.kind==Fx.Copy,"remote copy");
  Advance(680);Save("RiftOpen");Advance(740);Save("RiftPeak");
  Check(t.Suction>.95f&&Math.Abs(t.RiftSink.x-t.RiftSource.x)>500,"remote contraction");
  Advance(640);Save("RiftClose");Advance(640);
  Check(t.Suction==0&&t.Holding,"remote release");
  Hold("Rift");
  t.PlaySound-=SpellCue;t.PlaySound-=HearChain;
  Begin(Hero.Mimic,true);
  Act(Move.Attack,3);
  Advance(t.beat.PhaseMs(.49f));
  Check(t.beat.kind==Fx.Breath,"copied breath");
  Save("GelBreath");
  Check(!t.CardAt(2).Revived&&t.CardAt(3).HealthFill==1,"later targets hidden");
  Advance(t.beat.time-t.beat.PhaseMs(.49f));
  Check(t.beat.kind==Fx.Rebirth&&!t.CardAt(2).Revived,"pending revive");
  Advance(t.beat.time);
  Check(t.CardAt(2).Revived&&t.CardAt(3).HealthFill==1,"publish only resolved target");
  Advance(t.beat.time);
  Check(t.CardAt(3).HealthFill<1,"second hit published");
  Console.WriteLine("PASS chain cue, delayed cards, shared Mimic breath and sequenced targets");
  Begin(Hero.Mort);t.TestDuel.One.PoisonSource=3;t.TestDuel.One.PoisonRound=0;t.TestDuel.One.HP=new Health(1,1);Paint();
  Preview(Move.Detox,0,"PlanDetox","阵亡");
  t.CheckAction(t.game.Options().First(v=>v.move==Move.Detox),false);
  Advance(400);Check(t.CheckHint()!=null&&t.TestDuel.Deadline-t.GameClock==14600,"hover countdown");
  t.PointAt(-1,-1);
  if(Sky.GelAnimated){
   Begin(Hero.Mimic);
   t.CheckAction(t.game.Options().First(v=>v.move==Move.Travel));Paint();
   Advance(295);Check(t.sky.pawns[0].clip==Sky.Motion.Hop,"Mimic hop");Save("Hop");
   Begin(Hero.Ignis);
   var secondLife=t.TestDuel.Fighters[2];secondLife.HP=new Health(0,1);
   Check(secondLife.TryRevive(),"reserve");t.SetupPreview();Act(Move.Attack,3);
   Advance(550+t.beat.turnMs);Check(t.sky.pawns[2].clip==Sky.Motion.Hit,"Mimic hit");Save("GelHit");
   Advance(290);Advance(880);Check(t.sky.pawns[2].clip==Sky.Motion.Melt,"Mimic death");Save("Melt");
   Advance(719);Check(!t.CardAt(2).HP.Empty,"no early death badge");
   Advance(1);Check(t.sky.pawns[2]==null&&t.CardAt(2).HP.Empty,"Mimic removed");
   Console.WriteLine("PASS Mimic travel, strike, absorb, hit, rebirth and death");
  }
  Begin(Hero.Ignis,true,true);
  Act(Move.Attack,3);Advance(Table.OpenMs);Resolve(Hand.Scissors,0,Hand.Rock);
  Check(t.beat!=null&&t.beat.kind==Fx.Breath&&t.beat.failed,"miss before second breath");
  Advance(625+t.beat.turnMs);Check(t.sky.pawns[2].clip==Sky.Motion.Idle,"no hit on miss");Save("Miss");
  Advance(315);Check(t.beat!=null&&!t.beat.failed&&t.beat.b==3,"second breath target");
  Advance(740+t.beat.turnMs);Check(t.sky.pawns[3].clip==Sky.Motion.Hit,"second breath hit");Save("Follow");
  Advance(430);
  Console.WriteLine("PASS missed breath -> second target reaction");
  // Exercise the actual action flow including duplicate pairHeroes, not just isolated poses.
  var pairHeroes=new[]{Hero.Ignis,Hero.Aurien,Hero.Mimic,Hero.Mort};
  foreach(var attacker in pairHeroes)foreach(var defender in pairHeroes){
   Begin(attacker,opponent:defender);
   t.cam.mode=0;Advance(1);Advance(480);
   int strikes=0;
   void CountStrike(string cue){if(cue==(attacker==Hero.Mort?"BladeHit":attacker==Hero.Mimic?"GelHit":"Strike"))strikes++;}
   t.PlaySound+=CountStrike;
   Act(Move.Attack,3);
   var source=t.sky.pawns[0];var defendingPawn=t.sky.pawns[2];
   float x=defendingPawn.x,z=defendingPawn.z;
   int duration=t.beat.time,contact=t.beat.PhaseMs(Beat.Contact);
   var id="Pair"+(int)attacker+(int)defender;
   int turn=t.beat.turnMs;
   if(turn>0){
    Advance(turn/2);Check(strikes==0&&source.clip==Sky.Motion.Idle,id+" turn before attack");
    Advance(turn-turn/2);
   }
   var front=source.Rotate(new Pt((float)Math.Sin(source.bindYaw),(float)(Math.Cos(source.bindYaw)*Math.Sin(source.tilt)),(float)(Math.Cos(source.bindYaw)*Math.Cos(source.tilt))));
   Check(Math.Abs(front.x*(z-source.z)-front.z*(x-source.x))<.05&&front.x*(x-source.x)+front.z*(z-source.z)>0,id+" faces opponent");
   Save("Aim"+id);
   Advance(341);Save("Wind"+id);Advance(contact-turn-342);
   Check(defendingPawn.clip==Sky.Motion.Idle&&strikes==0,id+" early reaction");
   Advance(1);
   Check(defendingPawn.clip==Sky.Motion.Hit&&strikes==1,id+" impact");
   Check(source.clip==Sky.Motion.Strike,id+" attack");
   Advance(96);
   foreach(var unit in t.sky.pawns){
    var ring=unit.marker;
    Check(ring!=null&&ring.x==unit.x&&ring.z==unit.z&&ring.y==4.6f&&ring.faces.Values.Single().Count==6,"flat marker follows actor");
   }
   Check(t.cam.target==0&&t.cam.zoom>2.8f,id+" keep close view");
   Check(defendingPawn.phase>0&&defendingPawn.phase<1&&defendingPawn.sx==1&&defendingPawn.sy==1&&defendingPawn.sz==1,id+" hit pose");
   Check(Math.Abs(defendingPawn.x-x)+Math.Abs(defendingPawn.z-z)>1,id+" recoil");
   Save(id);
   Advance(duration-contact-96);
   Check(strikes==1&&!t.Playing&&defendingPawn.clip==Sky.Motion.Idle&&Math.Abs(defendingPawn.x-x)+Math.Abs(defendingPawn.z-z)<.01f,id+" recovery");
   t.PlaySound-=CountStrike;
  }
  Console.WriteLine("PASS 16 attacker/defender pairs: contact, audio, recoil, pose and recovery");
  foreach(var victim in pairHeroes)
  foreach(var form in victim==Hero.Ignis?new[]{Form.Initial,Form.Weak,Form.Normal,Form.Complete}:new[]{Form.Initial}){
   Begin(Hero.Aurien,opponent:victim);
   Check(t.sky.fallen.All(p=>p==null),"no fallen on restart");
   var d=t.TestDuel;
   var doomed=d.Fighters[2];doomed.Form=form;doomed.HP=new Health(1,1);
   if(victim==Hero.Mimic){doomed.HP=new Health(0,1);Check(doomed.TryRevive(),"reserve before final hit");}
   t.SetupPreview();
   t.cam.mode=0;Advance(1);Advance(480);
   Act(Move.Attack,3);Advance(t.beat.time);
   Check(t.beat.kind==Fx.Death&&t.sky.pawns[2]!=null,"death follows lethal hit");
   var fallen=t.sky.pawns[2];var marker=fallen.marker;
   if(victim==Hero.Mort&&capture!=null){
    for(int i=0;i<17;i++){Save("Limp"+i);Advance(60);}
   }else Advance(1020);
   Check(fallen.sx>.5f&&fallen.ringScale<.1f,"fall without vanishing");
   if(victim==Hero.Mort&&capture!=null){
    for(int i=17;i<26;i++){Save("Limp"+i);Advance(60);}
    Advance(40);
   }else Advance(580);
   Check(t.sky.fallen[2]==fallen&&t.sky.parts.Contains(fallen)&&t.sky.pawns[2]==null,"preserve body only");
   Check(fallen.marker==null&&!t.sky.parts.Contains(marker),"remove ring");
   if(victim!=Hero.Mimic){
    var rag=fallen.ragdoll;
    Check(fallen.collapse==1&&rag!=null&&rag.Steps==192&&rag.Contacts>0&&rag.MaxSwing>.02f,"simulated skeleton retained");
    Console.WriteLine($"Ragdoll {victim} {form} contacts {rag.Contacts} swing {rag.MaxSwing}");
   }
   float x=fallen.x,z=fallen.z;
   Save("Fallen"+victim+(form==Form.Initial?"":form.ToString()));
   Check(d.Act(d.Window,2,Move.End,t.GameClock),"end for next round");Paint();
   Check(t.sky.parts.Contains(fallen)&&fallen.x==x&&fallen.z==z,"retain fallen pose across rounds");
  }
  Begin(Hero.Aurien);
  var favorDuel=t.TestDuel;
  Act(Move.End);
  favorDuel.One.Fortune=5;
  Check(favorDuel.Act(favorDuel.Window,2,Move.End,t.GameClock),"force favor");
  Paint();Check(t.RoundIntro,"round banner before favor");
  Advance(Table.RoundMs);
  Check(t.FavorIntro&&t.draw==null,"guaranteed seat before roll");
  long frozenClock=t.GameClock;
  Advance(735);Save("FavorGather");Advance(530);Save("FavorStar");
  Advance(Table.FavorMs-1266);
  Check(t.FavorIntro&&t.GameClock==frozenClock,"favor pauses timer");
  Advance(1);Check(!t.FavorIntro&&t.draw!=null&&t.TestDuel.Deadline-t.GameClock==15000,"full clock after favor");
  Console.WriteLine("PASS fallen bodies, ring removal, reset and pre-roll favor clock");
  Console.WriteLine("PASS hover, queue, travel, poison range, detox warning, ally copy and click-through");
  Console.WriteLine("PASS four attacks, transform, silence, pull, copy, ranged poison, breath-revive-breath, full next timer");
 }
}
