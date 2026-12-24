using System;
using SlidingRank.FastOps;

namespace QuantCore.Net.Risk
{
    public static class FactorModelPnlFast
    {
        /// <summary>
        /// Fast factor-model PnL approximation (float fast path using SlidingRank SIMD):
        /// pnl[i] = notional[i] * dot(exposureRow[i],factorReturns)
        ///
        /// exposures:EmbeddingMatrix of float (Count=positions,Dim=factors)
        /// factorReturns:float factors length=Dim
        /// notionals:float positions length=Count
        /// outPnl:float length=Count
        ///
        /// Zero allocations.
        /// </summary>
        public static void ComputePnL(
        in EmbeddingMatrix exposures,
        ReadOnlySpan<float> factorReturns,
        ReadOnlySpan<float> notionals,
        Span<float> outPnl)
        {
            int n = exposures.Count;
            int d = exposures.Dim;

            if (factorReturns.Length != d) throw new ArgumentException("factorReturns dim mismatch");
            if (notionals.Length != n) throw new ArgumentException("notionals length mismatch");
            if (outPnl.Length < n) throw new ArgumentException("outPnl too small");

            var data = exposures.Data;

            for (int i = 0; i < n; i++)
            {
                float dot = SimdFloatMath.Dot(data, i * d, factorReturns, 0, d);
                outPnl[i] = notionals[i] * dot;
            }
        }
    }
}
