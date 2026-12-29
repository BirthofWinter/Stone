using System;
using System.Linq;
using System.Collections.Generic;

namespace FateInHand.Core
{
    public enum Hero { Ignis, Aurien, Mimic, Mort }

    public sealed partial class Fighter
    {
        public Hero Hero { get; internal set; }
        private readonly Dictionary<SkillKind,int> ready = new Dictionary<SkillKind,int>();
        public int Cooldown(SkillKind kind, int round) =>
            ready.TryGetValue(kind, out int first) ? Math.Max(0, first-round) : 0;
        internal void StartCooldown(SkillKind kind, int round, int blockedRounds)
        {
            ready[kind] = round + blockedRounds + 1;
        }
        public bool PullUsed { get; internal set; }
        public int FrozenFrom { get; internal set; }
        public int FrozenUntil { get; internal set; }
        public bool Frozen(int round) => FrozenFrom > 0 && FrozenFrom <= round && round <= FrozenUntil;
    }

    public sealed partial class Duel
    {
        public static Duel Create(Random rng, params Hero[] roster)
        {
            if (roster == null || (roster.Length != 2 && roster.Length != 4) ||
                roster.Any(h => h != Hero.Ignis && h != Hero.Aurien && h != Hero.Mimic && h != Hero.Mort))
                throw new ArgumentException("Choose 2 or 4 supported heroes.");
            var game = new Duel(rng, roster.Length, 0);
            for(int i=0;i<roster.Length;i++) game.Fighters[i].Hero = roster[i];
            return game;
        }

        public event Action<string> BattleEvent;
        private void Log(string text) => BattleEvent?.Invoke($"第 {Round} 回合　{text}");

        public bool CanPull => Stage == DuelPhase.Act && Fighters[Actor-1].Has(Hero.Aurien)
            && !Fighters[Actor-1].PullUsed;

        public IEnumerable<Fighter> SilenceTargets()
        {
            if (Stage != DuelPhase.Act) return Enumerable.Empty<Fighter>();
            var mage=Fighters[Actor-1];
            if (!mage.Has(Hero.Aurien) || mage.Cooldown(SkillKind.Silence,Round)>0)
                return Enumerable.Empty<Fighter>();
            return Fighters.Where(f=>!f.HP.Empty && f.Team!=mage.Team && f.FrozenUntil<Round && !f.ProtectedAfterFreeze);
        }

        private bool BeginSilence(Fighter mage,int target)
        {
            if (!SilenceTargets().Any(f=>f.Seat==target)) return false;
            mage.StartCooldown(SkillKind.Silence,Round,Fighters.Count==2?3:2);
            Skill=new SkillSequence(SkillKind.Silence,Actor,target,target);
            Log($"P{Actor} 对 P{target} 发动沉默");
            Open(DuelPhase.Judge);
            return true;
        }

        private void EndSilence()
        {
            var affected=Fighters[(Skill.Wins==0 ? Actor : Skill.Targets[0])-1];
            if(totals!=null){
                if(Skill.Wins==0)totals[Actor-1].SelfFreeze++;else totals[Actor-1].EnemyFreeze+=Skill.Wins;
            }
            affected.FrozenFrom=Round+1;
            affected.FrozenUntil=Math.Max(affected.FrozenUntil,Round+Math.Max(1,Skill.Wins));
            Log($"沉默 {Skill.Wins} 胜，P{affected.Seat} 从第 {affected.FrozenFrom} 回合静止至第 {affected.FrozenUntil} 回合");
        }

        private void Pull(Fighter mage)
        {
            mage.PullUsed=true;
            var origin=mage.Place;
            if(totals!=null)totals[Actor-1].PullMoves+=Fighters.Count(f=>!f.HP.Empty&&f.Place!=origin);
            foreach(var other in Fighters.Where(f=>f!=mage && !f.HP.Empty)) other.Place=origin;
            if(Fighters.Count==4)
            {
                var options=new[]{Location.A,Location.B,Location.C,Location.D}.Where(p=>p!=origin).ToArray();
                mage.Place=options[referee.Next(options.Length)];
            }
            Log($"P{Actor} 牵引其他存活者至 {origin}，自身位于 {mage.Place}");
        }
    }
}
