using System;
using System.Linq;
using System.Collections.Generic;
namespace FateInHand.Core
{
    public enum Location { A, B, C, D }
    public enum Move { Attack, Travel, End, Transform, Silence, Pull, Copy, Poison, Detox }
    public enum DuelPhase { Draw, Act, Finished, Judge }

    public sealed partial class Fighter
    {
        public int Team { get; }
        public int Seat { get; }
        public Location Place { get; internal set; }
        public Health HP { get; internal set; } = new Health(4, 1);
        public Form Form { get; internal set; }
        public decimal MaxHP { get; internal set; } = 4;
        public Health Power { get; internal set; } = new Health(1, 1);
        internal Fighter(int seat, int team, Location place) { Team = team; Seat = seat; Place = place; }
    }

    // The caller controls elapsed time in monotonic milliseconds.
    public sealed partial class Duel
    {
        public IReadOnlyList<Fighter> Fighters { get; }
        public Fighter One => Fighters[0];
        public Fighter Two => Fighters[1];
        public Contest DrawState => contest;
        private readonly Random referee;
        private int queueIndex;
        public int WinningTeam { get; private set; }
        public DuelPhase Stage { get; private set; }
        public int Round { get; private set; }
        public int Actor { get; private set; }
        public int Winner { get; private set; }
        public int Window { get; private set; }
        public long Deadline { get; private set; }
        public IReadOnlyDictionary<int, Hand> LastReveal { get; private set; }
        private readonly Dictionary<int, Hand> pending = new Dictionary<int, Hand>();
        private long clock;
        private Contest contest;

        public Duel(Random random, long now = 0) : this(random, 2, now) { }
        public static Duel Teams(Random random, long now = 0) => new Duel(random, 4, now);

        private Duel(Random random, int count, long now)
        {
            referee = random ?? throw new ArgumentNullException(nameof(random));
            var locations = Enumerable.Range(0, count).Select(i => (Location)i).ToList();
            var roster = new Fighter[count];
            for (int i = 0; i < count; i++)
            {
                int pick = locations.Count == 1 ? 0 : random.Next(locations.Count);
                roster[i] = new Fighter(i + 1, i < count / 2 ? 1 : 2, locations[pick]);
                locations.RemoveAt(pick);
            }
            Fighters = Array.AsReadOnly(roster);
            clock = now;
            NextRound();
        }

        // A=00, B=01, C=10, D=11. One edge changes exactly one coordinate.
        public IEnumerable<Location> Neighbors(Location p)
        {
            if ((uint)p >= Fighters.Count) yield break;
            yield return (Location)((int)p ^ 1);
            if (Fighters.Count == 4) yield return (Location)((int)p ^ 2);
        }

        public IEnumerable<Fighter> Targets()
        {
            if (Stage != DuelPhase.Act) return Enumerable.Empty<Fighter>();
            var self = Fighters[Actor - 1];
            return Fighters.Where(f => !f.HP.Empty && f.Team != self.Team && (self.Form == Form.Complete || f.Place == self.Place ||
                (self.Has(Hero.Aurien) && Fighters.Count==4 && f.Frozen(Round))));
        }

        private void Open(DuelPhase phase)
        {
            Stage = phase;
            Window++;
            Deadline = clock + 15000;
        }
        private void NextRound()
        {
            Actor = 0;
            queueIndex = 0;
            do
            {
                if(ClosePoisonWindow())return;
                var living = Fighters.Where(f=>!f.HP.Empty).Select(f=>f.Seat).ToArray();
                Round++;CountRound();
                var eligible=living.Where(i=>!Fighters[i-1].Frozen(Round)).ToArray();
                contest=RoundContest(living,eligible);
                foreach(int i in living.Except(eligible)) Log($"P{i} 静止，跳过行动资格争夺");
                if(eligible.Length>0) break;
                Log("全员静止，跳过本回合");
            } while(true);
            if (contest.Stage == Phase.Complete) AdvanceQueue();
            else Open(DuelPhase.Draw);
        }

        public bool Submitted(int seat) => pending.ContainsKey(seat);
        public bool CanAttack => Targets().Any();

        public void Tick(long now)
        {
            if (now < clock) throw new ArgumentOutOfRangeException(nameof(now));
            clock = now;
            if (now < Deadline || Stage == DuelPhase.Finished) return;
            if (Stage == DuelPhase.Draw || Stage == DuelPhase.Judge) Resolve();
            else { if(totals!=null)totals[Actor-1].ActionTimeout++;Log($"P{Actor} 行动超时"); AdvanceQueue(); }
        }

