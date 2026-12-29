using System;
using System.Collections.Generic;
using System.Linq;
using FateInHand.Core;
namespace FateInHand.Play {
 // Transfer only values. No referee, RNG, pending hand or client-provided clock.
 [Serializable] public sealed class PlayerInfo {
  public int Seat,Team,Fortune,PoisonSource,Kits;
  public Location Place;
  public Hero Hero;
  public Form Form;
  public string Status,Guidance;
  public float HealthFill,ReserveFill;
  public bool Frozen,Marked,HadDetoxTurn;
  public int PoisonRound,PoisonDeadline,FrozenUntil;
  public int SilenceCD,CopyCD,PoisonCD; public bool Favored;
  public bool PullUsed,Revived,GraceTurn;
  public Gauge HP;
  public bool Has(Hero k)=>(Kits&(1<<(int)k))!=0;
  public bool Poisoned=>PoisonSource!=0;
 }
 [Serializable] public struct Gauge { public bool Empty,Critical; public float Ratio; }
 [Serializable] public sealed class PublicEvent {
  public int Number,Window,Source,Target;
  public string Kind,Text;
  public bool Fatal;
  internal PublicEvent Copy()=>(PublicEvent)MemberwiseClone();
 }
 [Serializable] public sealed class OrderInfo {
  public Phase Stage;
  public int Slots;
  public int[] Qualified,Participants;
 }
 [Serializable] public sealed class JudgeInfo {
  public SkillKind Kind;
  public int Source,Index,Wins,Total;
 }
 [Serializable] public sealed class SeatState {
  public int Seat,Window,Round,Actor,WinningTeam,Cursor;
  public string MatchId;
  public SeatTotals[] Totals;
  public DuelPhase Stage;
  public long Deadline,ServerTime;
  public List<PlayerInfo> Fighters;
  public int[] Participants,Locked;
  public OrderInfo DrawState;
  public JudgeInfo Skill;
  public int[] RevealedSeats;
  public Hand[] RevealedHands;
  public PublicEvent[] Events;
  public List<Option> Actions;
  public PlayerInfo Me=>Fighters[Seat-1];
  public bool Submitted(int id)=>Array.IndexOf(Locked,id)>=0;
  public bool Ask=>Array.IndexOf(Participants,Seat)>=0&&!Submitted(Seat);
  public bool Mine=>Stage==DuelPhase.Act&&Actor==Seat;
  public IEnumerable<PlayerInfo> Targets()=>Actions.Where(o=>o.move==Move.Attack).Select(o=>Fighters[o.target-1]);
 }
 // Host calls are serialized on the match loop. Seat identity belongs to the
 // connection; no command supplies another player's seat or time.
 public sealed class MatchHost {
  internal readonly Duel rules;
  readonly string identity=Guid.NewGuid().ToString("N");
  readonly List<PublicEvent> events=new List<PublicEvent>();
  long now;
  public MatchHost(Hero[] heroes,int seed){
   rules=Duel.Standard(new Random(seed),heroes);rules.EnableStatistics();
   foreach(var f in rules.Fighters)Note($"开局   P{f.Seat} {Table.Names[(int)f.Hero]} · {f.Place} 区");
   rules.BattleEvent+=Note;
   rules.Hit+=(a,b)=>Add(new PublicEvent{Kind="hit",Source=a,Target=b,Fatal=rules.Fighters[b-1].HP.Empty});
   rules.Rebirth+=id=>Add(new PublicEvent{Kind="revive",Target=id});
  }
  void Note(string text)=>Add(new PublicEvent{Kind="log",Text=text});
  void Add(PublicEvent e){e.Number=events.Count+1;e.Window=rules.Window;events.Add(e);}
  public void Advance(long time){
   if(time<now)throw new ArgumentOutOfRangeException(nameof(time));
   now=time;rules.Tick(time);
  }
  public SeatPort Bind(int seat){
   if(seat<1||seat>rules.Fighters.Count)throw new ArgumentOutOfRangeException(nameof(seat));
   return new SeatPort(this,seat);
  }
  PlayerInfo Describe(Fighter f){
   var hp=f.HP;
   int kits=0;
   for(int j=0;j<4;j++)if(f.Has((Hero)j))kits|=1<<j;
   return new PlayerInfo{Seat=f.Seat,Team=f.Team,Hero=f.Hero,Place=f.Place,Form=f.Form,
    HealthFill=hp.Empty?0:(float)((double)hp.Numerator/(double)hp.Denominator/4),
    ReserveFill=(float)((double)f.Reserve.Numerator/(double)f.Reserve.Denominator/4),
    PoisonRound=f.PoisonRound,PoisonDeadline=f.PoisonDeadline,HadDetoxTurn=f.HadDetoxTurn,FrozenUntil=f.FrozenUntil,
    Frozen=f.Frozen(rules.Round),Marked=f.FrozenFrom>rules.Round,
    SilenceCD=f.Cooldown(SkillKind.Silence,rules.Round),CopyCD=f.Cooldown(SkillKind.Copy,rules.Round),
    PoisonCD=f.Cooldown(SkillKind.Poison,rules.Round),Favored=f.FavoredRound==rules.Round,
    Kits=kits,Fortune=f.Fortune,PoisonSource=f.PoisonSource,PullUsed=f.PullUsed,
    Revived=f.Revived,GraceTurn=f.Grace(rules.Round),Status=Combat.Describe(rules,f),Guidance=Combat.Guide(rules,f),
    HP=new Gauge{Empty=hp.Empty,Critical=hp.Critical,Ratio=hp.Empty?0:Math.Max(.005f,(float)((double)hp.Numerator/(double)hp.Denominator/(double)f.MaxHP))}};
  }
  SeatState Read(int seat,int after){
   var d=rules;var c=d.DrawState;
   if(after<0||after>events.Count)throw new ArgumentOutOfRangeException(nameof(after));
   var participants=d.Stage==DuelPhase.Draw||d.Stage==DuelPhase.Judge?d.Participants.ToArray():Array.Empty<int>();
   var last=d.LastReveal;
   var ids=last==null?Array.Empty<int>():last.Keys.ToArray();
   var s=new SeatState{MatchId=identity,Totals=rules.Statistics(),Seat=seat,ServerTime=now,Deadline=d.Deadline,Window=d.Window,Round=d.Round,
    Actor=d.Actor,WinningTeam=d.WinningTeam,Stage=d.Stage,Fighters=d.Fighters.Select(Describe).ToList(),
    Participants=participants,Locked=participants.Where(d.Submitted).ToArray(),
    RevealedSeats=ids,RevealedHands=ids.Select(i=>last[i]).ToArray(),
    Cursor=events.Count,Events=events.Skip(after).Select(e=>e.Copy()).ToArray(),
    DrawState=new OrderInfo{Stage=c.Stage,Slots=c.Slots,Qualified=c.Qualified.ToArray(),Participants=c.Participants.ToArray()}};
   if(d.Stage==DuelPhase.Judge)s.Skill=new JudgeInfo{Source=d.Skill.Source,Kind=d.Skill.Kind,Index=d.Skill.Index,Wins=d.Skill.Wins,Total=d.Skill.Targets.Count};
   s.Actions=s.Mine?Combat.Legal(d).ToList():new List<Option>();
   return s;
  }
  public sealed class SeatPort {
   readonly MatchHost host;
   readonly int id;
   internal SeatPort(MatchHost h,int seat){host=h;id=seat;}
   public SeatState Read(int after=0)=>host.Read(id,after);
   public bool Submit(int window,Hand hand)=>host.rules.Submit(window,id,hand,host.now);
   public bool Act(int window,Move move,int target=0,Location? place=null){
    var d=host.rules;
    if(window!=d.Window||d.Stage!=DuelPhase.Act||id!=d.Actor)return false;
    if(!Combat.Legal(d).Any(o=>o.move==move&&o.target==target&&o.place==place))return false;
    return d.Act(window,id,move,host.now,target,place);
   }
  }
 }
}
