using System;

namespace StarGate.Proposals.FrameStats
{
    public struct FrameStatsSummary
    {
        public readonly int Count;
        public readonly double P50Ms;
        public readonly double P95Ms;
        public readonly double P99Ms;
        public readonly double MaxMs;
        public readonly double OverThresholdRatio;

        public FrameStatsSummary(int count, double p50Ms, double p95Ms, double p99Ms, double maxMs, double overThresholdRatio)
        {
            Count = count;
            P50Ms = p50Ms;
            P95Ms = p95Ms;
            P99Ms = p99Ms;
            MaxMs = maxMs;
            OverThresholdRatio = overThresholdRatio;
        }
    }

    public sealed class FrameStats
    {
        public const int DefaultCapacity = 300;
        public const int MaxCapacity = 100000;
        public const double DefaultThresholdMs = 22.0;

        private readonly double[] samples;
        private readonly double[] scratch;
        private readonly double thresholdMs;
        private int writeIndex;
        private int count;

        public FrameStats(int capacity, double thresholdMs)
        {
            if (capacity < 1 || capacity > MaxCapacity)
            {
                throw new ArgumentOutOfRangeException("capacity");
            }
            if (double.IsNaN(thresholdMs) || double.IsInfinity(thresholdMs) || thresholdMs < 0.0)
            {
                throw new ArgumentOutOfRangeException("thresholdMs");
            }
            samples = new double[capacity];
            scratch = new double[capacity];
            this.thresholdMs = thresholdMs;
        }

        public int Capacity { get { return samples.Length; } }
        public int Count { get { return count; } }
        public double ThresholdMs { get { return thresholdMs; } }

        public bool TryRecord(double frameTimeMs)
        {
            if (double.IsNaN(frameTimeMs) || double.IsInfinity(frameTimeMs) || frameTimeMs < 0.0)
            {
                return false;
            }
            samples[writeIndex] = frameTimeMs;
            writeIndex = (writeIndex + 1) % samples.Length;
            if (count < samples.Length)
            {
                count++;
            }
            return true;
        }

        public void Clear()
        {
            writeIndex = 0;
            count = 0;
        }

        public FrameStatsSummary GetSummary()
        {
            if (count == 0)
            {
                return new FrameStatsSummary(0, 0.0, 0.0, 0.0, 0.0, 0.0);
            }
            Array.Copy(samples, 0, scratch, 0, count);
            Array.Sort(scratch, 0, count);
            int overCount = 0;
            for (int i = 0; i < count; i++)
            {
                if (scratch[i] > thresholdMs)
                {
                    overCount++;
                }
            }
            return new FrameStatsSummary(
                count,
                Percentile(scratch, count, 0.50),
                Percentile(scratch, count, 0.95),
                Percentile(scratch, count, 0.99),
                scratch[count - 1],
                (double)overCount / count);
        }

        private static double Percentile(double[] sorted, int length, double p)
        {
            int index = (int)Math.Ceiling(p * length) - 1;
            if (index < 0) { index = 0; }
            if (index >= length) { index = length - 1; }
            return sorted[index];
        }
    }
}
