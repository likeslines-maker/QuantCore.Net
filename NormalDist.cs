using System;

namespace QuantCore.Net.Math
{
    /// <summary>
    /// Standard normal distribution utilities (double precision).
    /// CDF uses a widely used rational approximation (Abramowitz-Stegun style).
    /// Deterministic and fast; suitable for Black-Scholes.
    /// </summary>
    public static class NormalDist
    {
        private const double InvSqrt2Pi = 0.3989422804014326779399460599343818684759; // 1/sqrt(2π)

        public static double Pdf(double x)
        => InvSqrt2Pi * System.Math.Exp(-0.5 * x* x);

        /// <summary>
        /// Standard normal CDF Φ(x).
        /// Approximation with good accuracy for option pricing.
        /// </summary>
        public static double Cdf(double x)
        {
            // For stability
            if (x == 0) return 0.5;

            double sign = 1.0;
            if (x < 0) { sign = -1.0; x = -x; }

            // Abramowitz & Stegun approximation (erf-like)
            // Φ(x) = 1 - φ(x) * (a1 t + a2 t^2 + ... + a5 t^5),t = 1/(1+p x)
            const double p = 0.2316419;
            const double a1 = 0.319381530;
            const double a2 = -0.356563782;
            const double a3 = 1.781477937;
            const double a4 = -1.821255978;
            const double a5 = 1.330274429;

            double t = 1.0 / (1.0 + p * x);
            double t2 = t * t;

            double poly = a1 * t
            + a2 * t2 
            + a3 * t2 * t
        +a4 * t2 * t2
        +a5 * t2 * t2 *t;

            double approx = 1.0 - Pdf(x) * poly;

            // restore sign
            return sign > 0 ? approx : (1.0 - approx);
        }
    }
}
