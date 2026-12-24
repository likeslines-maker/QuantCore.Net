using System;
using QuantCore.Net.Math;

namespace QuantCore.Net.Pricing
{
    public readonly record struct Greeks(
    double Delta,
    double Gamma,
    double Vega,
    double Theta,
    double Rho);

    public static class BlackScholes
    {
        /// <summary>
        /// Black-Scholes-Merton European option price (with continuous dividend yield q).
        /// Inputs must be in consistent units (e.g. r per year,t in years).
        /// </summary>
        public static double Price(
        OptionType type,
        double s,// spot
        double k,// strike
        double r,// risk-free rate
        double q,// dividend yield
        double sigma,// vol
        double t) // time to maturity
        {
            if (t <= 0) return Intrinsic(type, s, k);
            if (sigma <= 0) return DiscountedIntrinsic(type, s, k, r, q, t);

            double sqrtT = System.Math.Sqrt(t);
            double vsqrt = sigma * sqrtT;

            // Forward-adjusted d1/d2
            double lnSK = System.Math.Log(s / k);
            double mu = (r - q + 0.5 * sigma * sigma) *t;
            double d1 = (lnSK + mu) / vsqrt;
            double d2 = d1 - vsqrt;

            double dfR = System.Math.Exp(-r * t);
            double dfQ = System.Math.Exp(-q * t);

            if (type == OptionType.Call)
            {
                return s * dfQ * NormalDist.Cdf(d1) - k * dfR * NormalDist.Cdf(d2);
            }
            else
            {
                return k * dfR * NormalDist.Cdf(-d2) - s * dfQ * NormalDist.Cdf(-d1);
            }
        }

        /// <summary>
        /// Greeks for European option (BSM with q).
        /// Vega is per 1.0 vol (not per 1%).
        /// Theta is per year.
        /// Rho is per 1.0 rate (not per 1%).
        /// </summary>
        public static Greeks ComputeGreeks(
        OptionType type,
        double s, double k, double r, double q, double sigma, double t)
        {
            if (t <= 0 || sigma <= 0)
            {
                // Degenerate limit:provide safe values (no NaN)
                // Delta becomes step-like; for practical use,return intrinsic sensitivity approximation.
                double delta1 = type == OptionType.Call ? (s > k ? 1.0 : 0.0) : (s < k ? -1.0 : 0.0);
                return new Greeks(delta1, 0, 0, 0, 0);
            }

            double sqrtT = System.Math.Sqrt(t);
            double vsqrt = sigma * sqrtT;

            double lnSK = System.Math.Log(s / k);
            double mu = (r - q + 0.5 * sigma * sigma) *t;
            double d1 = (lnSK + mu) / vsqrt;
            double d2 = d1 - vsqrt;

            double dfR = System.Math.Exp(-r * t);
            double dfQ = System.Math.Exp(-q * t);

            double nd1 = NormalDist.Pdf(d1);
            double Nd1 = NormalDist.Cdf(type == OptionType.Call ? d1 : -d1);
            double Nd2 = NormalDist.Cdf(type == OptionType.Call ? d2 : -d2);

            // Delta
            double delta;
            if (type == OptionType.Call) delta = dfQ * NormalDist.Cdf(d1);
            else delta = dfQ * (NormalDist.Cdf(d1) - 1.0);

            // Gamma
            double gamma = (dfQ * nd1) / (s * vsqrt);

            // Vega
            double vega = s * dfQ * nd1 *sqrtT;

            // Theta
            // θ = - (S e^{-qT} n(d1) σ)/(2√T) -/+ q S e^{-qT} N(±d1) +/- r K e^{-rT} N(±d2)
            double thetaCommon = -(s * dfQ * nd1 * sigma) / (2.0 * sqrtT);
            double theta;
            if (type == OptionType.Call)
            {
                theta = thetaCommon - q * s * dfQ * NormalDist.Cdf(d1) - r * k * dfR * NormalDist.Cdf(d2);
            }
            else
            {
                theta = thetaCommon + q * s * dfQ * NormalDist.Cdf(-d1) + r * k * dfR * NormalDist.Cdf(-d2);
            }

            // Rho
            double rho;
            if (type == OptionType.Call) rho = k * t * dfR *NormalDist.Cdf(d2);
 else rho = -k * t * dfR *NormalDist.Cdf(-d2);

            return new Greeks(delta, gamma, vega, theta, rho);
        }

        /// <summary>
        /// Batch price:inputs are arrays/spans; output must be preallocated.
        /// Zero allocations.
        /// </summary>
        public static void PriceBatch(
        OptionType type,
        ReadOnlySpan<double> s,
        ReadOnlySpan<double> k,
        ReadOnlySpan<double> r,
        ReadOnlySpan<double> q,
        ReadOnlySpan<double> sigma,
        ReadOnlySpan<double> t,
        Span<double> outPrice)
        {
            int n = s.Length;
            if (k.Length != n || r.Length != n || q.Length != n || sigma.Length != n || t.Length != n)
                throw new ArgumentException("Input spans must have equal length.");
            if (outPrice.Length < n) throw new ArgumentException("outPrice too small.");

            for (int i = 0; i < n; i++)
                outPrice[i] = Price(type, s[i], k[i], r[i], q[i], sigma[i], t[i]);
        }

        /// <summary>
        /// Batch greeks:outputs must be preallocated.
        /// </summary>
        public static void GreeksBatch(
        OptionType type,
        ReadOnlySpan<double> s,
        ReadOnlySpan<double> k,
        ReadOnlySpan<double> r,
        ReadOnlySpan<double> q,
        ReadOnlySpan<double> sigma,
        ReadOnlySpan<double> t,
        Span<Greeks> outGreeks)
        {
            int n = s.Length;
            if (k.Length != n || r.Length != n || q.Length != n || sigma.Length != n || t.Length != n)
                throw new ArgumentException("Input spans must have equal length.");
            if (outGreeks.Length < n) throw new ArgumentException("outGreeks too small.");

            for (int i = 0; i < n; i++)
                outGreeks[i] = ComputeGreeks(type, s[i], k[i], r[i], q[i], sigma[i], t[i]);
        }

        private static double Intrinsic(OptionType type, double s, double k)
        => type == OptionType.Call ? System.Math.Max(0.0, s - k) : System.Math.Max(0.0, k - s);

        private static double DiscountedIntrinsic(OptionType type, double s, double k, double r, double q, double t)
        {
            // If sigma==0:price equals discounted intrinsic of forward-like payoff approximation.
            double dfR = System.Math.Exp(-r * t);
            double dfQ = System.Math.Exp(-q * t);

            // forward price = s*dfQ/dfR (under q)
            double f = s * dfQ / dfR;

            double intrinsicF = type == OptionType.Call ? System.Math.Max(0.0, f - k) : System.Math.Max(0.0, k - f);
            return dfR * intrinsicF;
        }
    }
}
