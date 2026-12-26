using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace EclipseConnection
{
    internal sealed class NearResult
    {
        public DohProvider Provider;
        public double[] Times;
        public int Answers;
        public double Average;
        public double Lookup;

        public double Score
        {
            get { return Average * NearDns.RoundTrips + Lookup; }
        }
    }

    internal static class NearDns
    {
        public const int Unreachable = 400;
        public const int RoundTrips = 3;
        const int QueryLimit = 2500;
        const int ConnectLimit = 1000;
        const double ClearGain = 0.8;
        const double SmallestGain = 10;

        public static readonly string[] Names =
        {
            "cdn.myanimelist.net",
            "i.pinimg.com",
            "steamcdn-a.akamaihd.net",
            "i.scdn.co",
            "m.media-amazon.com",
            "pbs.twimg.com",
            "assets.msn.com",
            "cdn1.epicgames.com",
            "static.crunchyroll.com",
            "tr.rbxcdn.com"
        };

        static async Task<double> Touch(IPAddress address)
        {
            using (TcpClient tcp = new TcpClient(address.AddressFamily))
            {
                Stopwatch sw = Stopwatch.StartNew();
                Task connect = tcp.ConnectAsync(address, 443);
                Task first = await Task.WhenAny(connect, Task.Delay(ConnectLimit)).ConfigureAwait(false);
                if (first != connect)
                {
                    Task quiet = connect.ContinueWith(delegate(Task t) { GC.KeepAlive(t.Exception); }, TaskContinuationOptions.OnlyOnFaulted);
                    return -1;
                }
                try
                {
                    await connect.ConfigureAwait(false);
                    return sw.Elapsed.TotalMilliseconds;
                }
                catch (Exception)
                {
                    return -1;
                }
            }
        }

        static async Task<double> Ask(DohClient doh, string name)
        {
            Stopwatch sw = Stopwatch.StartNew();
            byte[] r = await doh.QueryAsync(DnsMsg.BuildQuery(name, 1), QueryLimit, false).ConfigureAwait(false);
            return DnsMsg.Good(r) ? sw.Elapsed.TotalMilliseconds : Unreachable;
        }

        static async Task<double> Distance(DohClient doh, string name)
        {
            List<IPAddress> list = DnsMsg.Addresses(await doh.QueryAsync(DnsMsg.BuildQuery(name, 1), QueryLimit, false).ConfigureAwait(false), 1);
            if (list.Count == 0) return -1;
            double best = await Touch(list[0]).ConfigureAwait(false);
            double again = await Touch(list[0]).ConfigureAwait(false);
            if (best < 0) return again;
            return again < 0 ? best : Math.Min(best, again);
        }

        static async Task<NearResult> Measure(DohProvider provider, string[] names)
        {
            NearResult r = new NearResult();
            r.Provider = provider;
            using (DohClient doh = new DohClient(new List<DohProvider> { provider }))
            {
                Task<double>[] work = new Task<double>[names.Length];
                for (int i = 0; i < names.Length; i++) work[i] = Distance(doh, names[i]);
                r.Times = await Task.WhenAll(work).ConfigureAwait(false);
                r.Lookup = Math.Min(await Ask(doh, names[0]).ConfigureAwait(false), await Ask(doh, names[1]).ConfigureAwait(false));
            }
            double sum = 0;
            foreach (double t in r.Times)
            {
                if (t >= 0) r.Answers++;
                sum += t >= 0 ? Math.Min(t, Unreachable) : Unreachable;
            }
            r.Average = sum / names.Length;
            return r;
        }

        public static NearResult[] MeasureAll()
        {
            Task<NearResult>[] work = new Task<NearResult>[DohProvider.All.Length];
            for (int i = 0; i < work.Length; i++) work[i] = Measure(DohProvider.All[i], Names);
            return Task.WhenAll(work).GetAwaiter().GetResult();
        }

        public static NearResult Choose(NearResult[] all, string preferred)
        {
            NearResult own = null;
            double best = double.MaxValue;
            foreach (NearResult r in all)
            {
                if (r.Provider.Id == preferred) own = r;
                if (Reliable(r)) best = Math.Min(best, r.Score);
            }
            if (best == double.MaxValue) return own;
            if (own != null && Reliable(own) && !Gains(own.Score, best)) return own;
            foreach (NearResult r in all)
            {
                if (r != own && Reliable(r) && !Gains(r.Score, best)) return r;
            }
            return own;
        }

        static bool Reliable(NearResult r)
        {
            return r.Answers * 10 >= r.Times.Length * 8;
        }

        static bool Gains(double from, double to)
        {
            return to <= from * ClearGain && from - to >= SmallestGain;
        }

        public static string Pick(string preferred)
        {
            try
            {
                NearResult r = Choose(MeasureAll(), preferred);
                return r == null || r.Provider.Id == preferred ? "" : r.Provider.Id;
            }
            catch (Exception)
            {
                return "";
            }
        }
    }
}
