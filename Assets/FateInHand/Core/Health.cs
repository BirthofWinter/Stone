using System;
using System.Numerics;

namespace FateInHand.Core
{
    public sealed class Health
    {
        public BigInteger Numerator { get; }
        public BigInteger Denominator { get; }
        public bool Empty => Numerator.IsZero;
        public bool Critical => !Empty && Numerator <= Denominator;

        public Health(BigInteger n, BigInteger d)
        {
            if (d.Sign <= 0 || n.Sign < 0) throw new ArgumentOutOfRangeException();
            var factor = BigInteger.GreatestCommonDivisor(n, d);
            Numerator = n / factor;
            Denominator = d / factor;
        }
        public Health Half() => new Health(Numerator, Denominator * 2);
        public Health Damage(Health hit)
        {
            var left = Numerator * hit.Denominator - hit.Numerator * Denominator;
            return new Health(BigInteger.Max(0, left), Denominator * hit.Denominator);
        }
        public override string ToString() => Denominator.IsOne ? Numerator.ToString() :
            Numerator + "/" + Denominator;
    }
}
