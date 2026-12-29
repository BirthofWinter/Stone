using System;
using System.Linq;
using System.Collections.Generic;

namespace FateInHand.Core
{
    public sealed partial class Fighter
    {
        public int Fortune { get; internal set; }
        internal int ReadySince { get; set; }
        public bool ProtectedAfterFreeze { get; internal set; }
        public int FavoredRound { get; internal set; }
        internal void LoseFortune()
        {
            Fortune = ReadySince = FavoredRound = 0;
            ProtectedAfterFreeze = false;
        }
    }

    public sealed partial class Duel
    {
        public int FavorLimit { get; private set; }
        public event Action<int> FavorGranted;
        public event Action<string> FavorNotice;
        private readonly HashSet<int> missedInput = new HashSet<int>();
        private bool reserved;
        private void FavorMessage(string message)
        {
            Log(message);
            FavorNotice?.Invoke(message);
        }

        public static Duel WithFavor(Random random, int limit, params Hero[] roster)
        {
            if (limit != 0 && limit != 3 && limit != 4 && limit != 5)
                throw new ArgumentOutOfRangeException(nameof(limit));
            // Initial meters are empty, so the first contest is unchanged.
            var match = Create(random,roster);
            match.FavorLimit = limit;
            return match;
        }

        private Contest RoundContest(int[] living, int[] eligible)
        {
            missedInput.Clear();
            reserved=false;
            if (FavorLimit==0) return Contest.WithEligible(living,eligible);
            foreach (var f in Fighters.Where(f=>!f.HP.Empty && f.Fortune==FavorLimit && f.Frozen(Round)))
            {
                f.ProtectedAfterFreeze=true;
                FavorMessage($"P{f.Seat} 眷顾暂存，静止期间不消耗");
            }
            var due=eligible.Select(i=>Fighters[i-1]).Where(f=>f.Fortune==FavorLimit)
                .OrderBy(f=>f.ReadySince).ToArray();
            if (due.Length==0) return Contest.WithEligible(living,eligible);
            reserved=true;
            int slots=living.Length==4?2:1;
            // Fill older cohorts in full, then roll only the tied cohort at the cutoff.
            var locked=new List<int>();
            foreach(var group in due.GroupBy(f=>f.ReadySince))
            {
                var seats=group.Select(f=>f.Seat).ToArray();
                if (locked.Count+seats.Length>slots)
                {
                    FavorMessage("眷顾名额冲突，同期候选人猜拳争夺");
                    return Contest.Reserved(slots,locked,seats);
                }
                locked.AddRange(seats);
                if (locked.Count==slots) break;
            }
            return Contest.Reserved(slots,locked,eligible.Except(locked).ToArray());
        }

        private void ProgressContest(IReadOnlyDictionary<int,Hand> input)
        {
            bool qualifying=contest.Stage==Phase.Qualify;
            if(FavorLimit>0 && qualifying)
                foreach(var pair in input)
                    if(pair.Value==Hand.Timeout)missedInput.Add(pair.Key);
            contest=contest.Reveal(input,referee);
            if(reserved && qualifying && contest.Stage==Phase.Complete && contest.Qualified.Count==2)
                contest=contest.RollOrder();
        }

        // Called exactly once after the final order, never on retries or skill draws.
        private void AwardFortune()
        {
            if(FavorLimit==0)return;
            foreach(var f in Fighters)
            {
                if(f.HP.Empty || f.Frozen(Round))continue;
                if(contest.Qualified.Contains(f.Seat))
                {
                    if(f.Fortune==FavorLimit)
                    {
                        f.FavoredRound=Round;
                        FavorGranted?.Invoke(f.Seat);
                        FavorMessage($"✦ 命运眷顾 · P{f.Seat} 获得行动资格");
                    }
                    f.Fortune=f.ReadySince=0;
                }
                else if(!missedInput.Contains(f.Seat) && f.Fortune<FavorLimit)
                {
                    f.Fortune++;
                    if(f.Fortune==FavorLimit)
                    {
                        f.ReadySince=Round;if(totals!=null)totals[f.Seat-1].FavorFull++;
                        FavorMessage($"P{f.Seat} 命运值已满，下一有效回合优先晋级");
                    }
                }
            }
        }
    }
}
