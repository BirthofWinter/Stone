using System;
using System.Collections.Generic;
using System.Linq;

namespace FateInHand.Core
{
    public sealed partial class Fighter
    {
        // Snapshot ability sets, never references to another fighter's mutable skill state.
        private readonly HashSet<Hero> learned = new HashSet<Hero>();
        private readonly HashSet<int> copied = new HashSet<int>();
        private int reserveHalves = 2;
        public bool Revived { get; private set; }
        public bool Has(Hero kit) => !Revived && (Hero == kit || learned.Contains(kit));
        public Health Reserve => new Health(Has(Hero.Mimic) ? reserveHalves : 0, 2);
        public bool Copied(int seat) => copied.Contains(seat);

        internal void ApplyCopy(Fighter source, int wins)
        {
            if (wins == 0) { HP = HP.Half(); return; }
            reserveHalves = Math.Min(8, reserveHalves + wins);
            if (wins != 2) return;
            copied.Add(source.Seat);
            if (source.Has(Hero.Ignis)) learned.Add(Hero.Ignis);
            if (source.Has(Hero.Aurien)) learned.Add(Hero.Aurien);
            if (source.Has(Hero.Mort)) learned.Add(Hero.Mort);
        }

        internal bool TryRevive()
        {
            if (!HP.Empty || !Has(Hero.Mimic)) return false;
            HP = Reserve;
            MaxHP = reserveHalves / 2m;
            Revived = true;
            learned.Clear();
            copied.Clear();
            ready.Clear();
            ClearPoison();
            PullUsed = false;
            FrozenFrom = FrozenUntil = 0;
            Form = Form.Initial;
            Power = new Health(1,1);
            return true;
        }
    }

    public sealed partial class Duel
    {
        public const int CopyCooldown = 2;
        public event Action<int> Rebirth;

        public IEnumerable<Fighter> CopyTargets()
        {
            if (Stage != DuelPhase.Act) return Enumerable.Empty<Fighter>();
            var mimic = Fighters[Actor-1];
            if (!mimic.Has(Hero.Mimic) || mimic.Cooldown(SkillKind.Copy, Round)>0)
                return Enumerable.Empty<Fighter>();
            return Fighters.Where(f => f!=mimic && !f.HP.Empty && !mimic.Copied(f.Seat));
        }

        private bool BeginCopy(Fighter mimic, int seat)
        {
            if (!CopyTargets().Any(f=>f.Seat==seat)) return false;
            mimic.StartCooldown(SkillKind.Copy,Round,CopyCooldown);
            Skill = new SkillSequence(SkillKind.Copy,Actor,seat,seat);
            Log($"P{Actor} 对 P{seat} 发动复制");
            Open(DuelPhase.Judge);
            return true;
        }

        private void EndCopy()
        {
            var mimic = Fighters[Actor-1];
            var source = Fighters[Skill.Targets[0]-1];
            mimic.ApplyCopy(source,Skill.Wins);
            if(totals!=null&&Skill.Wins==2)totals[Actor-1].Copied++;
            Log($"P{Actor} 复制 P{source.Seat}，{Skill.Wins} 胜，"+
                (Skill.Wins==0?"当前生命减半":Skill.Wins==1?"复生储备增加至多半格":"习得可复制技能，复生储备增加至多一格"));
        }
    }
}
