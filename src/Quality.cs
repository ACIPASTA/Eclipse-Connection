using System;
using System.Collections.Generic;

namespace EclipseConnection
{
    internal sealed class TargetStats
    {
        const double SpikeFloor = 20;
        const double SpikeShare = 0.5;

        public int Sent;
        public int Lost;
        public double Avg = -1;
        public double Mid = -1;
        public int Min = -1;
        public int Max = -1;
        public double Jitter;
        public double Unsteady;

        public double Loss
        {
            get { return Sent > 0 ? Lost * 100.0 / Sent : 0; }
        }

        public int Replies
        {
            get { return Sent - Lost; }
        }

        public static TargetStats From(IList<int> samples, int before)
        {
            TargetStats s = new TargetStats();
            List<int> good = new List<int>();
            double moves = 0;
            int steps = 0;
            double sum = 0;
            int previous = before;
            foreach (int v in samples)
            {
                if (v == LatencyProbe.None) continue;
                s.Sent++;
                if (v < 0)
                {
                    s.Lost++;
                    continue;
                }
                good.Add(v);
                sum += v;
                if (s.Min < 0 || v < s.Min) s.Min = v;
                if (v > s.Max) s.Max = v;
                if (previous >= 0)
                {
                    moves += Math.Abs(v - previous);
                    steps++;
                }
                previous = v;
            }
            if (good.Count == 0) return s;
            s.Avg = sum / good.Count;
            s.Jitter = steps > 0 ? moves / steps : 0;
            good.Sort();
            double middle = good[good.Count / 2];
            s.Mid = middle;
            double limit = Math.Max(SpikeFloor, middle * SpikeShare);
            int spikes = 0;
            foreach (int v in good)
            {
                if (Math.Abs(v - middle) > limit) spikes++;
            }
            s.Unsteady = spikes * 100.0 / good.Count;
            return s;
        }
    }

    internal sealed class LineStats
    {
        const double DeadLoss = 50;
        const double HealthyLoss = 10;

        public int Reference = -1;
        public double Avg = -1;
        public double Mid = -1;
        public int Min = -1;
        public int Max = -1;
        public double Jitter;
        public double Unsteady;
        public int Sent;
        public int Lost;

        public double Loss
        {
            get { return Sent > 0 ? Lost * 100.0 / Sent : 0; }
        }

        public static LineStats From(IList<TargetStats> targets, IList<bool> line)
        {
            LineStats s = new LineStats();
            bool healthy = false;
            for (int i = 0; i < targets.Count; i++)
            {
                if (line[i] && targets[i].Sent > 0 && targets[i].Loss < HealthyLoss) healthy = true;
            }
            for (int i = 0; i < targets.Count; i++)
            {
                TargetStats t = targets[i];
                if (!line[i] || t.Sent == 0 || (healthy && t.Loss >= DeadLoss)) continue;
                s.Sent += t.Sent;
                s.Lost += t.Lost;
                if (t.Replies == 0 || (s.Reference >= 0 && t.Avg >= s.Avg)) continue;
                s.Reference = i;
                s.Avg = t.Avg;
                s.Mid = t.Mid;
                s.Min = t.Min;
                s.Max = t.Max;
                s.Jitter = t.Jitter;
                s.Unsteady = t.Unsteady;
            }
            return s;
        }
    }

    internal sealed class Quality
    {
        public const int Excellent = 85;
        public const int Good = 70;
        public const int Fair = 50;

        public const int LatencyPoints = 25;
        public const int JitterPoints = 20;
        public const int LossPoints = 35;
        public const int SteadyPoints = 10;
        public const int CutPoints = 5;

        public double Latency;
        public double Jitter;
        public double Loss;
        public double Steady;
        public double Cuts;

        public int Score
        {
            get { return (int)Math.Round(Math.Max(0, 100 - Latency - Jitter - Loss - Steady - Cuts)); }
        }

        static double Ramp(double value, double from, double to, double points)
        {
            if (value <= from) return 0;
            return value >= to ? points : points * (value - from) / (to - from);
        }

        public static Quality Of(double avg, double jitter, double loss, double unsteady, int cuts, double offlineShare)
        {
            Quality q = new Quality();
            if (avg >= 0)
            {
                q.Latency = Ramp(avg, 40, 250, LatencyPoints);
                q.Jitter = Ramp(jitter, 5, 60, JitterPoints);
                q.Steady = Ramp(unsteady, 5, 30, SteadyPoints);
            }
            q.Loss = Ramp(loss, 0, 10, LossPoints);
            q.Cuts = Math.Min(100, cuts * CutPoints + 100 * Math.Max(0, Math.Min(1, offlineShare)));
            return q;
        }

        public static int Level(double score)
        {
            return score >= Excellent ? 3 : score >= Good ? 2 : score >= Fair ? 1 : 0;
        }
    }
}
