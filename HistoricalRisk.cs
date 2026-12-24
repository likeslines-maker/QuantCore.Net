using System;
using System.Buffers;

namespace QuantCore.Net.Risk
{
    public static class HistoricalRisk
    {
        /// <summary>
        /// Historical VaR at alpha (e.g. 0.99).
        /// Expects PnL where negative values are losses.
        /// In-place:reorders pnl (uses selection).
        /// Returns VaR as positive number (loss magnitude).
        /// Zero allocations.
        /// </summary>
        public static double ValueAtRiskInPlace(Span<double> pnl, double alpha)
        {
            if ((uint)pnl.Length == 0) throw new ArgumentOutOfRangeException(nameof(pnl));
            if (!(alpha > 0 && alpha < 1)) throw new ArgumentOutOfRangeException(nameof(alpha));

            int n = pnl.Length;
            int idx = QuantileIndex(n, alpha); // left tail
            double q = QuickSelect(pnl, idx);
            return q < 0 ? -q : 0.0;
        }

        /// <summary>
        /// Expected Shortfall (CVaR) at alpha (e.g. 0.99).
        /// In-place:reorders pnl.
        /// Returns ES as positive number (expected loss beyond VaR).
        /// </summary>
        public static double ExpectedShortfallInPlace(Span<double> pnl, double alpha)
        {
            if ((uint)pnl.Length == 0) throw new ArgumentOutOfRangeException(nameof(pnl));
            if (!(alpha > 0 && alpha < 1)) throw new ArgumentOutOfRangeException(nameof(alpha));

            int n = pnl.Length;
            int idx = QuantileIndex(n, alpha);
            double varQ = QuickSelect(pnl, idx);

            double sum = 0.0;
            int cnt = 0;
            for (int i = 0; i < n; i++)
            {
                if (pnl[i] <= varQ)
                {
                    sum += pnl[i];
                    cnt++;
                }
            }

            if (cnt == 0) return 0.0;
            double es = sum / cnt; // negative
            return es < 0 ? -es : 0.0;
        }

        /// <summary>
        /// Non-mutating overload:uses ArrayPool buffer (alloc-free on steady state).
        /// </summary>
        public static double ValueAtRisk(ReadOnlySpan<double> pnl, double alpha)
        {
            if ((uint)pnl.Length == 0) throw new ArgumentOutOfRangeException(nameof(pnl));
            double[] buf = ArrayPool<double>.Shared.Rent(pnl.Length);
            try
            {
                pnl.CopyTo(buf);
                return ValueAtRiskInPlace(buf.AsSpan(0, pnl.Length), alpha);
            }
            finally
            {
                ArrayPool<double>.Shared.Return(buf, clearArray: false);
            }
        }

        public static double ExpectedShortfall(ReadOnlySpan<double> pnl, double alpha)
        {
            if ((uint)pnl.Length == 0) throw new ArgumentOutOfRangeException(nameof(pnl));
            double[] buf = ArrayPool<double>.Shared.Rent(pnl.Length);
            try
            {
                pnl.CopyTo(buf);
                return ExpectedShortfallInPlace(buf.AsSpan(0, pnl.Length), alpha);
            }
            finally
            {
                ArrayPool<double>.Shared.Return(buf, clearArray: false);
            }
        }

        private static int QuantileIndex(int n, double alpha)
        {
            // left-tail index for losses:(1-alpha) quantile
            // e.g. alpha=0.99 => p=0.01
            double p = 1.0 - alpha;
            int idx = (int)System.Math.Floor(p * (n - 1));
            if (idx < 0) idx = 0;
            if (idx >= n) idx = n - 1;
            return idx;
        }

        // Quickselect (Hoare selection),average O(n),in-place
        private static double QuickSelect(Span<double> a, int k)
        {
            int left = 0;
            int right = a.Length - 1;

            while (true)
            {
                if (left == right) return a[left];

                int pivotIndex = Partition(a, left, right);
                if (k == pivotIndex) return a[k];
                if (k < pivotIndex) right = pivotIndex - 1;
                else left = pivotIndex + 1;
            }
        }

        private static int Partition(Span<double> a, int left, int right)
        {
            // median-of-three pivot to reduce worst-case on sorted inputs
            int mid = left + ((right - left) >> 1);
            double x = Median3(a[left], a[mid], a[right]);

            // move pivot to right (find an occurrence)
            int pivotIdx = right;
            if (a[left] == x) pivotIdx = left;
            else if (a[mid] == x) pivotIdx = mid;

            Swap(a, pivotIdx, right);
            double pivot = a[right];

            int store = left;
            for (int i = left; i < right; i++)
            {
                if (a[i] < pivot)
                {
                    Swap(a, store, i);
                    store++;
                }
            }
            Swap(a, store, right);
            return store;
        }

        private static double Median3(double a, double b, double c)
        {
            if (a > b) (a, b) = (b, a);
            if (b > c) (b, c) = (c, b);
            if (a > b) (a, b) = (b, a);
            return b;
        }

        private static void Swap(Span<double> a, int i, int j)
        {
            if (i == j) return;
            (a[i], a[j]) = (a[j], a[i]);
        }
    }
}
