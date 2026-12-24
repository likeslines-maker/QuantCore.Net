using System;

namespace QuantCore.Net.MonteCarlo
{
    /// <summary>
    /// Minimal deterministic RNG (xorshift128+).
    /// Suitable for reproducible Monte Carlo.
    /// </summary>
    public struct XorShift128Plus
    {
        private ulong _s0, _s1;

        public XorShift128Plus(ulong seed)
        {
            // SplitMix64 seeding
            _s0 = SplitMix64(ref seed);
            _s1 = SplitMix64(ref seed);
            if (_s0 == 0 && _s1 == 0) _s1 = 1;
        }

        public ulong NextU64()
        {
            ulong s1 = _s0;
            ulong s0 = _s1;
            _s0 = s0;
            s1 ^= s1 << 23;
            _s1 = s1 ^ s0 ^ (s1 >> 17) ^ (s0 >> 26);
            return _s1 + s0;
        }

        // Uniform in (0,1)
        public double NextDoubleOpen()
        {
            // 53 bits precision
            ulong u = NextU64();
            return ((u >> 11) + 1) * (1.0 / (1UL << 53)); // (0,1]
        }

        private static ulong SplitMix64(ref ulong x)
        {
            x += 0x9E3779B97F4A7C15UL;
            ulong z = x;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }

    public static class MonteCarloOptionPricing
    {
        /// <summary>
        /// European option price via GBM Monte Carlo with antithetic variates.
        /// Zero allocations,deterministic.
        /// Paths must be even (for antithetic pairing); if odd,we ignore last.
        /// </summary>
        public static double PriceEuropeanGbmAntithetic(
        QuantCore.Net.OptionType type,
        double s, double k, double r, double q, double sigma, double t,
        int paths,
        ulong seed = 12345)
        {
            if (t <= 0) return type == QuantCore.Net.OptionType.Call ? System.Math.Max(0, s - k) : System.Math.Max(0, k - s);
            if (sigma <= 0) return QuantCore.Net.Pricing.BlackScholes.Price(type, s, k, r, q, sigma, t);
            if (paths < 2) throw new ArgumentOutOfRangeException(nameof(paths));

            int n = paths & ~1; // even
            var rng = new XorShift128Plus(seed);

            double drift = (r - q - 0.5 * sigma * sigma) *t;
            double vol = sigma * System.Math.Sqrt(t);
            double df = System.Math.Exp(-r * t);

            double sum = 0.0;

            for (int i = 0; i < n; i += 2)
            {
                // Box-Muller for one normal
                double u1 = rng.NextDoubleOpen();
                double u2 = rng.NextDoubleOpen();
                double rad = System.Math.Sqrt(-2.0 * System.Math.Log(u1));
                double z = rad * System.Math.Cos(2.0 * System.Math.PI * u2);

                double st1 = s * System.Math.Exp(drift + vol * z);
                double st2 = s * System.Math.Exp(drift - vol * z);

                double p1 = Payoff(type, st1, k);
                double p2 = Payoff(type, st2, k);

                sum += (p1 + p2);
            }

            double mean = sum / n;
            return df * mean;
        }

        private static double Payoff(QuantCore.Net.OptionType type, double st, double k)
        => type == QuantCore.Net.OptionType.Call ? System.Math.Max(0.0, st - k) : System.Math.Max(0.0, k - st);
    }
}
