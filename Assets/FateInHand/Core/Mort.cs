using System;
using System.Linq;
using System.Collections.Generic;

namespace FateInHand.Core
{
    public sealed partial class Fighter
    {
        public int PoisonSource { get; internal set; }
        public int PoisonRound { get; internal set; }
        public bool HadDetoxTurn { get; internal set; }
        public bool Poisoned => PoisonSource != 0;
        public int PoisonDeadline => PoisonRound + Duel.DetoxWindow;
        public bool Grace(int round) => Poisoned && round > PoisonDeadline;
        internal void ClearPoison()
        {
            PoisonSource = PoisonRound = 0;
            HadDetoxTurn = false;
        }
    }

    public sealed partial class Duel
    {
        public const int DetoxWindow = 5;
        public const int PoisonCooldown = 2;
        public event Action<string> PoisonEvent;
        private void Notice(string text)
        {
            Log(text);
            PoisonEvent?.Invoke(text);
        }

        public bool CanDetox => Stage == DuelPhase.Act && Fighters[Actor-1].Poisoned
            && Round > Fighters[Actor-1].PoisonRound;

        public IEnumerable<Fighter> PoisonTargets()
        {
            if(Stage != DuelPhase.Act) return Enumerable.Empty<Fighter>();
            var source=Fighters[Actor-1];
            if(!source.Has(Hero.Mort) || source.Cooldown(SkillKind.Poison,Round)>0)
                return Enumerable.Empty<Fighter>();
            return Fighters.Where(f=>f.Team!=source.Team && !f.HP.Empty && !f.Poisoned);
        }

        private bool BeginPoison(Fighter source,int seat)
        {
            var target=PoisonTargets().FirstOrDefault(f=>f.Seat==seat);
            if(target==null) return false;
            if(source.Place==target.Place)
            {
                ApplyPoison(source,target);
                AdvanceQueue();
            }
            else
            {
                Skill=new SkillSequence(SkillKind.Poison,Actor,seat);
                Log($"P{Actor} 对 P{seat} 远程下毒");
                Open(DuelPhase.Judge);
            }
            return true;
        }

        private void ApplyPoison(Fighter source,Fighter target)
        {
            if(totals!=null)totals[source.Seat-1].Poisoned++;
            source.StartCooldown(SkillKind.Poison,Round,PoisonCooldown);
            target.PoisonSource=source.Seat;
            target.PoisonRound=Round;
            target.HadDetoxTurn=false;
            Notice($"P{source.Seat} 下毒成功，P{target.Seat} 须在第 {Round+1} 至 {target.PoisonDeadline} 回合排毒");
        }

        private void PoisonDamage(Fighter target,bool cleansing)
        {
            if(totals!=null&&!cleansing)totals[target.Seat-1].PoisonDeaths++;
            target.ClearPoison();
            target.HP=cleansing ? target.HP.Damage(new Health(1,1)) : new Health(0,1);
            bool revived=target.TryRevive();
            Notice($"P{target.Seat} "+(cleansing?"主动排毒，扣一格生命":"毒发，当前生命耗尽")+
                   (target.HP.Empty?"，阵亡":""));
            if(revived) AnnounceRevival(target);
        }

        // Resolve all expirations in this round before determining a winning team.
        private bool ClosePoisonWindow()
        {
            int source=0;
            foreach(var f in Fighters)
            {
                if(!f.Poisoned || f.HP.Empty || f.PoisonDeadline!=Round)continue;
                if(!f.HadDetoxTurn)
                {
                    if(totals!=null)totals[f.Seat-1].NoDetoxTurn++;
                    Notice($"P{f.Seat} 五回合内未获得行动，保留下一次排毒机会");
                    continue;
                }
                source=f.PoisonSource;
                PoisonDamage(f,false);
            }
            return source!=0 && CheckOutcome(source);
        }

        private void AnnounceRevival(Fighter f)
        {
            Log($"P{f.Seat} 在 {f.Place} 原地复生，清除全部技能、形态与异常状态");
            Rebirth?.Invoke(f.Seat);
        }

        private bool CheckOutcome(int source)
        {
            foreach(var f in Fighters) if(f.HP.Empty) f.LoseFortune();
            var alive=Fighters.Where(f=>!f.HP.Empty).ToArray();
            if(alive.Any(f=>f.Team==1) && alive.Any(f=>f.Team==2))return false;
            WinningTeam=alive.Length==0?0:alive[0].Team;
            Winner=source>0 && Fighters[source-1].Team==WinningTeam?source:
                (alive.Length==0?0:alive[0].Seat);
            Log(WinningTeam==0?"双方同时阵亡，平局":$"队伍 {WinningTeam} 获胜");
            Actor=0;
            Skill=null;
            Stage=DuelPhase.Finished;
            Window++;
            return true;
        }
    }
}
