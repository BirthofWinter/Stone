using System;
using System.Linq;
using System.Collections.Generic;
using FateInHand.Core;
namespace FateInHand.Play {
[Serializable] public class Option{
 public string title; public Move move;public int target;public int Destination=-1; public Location? place {get=>Destination<0?(Location?)null:(Location)Destination;set=>Destination=value.HasValue?(int)value.Value:-1;}
 public Option(string t,Move m,int i=0,Location? l=null){title=t;move=m;target=i;place=l;}
}
public class Combat:ICombatSession{
 readonly MatchHost host;
 readonly MatchHost.SeatPort port;
 internal Duel Rules=>host.rules;
 public SeatState d {get;private set;}
 public int Seat {get;}
 public List<string> log {get;}=new List<string>();
 public event Action<PublicEvent> Occurred;
 readonly Random rng;
 long next=900;
 public Combat(Hero[] heroes,int seed,int seat=1){
  Seat=seat;host=new MatchHost(heroes,seed);port=host.Bind(seat);
  rng=new Random(seed^3817);Refresh();
 }
 internal void Refresh(){
  d=port.Read(d?.Cursor??0);
  foreach(var e in d.Events)if(e.Kind=="log")log.Add(e.Text);else Occurred?.Invoke(e);
 }
 public bool Done=>d.Stage==DuelPhase.Finished;
 public bool Mine=>d.Mine;
 public bool Draw=>d.Stage==DuelPhase.Draw||d.Stage==DuelPhase.Judge;
 public bool Ask=>d.Ask;
 public IEnumerable<Option> Options()=>d.Actions;
 public void Step(long now){
  if(Done)return;
  var r=Rules;int w=r.Window;host.Advance(now);
  if(r.Window!=w)next=now+1100;
  else if(now>=next&&r.Stage!=DuelPhase.Finished){
   if(r.Stage==DuelPhase.Draw||r.Stage==DuelPhase.Judge){
    foreach(int i in r.Participants.ToArray())
     if(i!=Seat&&!r.Submitted(i))r.Submit(w,i,(Hand)rng.Next(1,4),now);
   }else if(r.Actor!=Seat)BotMove(r,rng,now,true);
   next=now+1250;
  }
  Refresh();
 }
 public bool Submit(int w,Hand h,long now){
  host.Advance(now);bool ok=port.Submit(w,h);
  if(w!=Rules.Window)next=now+1250;Refresh();return ok;
 }
 public bool Act(int w,Option o,long now){
  host.Advance(now);bool ok=port.Act(w,o.move,o.target,o.place);
  if(w!=Rules.Window)next=now+1250;Refresh();return ok;
 }
    public static string BotMove(Duel d, Random rng, long now, bool skills=false)
    {
        var self=d.Fighters[d.Actor-1];
        if(d.CanDetox && (!self.HP.Critical || self.Has(Hero.Mimic)) &&
            (self.Grace(d.Round) || self.PoisonDeadline-d.Round<=2 || !d.CanAttack))
        {
            if(!d.Act(d.Window,self.Seat,Move.Detox,now))throw new InvalidOperationException();
            return $"P{self.Seat} 选择排毒";
        }
        if(skills && self.Has(Hero.Mort))
        {
            var victim=d.PoisonTargets().OrderByDescending(f=>f.Place==self.Place)
                .ThenByDescending(f=>(double)f.HP.Numerator/(double)f.HP.Denominator).FirstOrDefault();
            if(victim!=null && (!d.CanAttack || (!victim.HP.Critical && self.Form!=Form.Complete &&
                !d.Targets().Any(f=>f.HP.Critical))))
            {
                if(!d.Act(d.Window,self.Seat,Move.Poison,now,victim.Seat))throw new InvalidOperationException();
                return $"P{self.Seat} 对 P{victim.Seat} 发动下毒";
            }
        }
        if(skills && d.SilenceFirst && self.Hero==Hero.Aurien && !d.CanAttack && !d.CanDetox)
        {
            var opponent=d.SilenceTargets().FirstOrDefault();
            if(opponent!=null)
            {
                if(!d.Act(d.Window,self.Seat,Move.Silence,now,opponent.Seat))
                    throw new InvalidOperationException();
                return $"P{self.Seat} 对 P{opponent.Seat} 发动沉默";
            }
        }
        if(skills && d.CanTransform && !d.CanAttack)
        {
            if(!d.Act(d.Window,self.Seat,Move.Transform,now))throw new InvalidOperationException();
            return $"P{self.Seat} 发动变身";
        }
        var target=d.Targets().OrderBy(f=>(double)f.HP.Numerator/(double)f.HP.Denominator).ThenBy(f=>f.Seat).FirstOrDefault();
        if(target!=null)
        {
            if(!d.Act(d.Window,self.Seat,Move.Attack,now,target.Seat)) throw new InvalidOperationException();
            return self.Form==Form.Complete ? $"P{self.Seat} 发动龙息，首先攻击 P{target.Seat}" : $"P{self.Seat} 攻击 P{target.Seat}";
        }
        if(skills && self.Has(Hero.Mimic))
        {
            var source=d.CopyTargets()
                .OrderByDescending(f=>f.Has(Hero.Ignis) && !self.Has(Hero.Ignis) ||
                        f.Has(Hero.Aurien) && !self.Has(Hero.Aurien) ||
                        f.Has(Hero.Mort) && !self.Has(Hero.Mort))
                .ThenBy(f=>f.Revived).FirstOrDefault();
            if(source!=null && self.Reserve.Numerator<4*self.Reserve.Denominator)
            {
                if(!d.Act(d.Window,self.Seat,Move.Copy,now,source.Seat))throw new InvalidOperationException();
                return $"P{self.Seat} 对 P{source.Seat} 发动复制";
            }
        }
        if(skills && self.Has(Hero.Aurien))
        {
            var victim=d.SilenceTargets().OrderByDescending(f=>f.Form==Form.Complete).ThenBy(f=>f.Seat).FirstOrDefault();
            if(victim!=null && (d.Fighters.Count==4 || !d.CanPull))
            {
                if(!d.Act(d.Window,self.Seat,Move.Silence,now,victim.Seat))throw new InvalidOperationException();
                return $"P{self.Seat} 对 P{victim.Seat} 发动沉默";
            }
            if(d.CanPull)
            {
                if(!d.Act(d.Window,self.Seat,Move.Pull,now))throw new InvalidOperationException();
                return $"P{self.Seat} 发动牵引，现位于 {self.Place}";
            }
        }
        var places=d.Neighbors(self.Place).ToArray();
        var nearby=places.Where(p=>d.Fighters.Any(f=>!f.HP.Empty && f.Team!=self.Team && f.Place==p)).ToArray();
        var choices=nearby.Length==0 ? places : nearby;
        var to=choices[rng.Next(choices.Length)];
        if(!d.Act(d.Window,self.Seat,Move.Travel,now,destination:to)) throw new InvalidOperationException();
        return $"P{self.Seat} 移动到 {to}";
    }

