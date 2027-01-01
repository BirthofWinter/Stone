using System;

namespace FateInHand.Core
{
    public sealed partial class Duel
    {
        public const int StandardFavor = 5;
        public bool SilenceFirst { get; private set; }

        public static Duel Standard(Random rng, params Hero[] roster)
        {
            var match=Trial(rng,roster,false,true,false);
            match.KeepWeakHealth=true;
            return match;
        }

        // The three flags are only exposed to the test assembly for paired comparisons.
        internal static Duel Trial(Random rng, Hero[] roster, bool dragon, bool mage, bool slime)
        {
            var match=WithFavor(rng,StandardFavor,roster);
            if(dragon) match.WeakPower=new Health(1,1);
            match.SilenceFirst=mage && roster.Length==2;
            if(slime)
                foreach(var fighter in match.Fighters)
                    if(fighter.Hero==Hero.Mimic)
                    {
                        fighter.MaxHP=3;
                        fighter.HP=new Health(3,1);
                    }
            return match;
        }
    }
}
