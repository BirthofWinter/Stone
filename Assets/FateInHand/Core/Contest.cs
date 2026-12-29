using System;
using System.Collections.Generic;
using System.Linq;

namespace FateInHand.Core
{
    public enum Hand { Timeout, Rock, Paper, Scissors }
    public enum Phase { Qualify, Order, Complete }

    // One immutable snapshot per reveal. Seat identifiers are stable across draws.
    public sealed class Contest
    {
        public Phase Stage { get; }
        public IReadOnlyList<int> Participants { get; }
        // During Order, Qualified is unordered. Only Complete gives the action queue.
        public IReadOnlyList<int> Qualified { get; }
        public int Slots { get; }

        private Contest(Phase stage, int slots, IEnumerable<int> seats, IEnumerable<int> locked)
        {
            Stage = stage;
            Slots = slots;
            Participants = Array.AsReadOnly(seats.ToArray());
            Qualified = Array.AsReadOnly(locked.ToArray());
        }

        public static Contest Start(params int[] living)
        {
            if (living == null || living.Length < 2 || living.Length > 4 ||
                living.Distinct().Count() != living.Length)
                throw new ArgumentException("Expected 2-4 distinct living seats.");
            return new Contest(Phase.Qualify, living.Length == 4 ? 2 : 1, living, Array.Empty<int>());
        }

        // Capacity depends on survivors, while only eligible seats can roll.
        internal static Contest WithEligible(int[] living, int[] eligible)
        {
            var start = Start(living);
            if (eligible.Length <= start.Slots) return start.Award(eligible);
            return new Contest(Phase.Qualify,start.Slots,eligible,Array.Empty<int>());
        }

        internal static Contest Reserved(int slots,List<int> locked,int[] candidates)
        {
            if(locked.Count<slots && candidates.Length>slots-locked.Count)
                return new Contest(Phase.Qualify,slots,candidates,locked);
            var seats=locked.Concat(candidates.Take(slots-locked.Count)).ToArray();
            return seats.Length==2 ? new Contest(Phase.Order,slots,seats,seats) :
                new Contest(Phase.Complete,slots,Array.Empty<int>(),seats);
        }
        internal Contest RollOrder() => new Contest(Phase.Order,Slots,Qualified,Qualified);

        private Contest Finish(IEnumerable<int> queue)
        {
            return new Contest(Phase.Complete, Slots, Array.Empty<int>(), queue);
        }

        // Caller supplies an explicit timeout only after the submission deadline.
        public Contest Reveal(IReadOnlyDictionary<int, Hand> hands, Random referee = null)
        {
            if (Stage != Phase.Qualify && Stage != Phase.Order)
                throw new InvalidOperationException("No draw is active.");
            if (hands == null || hands.Count != Participants.Count ||
                Participants.Any(s => !hands.ContainsKey(s) || (uint)hands[s] > 3))
                throw new ArgumentException("Supply exactly one valid result per active seat.");

            var active = Participants.Where(s => hands[s] != Hand.Timeout).ToArray();
            if (Stage == Phase.Order && active.Length == 0)
            {
                // The authoritative caller supplies the match RNG and broadcasts the queue.
                if (referee == null) throw new ArgumentNullException(nameof(referee));
                return Finish(referee.Next(2) == 0 ? Qualified : Qualified.Reverse());
            }
            if (Stage == Phase.Order && active.Length == 1)
                return Finish(active.Concat(Qualified.Except(active)));
            if (active.Length == 0) return Finish(Qualified);

            int open = Slots - Qualified.Count;
            if (Stage == Phase.Qualify && active.Length <= open)
                return Award(active);

            var types = active.Select(s => hands[s]).Distinct().ToArray();
            if (types.Length != 2)
                return new Contest(Stage, Slots, active, Qualified);

            var win = Beats(types[0], types[1]) ? types[0] : types[1];
            var winners = active.Where(s => hands[s] == win).ToArray();
            var others = active.Where(s => hands[s] != win).ToArray();
            if (Stage == Phase.Order) return Finish(winners.Concat(others));
            if (winners.Length > open)
                return new Contest(Phase.Qualify, Slots, winners, Qualified);
            if (winners.Length < open)
                return new Contest(Phase.Qualify, Slots, others, Qualified.Concat(winners));
            return Award(winners);
        }

        private Contest Award(int[] seats)
        {
            if (seats.Length == 2)
                return new Contest(Phase.Order, Slots, seats, seats);
            return Finish(Qualified.Concat(seats));
        }

        public static bool Beats(Hand a, Hand b)
        {
            return (a == Hand.Rock && b == Hand.Scissors) ||
                   (a == Hand.Scissors && b == Hand.Paper) ||
                   (a == Hand.Paper && b == Hand.Rock);
        }
    }
}
