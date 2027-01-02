using System;
using System.Linq;
using System.Collections.Generic;
using FateInHand.Core;

namespace FateInHand.Play {
 // Retain the original participants until the reveal closes, even if the next
 // decision or a new round has already been opened by the referee.
 public sealed class DrawSnapshot {
  public readonly int Window,Round,Source,Index,Total,Wins;
  public readonly int[] Seats;
  // Keep the public pre-roll state while the next window arrives and cards flip.
  internal readonly PlayerInfo[] BeforeRoll;
  public readonly SkillKind Kind;
  public readonly string Title;
  public readonly Dictionary<int,string> Badges=new Dictionary<int,string>();
  public IReadOnlyDictionary<int,Hand> Hands;
  public string Summary;
  readonly bool order;
  public DrawSnapshot(SeatState d){
   BeforeRoll=d.Fighters.ToArray();
   Window=d.Window;Round=d.Round;Seats=d.Participants.ToArray();
   if(d.Stage==DuelPhase.Judge){
    var s=d.Skill;Kind=s.Kind;Source=s.Source;Index=s.Index;Total=s.Total;Wins=s.Wins;
    Title=new[]{"变身","龙息","沉默","复制","下毒"}[(int)s.Kind]+"判定   "+(Index+1)+" / "+Total;
   }else{
    order=d.DrawState.Stage==Phase.Order;
    Title=order?"行动顺序争夺":"行动权争夺";
   }
  }
  public void Finish(SeatState d){
   Hands=d.RevealedSeats.Select((seat,i)=>new{seat,i}).ToDictionary(x=>x.seat,x=>d.RevealedHands[x.i]);
   if(Source!=0){
    int target=Seats.First(i=>i!=Source);
    Hand a=Hands[Source],b=Hands[target];
    bool tiedSkill=a==b&&a!=Hand.Timeout;
    bool win=a!=Hand.Timeout&&(b==Hand.Timeout||Contest.Beats(a,b));
    foreach(int i in Seats)Badges[i]=Hands[i]==Hand.Timeout?"超时":tiedSkill?"平局":(i==Source)==win?"胜":"负";
    Summary=tiedSkill?"平局，本次判定重猜":$"P{Source} 本次判定"+(win?"成功":"失败")+$"    ·    已完成 {Index+1}/{Total}，累计 {Wins+(win?1:0)} 胜";
    return;
   }
   var c=d.DrawState;
   bool newRound=d.Round!=Round;
   bool again=!newRound&&d.Stage==DuelPhase.Draw&&c.Stage==Phase.Qualify;
   bool sorting=!newRound&&d.Stage==DuelPhase.Draw&&c.Stage==Phase.Order;
   bool tie=Hands.Values.Where(h=>h!=Hand.Timeout).Distinct().Count()!=2;
   foreach(int seat in Seats){
    if(order){
     Badges[seat]=sorting?"平局":(Hands[seat]==Hand.Timeout?"超时 · ":"")+(c.Qualified.FirstOrDefault()==seat?"先手":"后手");
    }else if(Hands[seat]==Hand.Timeout)Badges[seat]="超时";
    else if(!newRound&&c.Qualified.Contains(seat))Badges[seat]="晋级";
    else if(again&&c.Participants.Contains(seat))Badges[seat]=tie?"平局":"继续争夺";
    else Badges[seat]="淘汰";
   }
   string list(IEnumerable<int> ids)=>string.Join("、",ids.Select(s=>"P"+s));
   if(newRound)Summary="本轮无人获得行动权，进入下一回合";
   else if(again)Summary=(tie?"平局，":"")+list(c.Participants)+" 继续争夺 "+(c.Slots-c.Qualified.Length)+" 个名额";
   else if(sorting)Summary=order?"平局，重新争夺行动顺序":list(c.Qualified)+" 晋级，接下来决定行动顺序";
   else Summary=(order?"行动顺序    ":"获得行动权    ")+string.Join("  →  ",c.Qualified.Select(i=>"P"+i));
  }
 }

 public partial class Table {
  public const int OpenMs=750,FlipMs=2050,ReadMs=6000;
  public DrawSnapshot draw{get;private set;}
  long opened,flipped;
  bool peek;
  public bool Showing=>draw!=null&&draw.Hands!=null;
  public bool Revealed=>Showing&&now-flipped>=FlipMs;
  public bool CanConfirm=>Revealed&&!game.d.Me.HP.Empty;
  int ReadingTime=>game.d.Me.HP.Empty?1800:ReadMs;
  public bool Choosing=>draw!=null&&!Showing&&now-opened>=OpenMs&&game.Ask;