    internal static string Guide(Duel d,Fighter f){
        if(f.HP.Empty)return "";
        var parts=new List<string>();
        int round=d.Round;
        bool frozen=f.Frozen(round),soon=f.FrozenFrom>round;
        if(f.Poisoned){
            int left=f.PoisonDeadline-round+1;
            if(f.Grace(round))parts.Add("额外排毒机会：首次轮到行动时须排毒，否则毒发");
            else if(f.PoisonRound==round)parts.Add("下回合起可排毒，期限至第 "+f.PoisonDeadline+" 回合");
            else if(left==1)parts.Add(f.HadDetoxTurn?"最后一回合：本轮未排毒将毒发":"排毒期限最后一回合，始终无机会则顺延");
            else parts.Add("排毒还剩 "+left+" 回合（含本轮），排毒消耗一次行动");
        }
        if(frozen)parts.Add("静止至第 "+f.FrozenUntil+" 回合结束，仍可参与技能判定");
        else if(soon)parts.Add("下回合起静止 "+(f.FrozenUntil-f.FrozenFrom+1)+" 回合，本轮资格保留");
        if(d.FavorLimit>0&&f.Fortune==d.FavorLimit)
            parts.Add(frozen||soon?"眷顾暂存，解除静止后优先":"眷顾已满，优先获权，同期超额需猜拳");
        else if(f.FavoredRound==round&&round>0)parts.Add("本回合已凭眷顾获权");
        else if(d.FavorLimit>0&&f.Fortune==d.FavorLimit-1&&!frozen&&!soon)
            parts.Add("眷顾还差 1 格，参争未获权且未超时可积累");
        return string.Join("    ·    ",parts);
    }

    internal static string Describe(Duel d,Fighter f){
        if(f.HP.Empty)return "阵亡";
        var s=new List<string>();
        if(f.Revived)s.Add("已复生");
        if(f.Has(Hero.Mimic))s.Add("复生 "+new string('◆',(int)(f.Reserve.Numerator*2/f.Reserve.Denominator)));
        if(f.Form!=Form.Initial)s.Add(new[]{"初始","弱化","普通","完全"}[(int)f.Form]);
        if(f.Frozen(d.Round))s.Add("静止至第"+f.FrozenUntil+"轮");
        else if(f.FrozenFrom>d.Round)s.Add("下轮静止");
        if(f.Poisoned)s.Add(f.Grace(d.Round)?"额外排毒":"排毒至第"+f.PoisonDeadline+"轮");
        foreach(var (k,label) in new[]{(SkillKind.Silence,"沉默"),(SkillKind.Poison,"下毒"),(SkillKind.Copy,"复制")}){
            int cd=f.Cooldown(k,d.Round);
            if(cd>0)s.Add(label+"冷却 "+cd);
        }
        return string.Join(" · ",s);
    }
    internal static IEnumerable<Option> Legal(Duel d){
        foreach(var f in d.Targets())yield return new Option(d.Fighters[d.Actor-1].Form==Form.Complete?$"龙息先攻 P{f.Seat}":$"攻击 P{f.Seat}",Move.Attack,f.Seat);
        foreach(var p in d.Neighbors(d.Fighters[d.Actor-1].Place))yield return new Option($"移动至 {p}",Move.Travel,0,p);
        if(d.CanDetox)yield return new Option("排毒",Move.Detox);
        if(d.CanTransform)yield return new Option("变身",Move.Transform);
        if(d.CanPull)yield return new Option("牵引",Move.Pull);
        foreach(var f in d.SilenceTargets())yield return new Option($"沉默 P{f.Seat}",Move.Silence,f.Seat);
        foreach(var f in d.CopyTargets())yield return new Option($"复制 P{f.Seat}",Move.Copy,f.Seat);
        foreach(var f in d.PoisonTargets())yield return new Option($"下毒 P{f.Seat}",Move.Poison,f.Seat);
        yield return new Option("结束行动",Move.End);
    }
}

}