using System;
using System.Linq;
using System.Collections.Generic;
using FateInHand.Core;

namespace FateInHand.Play {
 public enum Fx { Claw, Bolt, Bounce, Blade, Breath, Transform, Silence, Pull, Copy, Rebirth, Poison, Cleanse, Collapse, Travel, Death, Miss }
 public sealed class Beat {
  public Fx kind;
  public int a,b,time;
  public bool failed;
  public Beat(Fx k,int from,int to,int ms,bool miss=false){kind=k;a=from-1;b=to-1;time=ms;failed=miss;}
  public string Label=>new[]{"烈焰爪击","星辉魔弹","弹跳撞击","利刃斩击","龙息","变身","沉默","牵引","复制","复生","下毒","排毒","毒发","移动","阵亡","判定失败"}[(int)kind];
 }
 public partial class Table {
  readonly Queue<Beat> sequence=new Queue<Beat>();
  public Beat beat{get;private set;}
  public const int RoundMs=1500,HoldMs=2000;
  public bool RoundIntro{get;private set;}
  public bool Holding{get;private set;}
  int announced;
  Beat skillResult;
  public bool Playing=>beat!=null||RoundIntro;
  void ResetPresentation(){
   ResetResults();RoundIntro=Holding=false;announced=0;skillResult=null;beat=null;
  }
  bool StartRound(){
   if(game.Done||announced==game.d.Round)return false;
   announced=game.d.Round;since=now;RoundIntro=true;
   hits.Clear();hand=0;peek=false;
   Place();moved=now-1000;Animate();
   return true;
  }
  void PaintRound(){
   PassiveHud("准备行动　·　演出期间暂停计时");
   float t=(now-since)/(float)RoundMs;
   float offset=t<.2f?-Unit(1-5*t):Unit(5*t-4);
   int x=430+(int)(860*offset*offset*offset);
   Frame(x,311,420,98,0xA68B58,dark,2);
   g.Box(x+15,359,64,2,0xA68B58);g.Box(x+341,359,64,2,0xA68B58);
   g.Label(x+78,311,264,98,"第 "+announced+" 回合",38,gold);
  }
  long since;
  int analyzed;
  bool finalAnalyzed;
  float progress;
  readonly int[] poison=new int[4];
  readonly Location[] places=new Location[4];
  readonly bool[] pulled=new bool[4],gone=new bool[4];
  readonly float[] health=new float[4],before=new float[4];
  readonly bool[] critical=new bool[4];
  int previousActor;
  readonly List<int> restored=new List<int>();
  readonly HashSet<int> struck=new HashSet<int>();
  static float Fraction(PlayerInfo f)=>f.HealthFill;
  void Attach(){
   tickWindow=-1;warned=false;
   sequence.Clear();restored.Clear();struck.Clear();ResetPresentation();analyzed=-1;finalAnalyzed=false;
   Array.Clear(gone,0,4);
   game.Occurred+=e=>{
    if(e.Kind=="revive"){
     int id=e.Target;
     if(struck.Contains(id))sequence.Enqueue(new Beat(Fx.Rebirth,id,id,2000));
     else restored.Add(id);
     return;
    }
    if(e.Kind!="hit")return;
    int fromSeat=e.Source,toSeat=e.Target;
    landed[fromSeat-1]++;
    PlayerInfo a=game.d.Fighters[fromSeat-1],b=game.d.Fighters[toSeat-1];
    Fx k=a.Form==Form.Complete?Fx.Breath:a.Form==Form.Weak?Fx.Bounce:
      a.Place!=b.Place?Fx.Bolt:new[]{Fx.Claw,Fx.Bolt,Fx.Bounce,Fx.Blade}[(int)a.Hero];
    sequence.Enqueue(new Beat(k,fromSeat,toSeat,k==Fx.Breath?1170:840));
    struck.Add(toSeat);
    if(e.Fatal)sequence.Enqueue(new Beat(Fx.Death,toSeat,toSeat,1600));
   };
  }
  void SaveState(){
   previousActor=game.d.Actor;
   foreach(var f in game.d.Fighters){
    int i=f.Seat-1;
    places[i]=f.Place;poison[i]=f.PoisonSource;pulled[i]=f.PullUsed;
    health[i]=Fraction(f);critical[i]=f.HP.Critical;
   }
  }
  void SkillEffect(DrawSnapshot p){
   if(p.Source==0)return;
   int a=p.Source,b=p.Seats.First(id=>id!=a);
   Hand first=p.Hands[a],second=p.Hands[b];
   if(first==second&&first!=Hand.Timeout)return;
   bool win=first!=Hand.Timeout&&(second==Hand.Timeout||Contest.Beats(first,second));
   int wins=p.Wins+(win?1:0);
   if(p.Kind==SkillKind.Breath&&!win){
    var rest=sequence.ToArray();sequence.Clear();
    sequence.Enqueue(new Beat(Fx.Breath,a,b,940,true));
    foreach(var item in rest)sequence.Enqueue(item);
    return;
   }
   if(p.Index+1!=p.Total)return;
   switch(p.Kind){
    case SkillKind.Transform:sequence.Enqueue(new Beat(Fx.Transform,a,a,1320));break;
    case SkillKind.Silence:sequence.Enqueue(new Beat(Fx.Silence,a,wins==0?a:b,1190));break;
    case SkillKind.Copy:sequence.Enqueue(new Beat(Fx.Copy,b,a,1310,wins==0));break;
    case SkillKind.Poison:if(!win)sequence.Enqueue(new Beat(Fx.Poison,a,b,900,true));break;
   }
  }
  bool Schedule(){
   var d=game.d;
   if(Playing)return true;
   if(analyzed==d.Window&&(!game.Done||finalAnalyzed))return false;
   bool first=analyzed<0;
   analyzed=d.Window;finalAnalyzed=game.Done;
   if(first){SaveState();return false;}
   var pull=d.Fighters.FirstOrDefault(f=>f.PullUsed&&!pulled[f.Seat-1]);
   if(pull!=null)sequence.Enqueue(new Beat(Fx.Pull,pull.Seat,pull.Seat,1180));
   else if(previousActor>0&&places[previousActor-1]!=d.Fighters[previousActor-1].Place)
    sequence.Enqueue(new Beat(Fx.Travel,previousActor,previousActor,620));
   foreach(var f in d.Fighters){
    int id=f.Seat,i=id-1;
    if(poison[i]==0&&f.Poisoned)sequence.Enqueue(new Beat(Fx.Poison,f.PoisonSource,id,1080));
    if(poison[i]!=0&&!f.Poisoned&&!struck.Contains(id)){
     sequence.Enqueue(new Beat(f.HP.Empty||restored.Contains(id)?Fx.Collapse:Fx.Cleanse,id,id,950));
     if(f.HP.Empty)sequence.Enqueue(new Beat(Fx.Death,id,id,1600));
    }
   }
   foreach(int id in restored)sequence.Enqueue(new Beat(Fx.Rebirth,id,id,2000));
   restored.Clear();struck.Clear();
   if(sequence.Count==0){SaveState();return false;}
   NextBeat();return true;
  }
  void NextBeat(){
   hits.Clear();since=now;progress=0;
   beat=sequence.Dequeue();StartBeatAudio();
   switch(beat.kind){
    case Fx.Transform:case Fx.Silence:case Fx.Copy:case Fx.Pull:
    case Fx.Poison:case Fx.Cleanse:case Fx.Rebirth:
     skillResult=beat;break;
   }
   if(beat.kind==Fx.Pull||beat.kind==Fx.Travel)Place();
   Array.Copy(health,before,4);
   Pose(0);
  }
  void AdvanceAnimation(){
   if(RoundIntro){
    if(now-since>=RoundMs){RoundIntro=false;hits.Clear();OpenDecision();}
    return;
   }
   if(Holding){
    if(now-since>=HoldMs)FinishSequence();
    return;
   }
   progress=Math.Min(1,(now-since)/(float)beat.time);
   Pose(progress);BeatAudio();
   if(progress<1)return;
   int b=beat.b;
   if(beat.kind==Fx.Death)gone[b]=true;
   health[b]=sequence.Count>0&&sequence.Peek().kind==Fx.Rebirth&&sequence.Peek().b==b?0:Fraction(game.d.Fighters[b]);critical[b]=game.d.Fighters[b].HP.Critical;
   ResetPose();
   if(sequence.Count>0){NextBeat();return;}
   // Publish the final models before the next decision can cover them.
   Place();moved=now-1000;Animate();SaveState();
   if(skillResult!=null){
    Holding=true;beat=skillResult;since=now;hits.Clear();
    Array.Copy(health,before,4);
    return;
   }
   FinishSequence();
  }
  void FinishSequence(){
   Holding=false;beat=skillResult=null;hits.Clear();OpenDecision();
  }
  void PaintBeat(){
   if(RoundIntro){PaintRound();return;}
   var d=game.d;
   int a=beat.a,b=beat.b;
   string title=beat.Label;
   if(beat.kind==Fx.Bounce&&roster[a]==Hero.Ignis)title="蛋壳撞击";
   if(beat.kind==Fx.Transform)title+=" · "+new[]{"初始","弱化","普通","完全"}[(int)d.Fighters[a].Form]+"形态";
   if(beat.failed)title+=" · 判定失败";
   PassiveHud("战斗演出　·　"+title);
   string pair="P"+(a+1)+" "+Names[(int)roster[a]];
   if(a!=b)pair+="    →    P"+(b+1)+" "+Names[(int)roster[b]];
   Frame(299,462,530,39,brass,inkBlack);
   g.Label(305,463,518,34,pair+"    ·    暂停计时",17,pale);
   g.Box(320,497,(int)(488*(Holding?Unit(1-(now-since)/(float)HoldMs):progress)),2,gold);
  }
 }
}
