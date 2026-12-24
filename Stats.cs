using System;

namespace QuantCore.Net.TimeSeries
{
    public readonly record struct Moments(double Mean, double Variance, double Skewness, double Kurtosis);

    public static class Stats
    {
        /// <summary>
        /// Numerically stable one-pass moments (Welford/online extensions).
        /// Returns population variance (divide by N). For sample variance,adjust outside.
        /// </summary>
        public static Moments ComputeMoments(ReadOnlySpan<double> x)
        {
            int n = x.Length;
            if (n == 0) throw new ArgumentOutOfRangeException(nameof(x));

            double mean = 0, m2 = 0, m3 = 0, m4 = 0;
            int k = 0;

            for (int i = 0; i < n; i++)
            {
                double xi = x[i];
                int k1 = k;
                k++;

                double delta = xi - mean;
                double deltaN = delta / k;
                double deltaN2 = deltaN * deltaN;
                double term1 = delta * deltaN * k1;

                mean += deltaN;

                m4 += term1 * deltaN2*(k * k - 3 * k + 3) + 6 * deltaN2* m2 -4 * deltaN* m3;
                m3 += term1 * deltaN*(k - 2) - 3 * deltaN *m2;
                m2 += term1;
            }

            double variance = m2 / n;
            double skew = (variance > 0) ? (System.Math.Sqrt((double)n) * m3 / System.Math.Pow(m2, 1.5)) : 0.0;
            double kurt = (variance > 0) ? ((double)n * m4 / (m2 * m2)) :0.0;

            return new Moments(mean, variance, skew, kurt);
        }

        public static double Mean(ReadOnlySpan<double> x)
        {
            if (x.Length == 0) throw new ArgumentOutOfRangeException(nameof(x));
            double s = 0;
            for (int i = 0; i < x.Length; i++) s += x[i];
            return s / x.Length;
        }
    }
}