        public bool Submit(int window, int seat, Hand hand, long now)
        {
            Tick(now);
            if ((Stage != DuelPhase.Draw && Stage != DuelPhase.Judge) || window != Window || !Participants.Contains(seat)
                || hand < Hand.Rock || hand > Hand.Scissors || Submitted(seat)) return false;
            pending.Add(seat, hand);
            if (pending.Count == Participants.Count) Resolve();
            return true;
        }

        private void Resolve()
        {
            var input = new Dictionary<int, Hand>();
            foreach (var seat in Participants)
                input.Add(seat, pending.TryGetValue(seat, out var hand) ? hand : Hand.Timeout);
            pending.Clear();CountReveal(input);
            LastReveal = new System.Collections.ObjectModel.ReadOnlyDictionary<int, Hand>(input);
            string purpose=Stage==DuelPhase.Judge ? "技能判定" : contest.Stage==Phase.Order ? "排序" : "资格";
            Log(purpose+"　"+string.Join("　",input.Select(x=>"P"+x.Key+" "+new[]{"超时","石头","布","剪刀"}[(int)x.Value])));
            if (Stage == DuelPhase.Judge) { ResolveJudgment(); return; }
            ProgressContest(input);
            if (contest.Stage != Phase.Complete) Open(DuelPhase.Draw);
            else AdvanceQueue();
        }

        private void AdvanceQueue()
        {
            if(Actor==0){CountAwards();AwardFortune();}
            if(Actor!=0 && Fighters[Actor-1].Grace(Round))
            {
                var actor=Fighters[Actor-1];
                int source=actor.PoisonSource;
                PoisonDamage(actor,false);
                if(CheckOutcome(source))return;
            }
            while (queueIndex < contest.Qualified.Count)
            {
                int next = contest.Qualified[queueIndex++];
                if (Fighters[next - 1].HP.Empty) continue;
                Actor = next;
                var actor=Fighters[Actor-1];
                actor.ProtectedAfterFreeze=false;
                if(actor.Poisoned && Round>actor.PoisonRound)actor.HadDetoxTurn=true;
                Log($"P{Actor} 获得行动机会");
                Open(DuelPhase.Act);CountTurn();
                return;
            }
            NextRound();
        }

        public bool Act(int window, int seat, Move move, long now,
                        int targetSeat = 0, Location? destination = null)
        {
            Tick(now);
            if (Stage != DuelPhase.Act || window != Window || seat != Actor) return false;
            var self = Fighters[seat - 1];
            bool breath=self.Form==Form.Complete;
            bool ok=Execute(self,seat,move,targetSeat,destination);
            if(ok&&totals!=null)CountMove(self,move,breath,targetSeat);
            return ok;
        }
        private bool Execute(Fighter self,int seat,Move move,int targetSeat,Location? destination)
        {
            switch (move)
            {
                case Move.Poison: return BeginPoison(self,targetSeat);
                case Move.Detox:
                    if(!CanDetox || (targetSeat!=0 && targetSeat!=seat))return false;
                    int source=self.PoisonSource;
                    PoisonDamage(self,true);
                    if(CheckOutcome(source))return true;
                    break;
                case Move.Copy: return BeginCopy(self,targetSeat);
                case Move.Silence: return BeginSilence(self,targetSeat);
                case Move.Pull:
                    if(!CanPull) return false;
                    Pull(self);
                    break;
                case Move.Transform:
                    if (!CanTransform) return false;
                    Log($"P{seat} 发动变身");
                    BeginTransform(self);
                    return true;
                case Move.Travel:
                    if (!destination.HasValue && Fighters.Count == 2)
                        destination = Neighbors(self.Place).Single();
                    if (!destination.HasValue || !Neighbors(self.Place).Contains(destination.Value)) return false;
                    self.Place = destination.Value;
                    Log($"P{seat} 移动至 {self.Place}");
                    break;
                case Move.End: Log($"P{seat} 结束行动"); break;
                case Move.Attack:
                    if (targetSeat == 0 && Fighters.Count == 2) targetSeat = 3 - seat;
                    var target = Targets().FirstOrDefault(f => f.Seat == targetSeat);
                    if (target == null) return false;
                    if (self.Form == Form.Complete)
                    {
                        Log($"P{seat} 发动龙息，首个目标 P{target.Seat}");
                        BeginBreath(self, target.Seat);
                        return true;
                    }
                    if (DealHit(target)) return true;
                    break;
                default: return false;
            }
            AdvanceQueue();
            return true;
        }
    }
}
