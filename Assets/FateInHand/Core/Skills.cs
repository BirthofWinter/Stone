using System;
using System.Collections.Generic;
using System.Linq;

namespace FateInHand.Core
{
    public enum Form { Initial, Weak, Normal, Complete }
    public enum SkillKind { Transform, Breath, Silence, Copy, Poison }

    // One action can suspend several times without advancing the round queue.
    public sealed class SkillSequence
    {
        public SkillKind Kind { get; }
        public int Source { get; }
        public IReadOnlyList<int> Targets { get; }
        public int Index { get; private set; }
        public int Wins { get; private set; }
        public bool Done => Index == Targets.Count;
        public int Target => Targets[Index];

        internal SkillSequence(SkillKind kind, int source, params int[] targets)
        {
            Kind = kind;
            Source = source;
            Targets = Array.AsReadOnly(targets.ToArray());
        }

        internal void Record(bool success)
        {
            if (success) Wins++;
            Index++;
        }
    }

    public sealed partial class Duel
    {
        internal Health WeakPower { get; private set; } = new Health(1,2);
        internal bool KeepWeakHealth { get; private set; }
        internal int WeakLifeLimit { get; set; } = 2;
        public SkillSequence Skill { get; private set; }
        public IReadOnlyList<int> Participants => Skill == null ? contest.Participants :
            Array.AsReadOnly(new[] { Skill.Source, Skill.Target });
        public bool CanTransform => Stage == DuelPhase.Act && Fighters[Actor-1].Has(Hero.Ignis) && Fighters[Actor-1].Form == Form.Initial;
        public event Action<int,int> Hit;

        private void BeginTransform(Fighter self)
        {
            var enemies = Fighters.Where(f => !f.HP.Empty && f.Team != self.Team).ToArray();
            Skill = new SkillSequence(SkillKind.Transform, self.Seat, enemies.First().Seat, enemies.Last().Seat);
            Open(DuelPhase.Judge);
        }

        private void BeginBreath(Fighter self, int first)
        {
            // At most two enemies. Choosing the first fully specifies the order.
            Skill = new SkillSequence(SkillKind.Breath, self.Seat,
                Targets().OrderByDescending(f => f.Seat == first).Select(f => f.Seat).ToArray());
            ContinueSkill();
        }

        private void ResolveJudgment()
        {
            var a = LastReveal[Skill.Source];
            var b = LastReveal[Skill.Target];
            if (a == b && a != Hand.Timeout)
            {
                Open(DuelPhase.Judge);
                return;
            }
            // Prototype convention: no success if neither side submitted.
            bool success = a != Hand.Timeout && (b == Hand.Timeout || Contest.Beats(a,b));
            CountJudgment(success);
            if (Skill.Kind == SkillKind.Breath && success && DealHit(Fighters[Skill.Target-1])) return;
            Skill.Record(success);
            ContinueSkill();
        }

        private void ContinueSkill()
        {
            var self = Fighters[Actor-1];
            while (!Skill.Done)
            {
                var enemy = Fighters[Skill.Target-1];
                if (Skill.Kind != SkillKind.Breath || enemy.Place != self.Place)
                {
                    Open(DuelPhase.Judge);
                    return;
                }
                if (DealHit(enemy)) return;
                Skill.Record(true);
            }
            if (Skill.Kind == SkillKind.Transform)
            {
                if(totals!=null){
                    var s=totals[Actor-1];
                    if(Skill.Wins==2)s.Complete++;else if(Skill.Wins==1)s.Normal++;else s.Weak++;
                }
                self.Form = Skill.Wins == 2 ? Form.Complete : Skill.Wins == 1 ? Form.Normal : Form.Weak;
                self.Power = Skill.Wins == 2 ? new Health(2,1) : Skill.Wins == 1 ? new Health(3,2) : WeakPower;
                if (self.Form == Form.Weak && !KeepWeakHealth)
                {
                    self.MaxHP = WeakLifeLimit;
                    if (self.HP.Numerator > WeakLifeLimit * self.HP.Denominator) self.HP = new Health(WeakLifeLimit,1);
                }
                Log($"P{Actor} 变身 {Skill.Wins} 胜，"+new[]{"弱化","普通","完全"}[Skill.Wins]+"形态");
            }
            else if(Skill.Kind==SkillKind.Poison)
            {
                if(Skill.Wins==1) ApplyPoison(self,Fighters[Skill.Targets[0]-1]);
                else Notice($"P{Actor} 远程下毒失败，不进入冷却");
            }
            else if(Skill.Kind==SkillKind.Copy) EndCopy();
            else if(Skill.Kind==SkillKind.Silence) EndSilence();
            Skill = null;
            AdvanceQueue();
        }

        private bool DealHit(Fighter target)
        {
            var self = Fighters[Actor-1];
            target.HP = target.HP.Damage(self.Power);
            bool revived = target.TryRevive();
            Log($"P{Actor} 命中 P{target.Seat}"+(target.HP.Empty?"，目标阵亡":""));
            Hit?.Invoke(self.Seat, target.Seat);
            if(revived) AnnounceRevival(target);
            if(target.HP.Empty){
                target.ClearPoison();
                if(totals!=null && contest.Qualified.Skip(queueIndex).Contains(target.Seat))totals[target.Seat-1].SkippedDead++;
            }
            return CheckOutcome(Actor);
        }
    }
}
