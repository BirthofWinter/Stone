using System;
using System.Linq;
using System.Collections.Generic;
using FateInHand.Core;

namespace FateInHand.Play {
 public enum Fx { Claw, Bolt, Bounce, Blade, Breath, Transform, Silence, Pull, Copy, Rebirth, Poison, Cleanse, Collapse, Travel, Death, Miss }
 public sealed class Beat {
  // Shared normalized contact time for the animation, particles, HUD and audio.
  public const float Contact=.53f;
  public bool Attack=>kind==Fx.Claw||kind==Fx.Bolt||kind==Fx.Bounce||kind==Fx.Blade||kind==Fx.Breath;
  public Fx kind;
  public int a,b,time,turnMs;
  internal int impactSeat=-1;
  public bool failed;
  // Keep ignition and the model swap in sync with the original fire recording.
  readonly int roarExtra;
  int VortexExtra=>kind==Fx.Transform?2100:0;
  const float VortexEnd=.46f;
  public Beat(Fx k,int from,int to,int ms,bool miss=false,int sustain=0){kind=k;a=from-1;b=to-1;roarExtra=sustain;time=ms+VortexExtra+roarExtra;failed=miss;}
  public float Phase(long elapsed){
   if(elapsed>=time)return 1;
   if(kind!=Fx.Transform)return Math.Max(0,elapsed-turnMs)/(float)(time-turnMs);
   int original=time-VortexExtra-roarExtra;
   float split=original*VortexEnd+VortexExtra;
   // Blend angular speed across the end of the vortex without shifting the roar cue.
   float d=elapsed-split,slow=VortexEnd/split,fast=(1-VortexEnd)/(time-split);
   const float blend=240;
   if(Math.Abs(d)>=blend)return VortexEnd+d*(d<0?slow:fast);
   float slope=d<0?slow:fast;
   float ramp=1-Math.Abs(d)/blend;
   return VortexEnd+d*(slope+((slow+fast)*.5f-slope)*ramp*ramp);
  }
  public int PhaseMs(float t){
   int low=0,high=time;
   while(low<high){
    int middle=(low+high)/2;
    if(Phase(middle)<t)low=middle+1;else high=middle;
   }
   return low;
  }
  public string Label=>new[]{"烈焰爪击","星辉魔弹","弹跳撞击","利刃斩击","龙息","变身","沉默","牵引","复制","复生","下毒","排毒","毒发","移动","阵亡","判定失败"}[(int)kind];
 }
 public partial class Table {
  readonly Queue<Beat> sequence=new Queue<Beat>();
  public Beat beat{get;private set;}
  public const int RoundMs=2100,HoldMs=2000;
  public bool RoundIntro{get;private set;}
  public bool Holding{get;private set;}
  int announced;
  Beat skillResult;
  public bool Playing=>beat!=null||RoundIntro||FavorIntro;
  public const int FavorMs=2600;
  public bool FavorIntro{get;private set;}
  int favorShown,favorSeats;
  string favorTitle;
  bool StartFavor(){
   if(game.Done)return false;
   var d=game.d;
   favorSeats=0;
   foreach(var f in d.Fighters){
    int bit=1<<(f.Seat-1);
    // A seat reserved at round start is guaranteed even before the order roll.
    // Tied candidates must actually qualify before they receive the spotlight.
    bool locked=f.Fortune==Duel.StandardFavor&&d.DrawState.Qualified.Contains(f.Seat);
    if(!f.HP.Empty&&!f.Frozen&&(f.Favored||locked)&&(favorShown&bit)==0)favorSeats|=bit;
   }
   if(favorSeats==0)return false;
   favorShown|=favorSeats;FavorIntro=true;since=now;hits.Clear();
   favorTitle="命 运 眷 顾    ✦    "+string.Join("   ",d.Fighters.Where(f=>(favorSeats&(1<<(f.Seat-1)))!=0).Select(f=>"P"+f.Seat+" "+Names[(int)f.Hero]));
   Emit("Chime");return true;
  }
  void PaintFavor(){
   PassiveHud(favorTitle);
   float t=Unit((now-since)/(float)FavorMs);
   for(int i=0;i<sky.pawns.Count;i++){
    if((favorSeats&(1<<i))==0)continue;
    var pawn=sky.pawns[i];if(pawn==null)continue;
    float x=cam.X(pawn.x),ground=cam.Y(6,pawn.z),top=Math.Max(87,ground-124);
    float gather=Ease((t-.13f)/.36f),drop=Ease((t-.48f)/.21f);
    float y=top+(ground-33-top)*drop,life=Window(t,0,.14f,.78f,1);
    void Light(LightShape shape,int color,float px,float py,float w,float h,float power,float turn=0){
     if(power>.001f&&w>0&&h>0)g.Light(shape,color,px,py,w,h,Unit(power),turn);
    }
    for(int j=0;j<5;j++){
     float u=Ease((t-.024f*j)/.37f),r=(1-u)*53;
     double a=tau*j/5-Math.PI*.5+u*2.68;
     float px=x+Cos(a)*r,py=top+Sin(a)*r*.48f;
     float star=Window(t,.024f*j,.14f+.024f*j,.38f,.5f);
     Light(LightShape.Glow,1,px,py,34,34,star*.82f);
     Light(LightShape.Star,5,px,py,17,22,star,45);
     if(star>.5f)Gem((int)px,(int)py,gold);
    }
    float focus=life*gather;
    Light(LightShape.Glow,1,x,y,124,124,focus*.9f);
    Light(LightShape.Star,1,x,y,86,105,focus,t*90);
    Light(LightShape.Star,5,x,y,42,64,focus);
    float pulse=Ease((t-.58f)/.42f);
    Light(LightShape.Ring,1,x,ground,48+144*pulse,25+68*pulse,Sin(pulse*Math.PI));
    for(int j=0;j<18;j++){
     float u=Unit((t-.52f-.012f*j)/.27f);
     Light(LightShape.Pearl,j%3==0?5:1,x+Cos(2.4*j)*(16+45*u),ground-u*(44+j%5*14),4,11,Sin(u*Math.PI)*life);
    }
   }
  }
  void ResetPresentation(){
   ResetResults();arriving=arrivalCue=false;favorShown=favorSeats=0;FavorIntro=RoundIntro=Holding=false;announced=0;skillResult=null;beat=null;
  }
  bool StartRound(){
   if(game.Done||announced==game.d.Round)return false;
   arriving=announced==0&&game.d.Round==1;
   announced=game.d.Round;favorShown=0;since=now;RoundIntro=true;
   hits.Clear();hand=0;peek=false;
   Place();moved=now-1000;Animate();
   if(arriving)ArrivalPose();
   return true;
  }
  void PaintRound(){
   if(arriving){PaintArrival();return;}
   PassiveHud("准备行动　·　演出期间暂停计时");
   float t=(now-since)/(float)RoundMs;
   float offset=t<.5f?Ease(t/.29f)-1:Ease((t-.71f)/.29f);
   int x=430+(int)(860*offset);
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
  // The host publishes a fresh PlayerInfo for each snapshot. Retain the last
  // presented values while the next snapshot's effects are playing.
  readonly PlayerInfo[] presented=new PlayerInfo[4];
  int presentedLog,presentedRound;
  bool Performing=>beat!=null&&!Holding;
  PlayerInfo VisibleFighter(int seatIndex){
   if(Showing&&(!Revealed||draw.Source!=0||sequence.Count>0))return draw.BeforeRoll[seatIndex];
   if(Performing&&presented[seatIndex]!=null)return presented[seatIndex];
   return game.d.Fighters[seatIndex];
  }
  PlayerInfo VisibleMe=>VisibleFighter(game.Seat-1);
  int previousActor;
  readonly List<int> restored=new List<int>();
  readonly HashSet<int> struck=new HashSet<int>();

  void Attach(){
   tickWindow=-1;warned=false;
   sequence.Clear();restored.Clear();struck.Clear();ResetPresentation();analyzed=-1;finalAnalyzed=false;
   Array.Clear(gone,0,4);sky.NewMatch();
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
    if(e.Fatal)sequence.Enqueue(new Beat(Fx.Death,toSeat,toSeat,1600){impactSeat=fromSeat-1});
   };
  }
  void SaveState(){
   presentedRound=game.d.Round;presentedLog=game.log.Count;
   previousActor=game.d.Actor;
   foreach(var f in game.d.Fighters){
    int i=f.Seat-1;
    places[i]=f.Place;poison[i]=f.PoisonSource;pulled[i]=f.PullUsed;
    presented[i]=f;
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
    case SkillKind.Transform:
     var form=game.d.Fighters[a-1].Form;
     sequence.Enqueue(new Beat(Fx.Transform,a,a,form==Form.Complete?4350:form==Form.Normal?3650:3050,sustain:form==Form.Complete?1650:0));break;
    case SkillKind.Silence:sequence.Enqueue(new Beat(Fx.Silence,a,wins==0?a:b,3450));break;
    case SkillKind.Copy:sequence.Enqueue(new Beat(Fx.Copy,b,a,2700,wins==0));break;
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
   if(pull!=null)sequence.Enqueue(new Beat(Fx.Pull,pull.Seat,pull.Seat,3200));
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
  bool swapped,voiced;
  bool turnSound,keepFacing;
  float startYaw,targetYaw;
  static float ShortArc(float a)=>(float)Math.Atan2(Math.Sin(a),Math.Cos(a));
  bool Aimed=>beat.a!=beat.b&&sky.pawns[beat.a]!=null&&sky.pawns[beat.b]!=null&&(beat.Attack||beat.kind==Fx.Poison||beat.kind==Fx.Silence);
  void Aim(){
   turnSound=false;
   if(!Aimed)return;
   var actor=sky.pawns[beat.a];
   var src=to[beat.a];var dst=to[beat.b];
   float dx=dst.x-src.x,dz=dst.z-src.z;
   startYaw=actor.yaw;
   float goal=dx*dx+dz*dz<.001f?startYaw:(float)Math.Atan2(dx*Cos(actor.tilt),dz)-actor.bindYaw;
   float delta=ShortArc(goal-startYaw);
   targetYaw=startYaw+delta;
   keepFacing=sequence.Any(other=>other.Attack&&other.a==beat.a);
   beat.turnMs=Math.Abs(delta)<.01f?0:120+(int)(Math.Abs(delta)*83);
   beat.time+=beat.turnMs;
  }
  void PoseAimed(long elapsed){
   if(Aimed){
    var actor=sky.pawns[beat.a];
    if(elapsed<beat.turnMs){
     ResetPose();
     actor.yaw=startYaw+(targetYaw-startYaw)*Ease(elapsed/(float)beat.turnMs);
     return;
    }
    actor.yaw=keepFacing?targetYaw:ShortArc(targetYaw)*(1-Ease((progress-.79f)/.21f));
   }
   if(!turnSound){StartBeatAudio();turnSound=true;}
   Pose(progress);
  }
  void NextBeat(){
   swapped=voiced=false;
   hits.Clear();since=now;progress=0;
   beat=sequence.Dequeue();
   switch(beat.kind){
    case Fx.Transform:case Fx.Silence:case Fx.Copy:case Fx.Pull:
    case Fx.Poison:case Fx.Cleanse:case Fx.Rebirth:
     skillResult=beat;break;
   }
   if(beat.kind==Fx.Pull||beat.kind==Fx.Travel)Place();
   if(beat.kind==Fx.Silence&&roster[beat.a]==Hero.Mimic)Place(beat.a+1);
   Aim();PoseAimed(0);
  }
  void AdvanceAnimation(){
   if(FavorIntro){
    if(now-since>=FavorMs){FavorIntro=false;hits.Clear();OpenDecision();}
    return;
   }
   if(RoundIntro){
    if(arriving){
     ArrivalPose();
     if(now-since<ArrivalMs)return;
     arriving=false;since+=ArrivalMs;
    }
    if(now-since>=RoundMs){RoundIntro=false;hits.Clear();OpenDecision();}
    return;
   }
   if(Holding){
    if(now-since>=HoldMs)FinishSequence();
    return;
   }
   progress=beat.Phase(now-since);
   if(beat.kind==Fx.Transform){
    if(!swapped&&progress>=.31f){
     swapped=true;Place();moved=now-1000;
    }
    var form=game.d.Fighters[beat.a].Form;
    if(!voiced&&progress>=(form==Form.Complete?.46f:.58f)){
     voiced=true;roarAt=now;
     if(form==Form.Complete||form==Form.Normal)Emit(form==Form.Complete?"Roar":"Growl");
    }
   }
   PoseAimed(now-since);BeatAudio();
   if(progress<1)return;
   int b=beat.b;
   if(beat.kind==Fx.Death){sky.LeaveBody(b);gone[b]=true;}
   if(beat.kind==Fx.Rebirth&&roster[b]==Hero.Mimic&&sky.pawns[b]!=null)sky.pawns[b].gelReborn=true;
   // A lethal hit can still be followed by death or rebirth. Publish that
   // seat only after its last queued effect, even in a multi-target breath.
   if(!sequence.Any(next=>next.b==b))presented[b]=game.d.Fighters[b];
   ResetPose();
   if(beat.kind==Fx.Silence&&roster[beat.a]==Hero.Mimic)Place();
   if(sequence.Count>0){NextBeat();return;}
   // Publish the final models before the next decision can cover them.
   Place();moved=now-1000;Animate();SaveState();
   if(skillResult!=null){
    Holding=true;beat=skillResult;since=now;hits.Clear();
    return;
   }
   FinishSequence();
  }
  void FinishSequence(){
   Holding=false;beat=skillResult=null;hits.Clear();OpenDecision();
  }
  void PaintBeat(){
   if(RoundIntro){PaintRound();return;}
   if(FavorIntro){PaintFavor();return;}
   var d=game.d;
   int a=beat.a,b=beat.b;
   string title=beat.Label;
   if(beat.kind==Fx.Bounce&&roster[a]==Hero.Ignis)title="蛋壳撞击";
   if(beat.kind==Fx.Transform&&(swapped||Holding))title+=" · "+new[]{"初始","弱化","普通","完全"}[(int)d.Fighters[a].Form]+"形态";
   if(beat.failed)title+=" · 判定失败";
   PaintLight();
   PassiveHud("战斗演出　·　"+title);
   string pair="P"+(a+1)+" "+Names[(int)roster[a]];
   if(a!=b)pair+="    →    P"+(b+1)+" "+Names[(int)roster[b]];
   Frame(299,462,530,39,brass,inkBlack);
   g.Label(305,463,518,34,pair+"    ·    暂停计时",17,pale);
   g.Box(320,497,(int)(488*(Holding?Unit(1-(now-since)/(float)HoldMs):Unit((now-since)/(float)beat.time))),2,gold);
  }
 }
}
