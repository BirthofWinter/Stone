using System;
using System.Linq;
using System.Collections.Generic;
namespace FateInHand.Core {
 // Public counters only. A pending hand never reaches this object.
 [Serializable] public sealed class SeatTotals {
  public int AliveRounds,Eligible,Frozen,Misses,Longest,Granted,Turns,Played,SkippedDead,ActionTimeout,HandTimeout,QualTimeout;
  public int Rock,Paper,Scissors,Wins,Losses,Ties,Unopposed,Hits,Revives,FavorFull,FavorGranted,FavorTurns;
  public int AllyCopy,Copied,Poisoned,DetoxChances,Detox,PoisonDeaths,NoDetoxTurn,EnemyFreeze,SelfFreeze;
  public int Complete,Normal,Weak,BreathHits,PullMoves;
  // Transform, breath, silence, copy, poison, pull. Slots 6-11 are learned skills.
  public int[] Available=new int[12],Used=new int[12],Checks=new int[12],Passed=new int[12];
  internal SeatTotals Copy(){
   var s=(SeatTotals)MemberwiseClone();
   s.Available=(int[])Available.Clone();s.Used=(int[])Used.Clone();
   s.Checks=(int[])Checks.Clone();s.Passed=(int[])Passed.Clone();return s;
  }
 }
 public sealed partial class Duel {
  SeatTotals[] totals;
  int[] dry;
  public void EnableStatistics(){
   if(totals!=null)return;
   totals=Fighters.Select(f=>new SeatTotals()).ToArray();dry=new int[totals.Length];
   Hit+=(a,b)=>{totals[a-1].Hits++;if(Fighters[a-1].Form==Form.Complete)totals[a-1].BreathHits++;};
   Rebirth+=id=>totals[id-1].Revives++;
   FavorGranted+=id=>totals[id-1].FavorGranted++;
   CountRound();
  }
  public SeatTotals[] Statistics()=>totals?.Select(x=>x.Copy()).ToArray();
  void CountRound(){
   if(totals==null)return;
   foreach(var f in Fighters.Where(f=>!f.HP.Empty)){
    var s=totals[f.Seat-1];s.AliveRounds++;
    if(f.Frozen(Round)){s.Frozen++;dry[f.Seat-1]=0;}else s.Eligible++;
   }
  }
  void CountAwards(){
   if(totals==null)return;
   foreach(var f in Fighters.Where(f=>!f.HP.Empty&&!f.Frozen(Round))){
    int i=f.Seat-1;var s=totals[i];
    if(contest.Qualified.Contains(f.Seat)){s.Granted++;dry[i]=0;}
    else if(missedInput.Contains(f.Seat)){s.QualTimeout++;dry[i]=0;}
    else{s.Misses++;s.Longest=Math.Max(s.Longest,++dry[i]);}
   }
  }
  void CountReveal(Dictionary<int,Hand> input){
   if(totals==null)return;
   var kinds=input.Values.Where(h=>h!=Hand.Timeout).Distinct().ToArray();
   foreach(var entry in input){
    var s=totals[entry.Key-1];var h=entry.Value;
    if(h==Hand.Timeout){s.HandTimeout++;continue;}
    if(h==Hand.Rock)s.Rock++;else if(h==Hand.Paper)s.Paper++;else s.Scissors++;
    if(input.Values.Count(x=>x!=Hand.Timeout)==1)s.Unopposed++;
    else if(kinds.Length!=2)s.Ties++;
    else if(Contest.Beats(h,kinds.First(x=>x!=h)))s.Wins++;else s.Losses++;
   }
  }
  static int Slot(Fighter f,int skill){
   Hero native=skill<=1?Hero.Ignis:skill==3?Hero.Mimic:skill==4?Hero.Mort:Hero.Aurien;
   return skill+(f.Hero==native?0:6);
  }
  void CountTurn(){
   if(totals==null)return;
   var f=Fighters[Actor-1];var s=totals[Actor-1];s.Turns++;
   if(f.FavoredRound==Round)s.FavorTurns++;
   if(CanDetox)s.DetoxChances++;
   if(CanTransform)s.Available[Slot(f,0)]++;
   if(f.Form==Form.Complete&&CanAttack)s.Available[Slot(f,1)]++;
   if(SilenceTargets().Any())s.Available[Slot(f,2)]++;
   if(CopyTargets().Any())s.Available[Slot(f,3)]++;
   if(PoisonTargets().Any())s.Available[Slot(f,4)]++;
   if(CanPull)s.Available[Slot(f,5)]++;
  }
  void CountJudgment(bool win){
   if(totals==null)return;
   var s=totals[Actor-1];int k=Slot(Fighters[Actor-1],(int)Skill.Kind);
   s.Checks[k]++;if(win)s.Passed[k]++;
  }
  void CountMove(Fighter f,Move m,bool breath,int target){
   var s=totals[f.Seat-1];s.Played++;
   int skill=m==Move.Transform?0:m==Move.Attack&&breath?1:m==Move.Silence?2:m==Move.Copy?3:m==Move.Poison?4:m==Move.Pull?5:-1;
   if(skill>=0)s.Used[Slot(f,skill)]++;
   if(m==Move.Copy&&Fighters[target-1].Team==f.Team)s.AllyCopy++;
   if(m==Move.Detox)s.Detox++;
  }
 }
}