  void OpenDecision(){
   if(game==null||Ending||Schedule()||StartRound()||StartFavor())return;
   if(game.Done){EnterEnding();return;}
   if(last!=game.d.Window){
    if(game.d.Stage==DuelPhase.Act)opportunities[game.d.Actor-1]++;
    Place();last=game.d.Window;peek=false;hand=0;
    if(game.Draw){publicBeforeRoll=game.log.Count;draw=new DrawSnapshot(game.d);opened=now;}
   }

  }
  void Sync(){
   if(game==null||Ending||Showing||Playing)return;
   if(draw!=null&&(game.d.Window!=draw.Window||game.Done)){
    peek=false;draw.Finish(game.d);
    foreach(int seat in draw.Seats){
     Hand h=draw.Hands[seat];
     if(h!=Hand.Timeout)choices[seat-1,(int)h]++;
    }
    // Keep the roll summary public without disclosing the outcome of a pending effect.
    int summaryAt=draw.Source!=0||sequence.Count>0?publicBeforeRoll:Math.Min(publicBeforeRoll+1,game.log.Count);
    game.log.Insert(summaryAt,$"第 {draw.Round} 回合　{draw.Summary}");
    presentedLog=summaryAt+1;flipped=now;Emit("Reveal");hits.Clear();return;
   }
   OpenDecision();
  }
  void CloseResult(){
   if(!Revealed)return;
   SkillEffect(draw);draw=null;hits.Clear();OpenDecision();UpdateCamera();
  }
  void UpdateCamera(){
   // The next actor may already be selected in the rules. Keep the visible exchange in frame.
   if(Playing&&!RoundIntro&&beat!=null&&cam.target>=0&&beat.kind!=Fx.Travel&&beat.kind!=Fx.Pull
      &&(int)places[beat.a]==cam.target&&(int)places[beat.b]==cam.target){
    cam.ContinuePan(now);
    return;
   }
   cam.Tick(game,now,Playing);
  }
  void StepFrame(long ms){
   long delta=Math.Max(0,ms-now);now=ms;
   if(game==null){TickSetup();return;}
   if(Ending){TickEnding();return;}
   if(Playing){
    start+=delta;
    AdvanceAnimation();UpdateCamera();
    return;
   }
   if(Showing){
    start+=delta;
    if(now-flipped>=FlipMs+ReadingTime)CloseResult();
   }else{
    if(draw!=null)start+=Math.Min(delta,Math.Max(0,opened+OpenMs-(ms-delta)));
    if(online==null||draw==null||now-opened>=OpenMs)game.Step(now-start);Sync();
   }
   if(!Playing)Animate();if(!Showing)UpdateCamera();
  }
  const int pale=0xF8DFAB,positive=0xA2E1AE,baseCard=0x142442;
  static readonly string[] handNames={"超时","石头","布","剪刀"};
  void Frame(int x,int y,int w,int h,int edge,int inside,int line=1){
   int radius=Math.Min(w/3,h>400?21:10);
   void Fill(int inset,int color){
    int width=w-2*inset,height=h-2*inset;
    if(width<1)return;
    int r=Math.Max(0,radius-inset);
    g.Box(x+inset,y+inset+r,width,height-2*r,color);
    for(int row=0;row<r;row++){
     int trim=(int)Math.Round(r-Math.Sqrt(r*r-(r-row-.5)*(r-row-.5)));
     g.Box(x+inset+trim,y+inset+row,width-2*trim,1,color);
     g.Box(x+inset+trim,y+h-inset-row-1,width-2*trim,1,color);
    }
   }
   Fill(0,edge);Fill(line,inside);
  }
  void Portrait(int seat,int x,int y){
   int left=new[]{537,680,968,825}[(int)roster[seat-1]];
   int top=new[]{278,275,278,277}[(int)roster[seat-1]];
   g.Sprite(x-29,y,58,58,left,top,96,96);
  }
  void Gesture(Hand h,int x,int y,int w,int height){
   if(h==Hand.Timeout){g.Label(x,y,w,height,"—",26,sub);return;}
   int src=h==Hand.Rock?716:h==Hand.Scissors?480:950;
   g.Sprite(x,y,w,height,src,439,170,188);
  }
  static readonly Hand[] drawKeys={Hand.Scissors,Hand.Rock,Hand.Paper};
  void SubmitChoice(DrawSnapshot panel){
   if(panel!=draw||peek||gear||!Choosing||hand==0||MatchTime>=game.d.Deadline)return;
   if(game.Submit(panel.Window,hand,now-start)){hits.Clear();Sync();Observe();}
  }
  void DrawPanel(){
   var p=draw;bool show=Showing;
   int t=(int)(show?now-flipped:now-opened);
   float enter=show?1:Ease(t/(float)OpenMs);
   int y=112+(int)(54*(1-enter));
   g.Wash(false,.6f*enter);
   g.BeginFade(show?1:Ease((t-70)/535f));
   try{DrawContents(p,show,t,y);}finally{g.EndFade();}
  }
  void DrawContents(DrawSnapshot p,bool show,int t,int y){
   Plate(290,y,700,496);
   Gem(640,y+4,brass);
   g.Box(322,y+388,636,1,bronze);
   g.Box(326,y+78,628,2,bronze);
   g.Label(305,y+9,670,39,p.Title,29,pale);
   g.Label(315,y+48,650,24,"第 "+p.Round+" 回合    /    "+(p.Source!=0?"P"+p.Source+" 发动技能":p.Seats.Length+" 人参与"),16,sub);
   if(show){Results(p,t,y);return;}
   string tip=game.d.Me.Guidance;
   if(!string.IsNullOrEmpty(tip)){
    Frame(290,643,700,62,0x415474,dark);
    g.Label(300,645,680,57,tip.Length>43?tip.Replace("    ·    ","\n"):tip,15,pale);
   }
   bool active=p.Seats.Contains(game.Seat);
   int sec=(int)Math.Max(0,(game.d.Deadline-MatchTime+999)/1000);
   g.Label(824,y+17,145,43,online?.Waiting==true?"同步中":sec+" 秒",22,sec<=5?red:gold);
   int remaining=(int)Math.Min(15000,Math.Max(0,game.d.Deadline-MatchTime));
   if(remaining>0)g.Box(326,y+78,Math.Max(1,628*remaining/15000),3,sec<=5?red:gold);
   int n=p.Seats.Length;
   int submitted=p.Seats.Count(id=>game.d.Submitted(id));
   g.Label(308,y+17,142,43,"已交 "+submitted+" / "+n,16,sub);
   for(int i=0;i<n;i++){
    int id=p.Seats[i],cx=640+(2*i-n+1)*73;
    Portrait(id,cx,y+90);
    bool ready=game.d.Submitted(id);
    g.Label(cx-72,y+149,144,25,"P"+id+(id==game.Seat?" 你":"")+(ready?"  已提交":"  等待中"),16,ready?positive:sub);
   }
   if(!active){
    g.Label(320,y+222,640,62,game.d.Me.HP.Empty?"已阵亡  ·  观战中":online?.Waiting==true?online.WaitText:"本次无需出拳",25,pale);
    g.Label(320,y+299,640,34,"所有人提交后同时揭晓",18,sub);return;
   }
   int k=0;
   foreach(Hand h in drawKeys){
    int x=374+k++*184;
    bool selected=h==hand;
    bool hot=Choosing&&!gear&&Over(x,y+184,164,191);
    Frame(x,y+184,164,191,selected?gold:hot?brass:0x504B46,selected?0x273344:hot?0x182333:0x131B29,selected?3:1);
    if(selected)Gem(x+82,y+184,aqua);
    Gesture(h,x+19,y+193,126,139);
    g.Label(x+5,y+187,27,25,"QWE"[k-1].ToString(),16,selected?gold:sub);
    g.Label(x,y+334,164,34,handNames[(int)h],22,selected?gold:white);
    if(Choosing)hits.Add(Tuple.Create(x,y+184,164,191,(Action)(()=>{if(p==draw&&Choosing&&!peek&&!gear)hand=h;})));
   }
   if(Choosing&&hand!=0)Button(528,y+401,224,52,"确认出拳  ·  Enter",()=>SubmitChoice(p),true,19);
   else g.Label(330,y+397,620,56,online?.Waiting==true?online.WaitText:online?.Expired==true?"等待裁判同步…":game.Ask?"点击手势或按 Q / W / E 选择":"已锁定"+handNames[(int)hand]+"，等待其他玩家",21,sub);
   g.Label(320,y+458,640,24,game.Ask?"确认前可改选，超时未提交视为弃权":"全员提交后同时揭晓",15,sub);
  }
  void Results(DrawSnapshot p,int t,int y){
   int n=p.Seats.Length;
   float u=Math.Min(1,t/(float)FlipMs);
   double scale=Math.Cos(Ease((u-.08f)/.84f)*Math.PI);
   for(int i=0;i<n;i++){
    int id=p.Seats[i],cx=640+(i*2-n+1)*81;
    var f=game.d.Fighters[id-1];
    string badge=p.Badges[id];
    bool best=badge=="晋级"||badge=="胜"||badge=="先手";
    int w=Math.Max(3,(int)(148*Math.Abs(scale)));
    Frame(cx-w/2,y+106,w,236,Revealed&&best?gold:bronze,Revealed&&best?0x292621:0x131B29,2);
    if(scale>0){
     if(w>42)g.Label(cx-w/2,y+174,w,88,"◆",31,gold);
    }else if(w>10)Gesture(p.Hands[id],cx-w*37/100,y+149,w*74/100,122);
    if(w>124){
     g.Label(cx-73,y+113,146,28,"P"+id+" "+Names[(int)f.Hero],16,f.Team==1?blue:red);
     if(scale<0)g.Label(cx-71,y+269,142,26,handNames[(int)p.Hands[id]],17,white);
    }
    if(Revealed)g.Label(cx-72,y+298,144,36,badge,19,best?positive:badge.Contains("超时")||badge=="淘汰"||badge=="负"?red:pale);
   }
   if(!Revealed){g.Label(320,y+372,640,54,"同时揭晓…",21,sub);return;}
   g.Label(303,y+352,674,40,p.Summary,19,pale);
   if(!CanConfirm){
    g.Label(318,y+408,644,45,VisibleMe.HP.Empty?"阵亡观战  ·  自动继续":"自动继续",19,sub);
    return;
   }
   Button(529,y+403,222,50,"确认结果  ·  Enter",CloseResult,true,19);
   g.Label(340,y+459,600,25,Math.Max(1,(ReadMs+FlipMs-t+999)/1000)+" 秒后自动继续",15,sub);
  }
 }
}


