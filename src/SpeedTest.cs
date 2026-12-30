using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace EclipseConnection
{
    internal enum SpeedStage
    {
        Idle,
        Ping,
        Download,
        Upload
    }

    internal sealed class SpeedState
    {
        public SpeedStage Stage = SpeedStage.Idle;
        public double Fraction;
        public double Mbps;
        public double Down;
        public double Up;
        public int Ping = -1;
        public int Jitter = -1;
        public string Server = "";

        public SpeedState Copy()
        {
            return (SpeedState)MemberwiseClone();
        }
    }

    internal sealed class SpeedCancelled : Exception
    {
    }

    internal sealed class SpeedLimited : Exception
    {
        public readonly int Minutes;

        public SpeedLimited(int minutes)
        {
            Minutes = minutes;
        }
    }

    internal static class SpeedTest
    {
        public const string Host = "speed.cloudflare.com";
        internal static string Base = "https://" + Host;
        const string Group = "eclipse-speed";
        const int Streams = 8;
        const int StageMs = 8000;
        const int WarmMs = 1200;
        const int DownChunk = 5000000;
        const int UpChunk = 5000000;
        const long DownCap = 250000000;
        const long UpCap = 100000000;

        sealed class Meter
        {
            public long Bytes;
            public long Cap;
            public volatile bool Stop;
            public int Failures;
            public volatile string Error;
            public volatile int Limited = -1;
            public readonly List<HttpWebRequest> Active = new List<HttpWebRequest>();
        }

        static HttpWebRequest Request(string path, string method)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(Base + path);
            req.Method = method;
            req.Proxy = null;
            req.UserAgent = "EclipseConnection/" + Program.Version;
            req.KeepAlive = true;
            req.ConnectionGroupName = Group;
            req.Timeout = 10000;
            req.ReadWriteTimeout = 10000;
            req.AllowAutoRedirect = false;
            req.AutomaticDecompression = DecompressionMethods.None;
            req.ServicePoint.ConnectionLimit = Streams * 2 + 2;
            req.ServicePoint.Expect100Continue = false;
            req.ServicePoint.UseNagleAlgorithm = false;
            return req;
        }

        static string Location()
        {
            using (HttpWebResponse resp = (HttpWebResponse)Request("/__down?bytes=0", "GET").GetResponse())
            {
                string colo = resp.Headers["colo"] ?? "";
                if (colo.Length == 0)
                {
                    string ray = resp.Headers["CF-RAY"] ?? "";
                    int dash = ray.LastIndexOf('-');
                    if (dash >= 0) colo = ray.Substring(dash + 1);
                }
                return colo.Length <= 8 ? colo : "";
            }
        }

        static IPAddress Address()
        {
            IPAddress other = null;
            foreach (IPAddress a in Dns.GetHostAddresses(Host))
            {
                if (a.AddressFamily == AddressFamily.InterNetwork) return a;
                if (other == null) other = a;
            }
            return other;
        }

        static void MeasurePing(SpeedState state, Action<SpeedState> progress, Func<bool> cancelled)
        {
            IPAddress ip = Address();
            if (ip == null) return;
            const int rounds = 12;
            bool tcp = LatencyProbe.Icmp(ip, 1000) < 0;
            List<int> samples = new List<int>();
            for (int i = 0; i < rounds; i++)
            {
                if (cancelled()) throw new SpeedCancelled();
                samples.Add(tcp ? LatencyProbe.Tcp(ip, 443, 1500) : LatencyProbe.Icmp(ip, 1500));
                LatencyStats s = LatencyStats.From(samples);
                state.Ping = s.Ms;
                state.Jitter = s.Jitter;
                state.Fraction = (i + 1) / (double)rounds;
                progress(state.Copy());
                Thread.Sleep(40);
            }
        }

        static void Fail(Meter meter, Exception ex)
        {
            if (meter.Stop) return;
            Interlocked.Increment(ref meter.Failures);
            WebException web = ex as WebException;
            HttpWebResponse resp = web != null ? web.Response as HttpWebResponse : null;
            meter.Error = resp != null ? "HTTP " + (int)resp.StatusCode : ex.Message;
            if (resp != null)
            {
                int code = (int)resp.StatusCode;
                string wait = resp.Headers["Retry-After"];
                resp.Close();
                if (code == 429 || code == 503)
                {
                    meter.Limited = WaitMinutes(wait);
                    return;
                }
            }
            Thread.Sleep(300);
        }

        internal static int WaitMinutes(string header)
        {
            int seconds;
            if (!int.TryParse(header, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out seconds) || seconds <= 0) return 60;
            return Math.Min(1440, (seconds + 59) / 60);
        }

        static int LimitOf(Exception ex)
        {
            WebException web = ex as WebException;
            HttpWebResponse resp = web != null ? web.Response as HttpWebResponse : null;
            if (resp == null || (int)resp.StatusCode != 429 && (int)resp.StatusCode != 503) return -1;
            int minutes = WaitMinutes(resp.Headers["Retry-After"]);
            resp.Close();
            return minutes;
        }

        static bool Enter(Meter meter, HttpWebRequest req)
        {
            lock (meter.Active)
            {
                if (meter.Stop || meter.Limited >= 0 || Interlocked.Read(ref meter.Bytes) >= meter.Cap) return false;
                meter.Active.Add(req);
                return true;
            }
        }

        static void Leave(Meter meter, HttpWebRequest req)
        {
            lock (meter.Active)
            {
                meter.Active.Remove(req);
            }
        }

        static void Download(Meter meter)
        {
            byte[] buffer = new byte[65536];
            while (!meter.Stop && meter.Failures < Streams * 3)
            {
                HttpWebRequest req = Request("/__down?bytes=" + DownChunk, "GET");
                if (!Enter(meter, req)) return;
                try
                {
                    using (WebResponse resp = req.GetResponse())
                    using (Stream s = resp.GetResponseStream())
                    {
                        while (!meter.Stop)
                        {
                            int n = s.Read(buffer, 0, buffer.Length);
                            if (n <= 0) break;
                            Interlocked.Add(ref meter.Bytes, n);
                        }
                        if (meter.Stop) req.Abort();
                    }
                }
                catch (Exception ex)
                {
                    Fail(meter, ex);
                }
                finally
                {
                    Leave(meter, req);
                }
            }
        }

        static void Upload(Meter meter)
        {
            byte[] buffer = new byte[16384];
            new Random().NextBytes(buffer);
            while (!meter.Stop && meter.Failures < Streams * 3)
            {
                HttpWebRequest req = Request("/__up", "POST");
                req.ContentType = "application/octet-stream";
                req.ContentLength = UpChunk;
                req.AllowWriteStreamBuffering = false;
                if (!Enter(meter, req)) return;
                try
                {
                    Stream s = req.GetRequestStream();
                    int left = UpChunk;
                    while (left > 0 && !meter.Stop)
                    {
                        int n = Math.Min(left, buffer.Length);
                        s.Write(buffer, 0, n);
                        left -= n;
                        Interlocked.Add(ref meter.Bytes, n);
                    }
                    if (left > 0)
                    {
                        req.Abort();
                        return;
                    }
                    s.Close();
                    using (WebResponse resp = req.GetResponse())
                    {
                    }
                }
                catch (Exception ex)
                {
                    Fail(meter, ex);
                }
                finally
                {
                    Leave(meter, req);
                }
            }
        }

        internal static double Rate(long bytes, double seconds)
        {
            return seconds <= 0 ? 0 : bytes * 8.0 / seconds / 1000000.0;
        }

        static double Stage(SpeedState state, Action<Meter> body, long cap, Action<SpeedState> progress, Func<bool> cancelled)
        {
            Meter meter = new Meter();
            meter.Cap = cap;
            Thread[] workers = new Thread[Streams];
            for (int i = 0; i < workers.Length; i++)
            {
                workers[i] = new Thread(delegate() { body(meter); });
                workers[i].IsBackground = true;
                workers[i].Name = "eclipse-speed";
                workers[i].Start();
            }
            Stopwatch sw = Stopwatch.StartNew();
            long warmBytes = -1;
            double warmAt = 0;
            long lastBytes = 0;
            double lastAt = 0;
            double shown = 0;
            bool stopped = false;
            try
            {
                while (true)
                {
                    Thread.Sleep(100);
                    double now = sw.Elapsed.TotalMilliseconds;
                    long bytes = Interlocked.Read(ref meter.Bytes);
                    if (cancelled())
                    {
                        stopped = true;
                        break;
                    }
                    if (warmBytes < 0 && (now >= WarmMs || bytes >= cap / 4))
                    {
                        warmBytes = bytes;
                        warmAt = now;
                    }
                    double instant = Rate(bytes - lastBytes, (now - lastAt) / 1000);
                    lastBytes = bytes;
                    lastAt = now;
                    shown = shown <= 0 ? instant : shown * 0.75 + instant * 0.25;
                    state.Mbps = shown;
                    state.Fraction = Math.Min(1, Math.Max(now / StageMs, bytes / (double)cap));
                    progress(state.Copy());
                    if (meter.Limited >= 0 || now >= StageMs || bytes >= cap || meter.Failures >= Streams * 3) break;
                }
            }
            finally
            {
                sw.Stop();
                meter.Stop = true;
                HttpWebRequest[] open;
                lock (meter.Active)
                {
                    open = meter.Active.ToArray();
                }
                foreach (HttpWebRequest r in open)
                {
                    try
                    {
                        r.Abort();
                    }
                    catch (Exception)
                    {
                    }
                }
                foreach (Thread t in workers) t.Join(1500);
            }
            if (stopped) throw new SpeedCancelled();
            if (meter.Limited >= 0 && (warmBytes < 0 || lastAt - warmAt < 1000)) throw new SpeedLimited(meter.Limited);
            if (lastBytes == 0) throw new IOException(meter.Error ?? Lang.T("speed.nodata"));
            return warmBytes >= 0 && lastAt - warmAt >= 300 && lastBytes > warmBytes ? Rate(lastBytes - warmBytes, (lastAt - warmAt) / 1000) : Rate(lastBytes, lastAt / 1000);
        }

        public static SpeedRecord Run(bool protectedNow, Action<SpeedState> progress, Func<bool> cancelled)
        {
            SpeedState state = new SpeedState();
            try
            {
                state.Stage = SpeedStage.Ping;
                progress(state.Copy());
                try
                {
                    state.Server = Location();
                }
                catch (WebException ex)
                {
                    int minutes = LimitOf(ex);
                    if (minutes >= 0) throw new SpeedLimited(minutes);
                    throw;
                }
                MeasurePing(state, progress, cancelled);
                state.Stage = SpeedStage.Download;
                state.Fraction = 0;
                state.Down = Stage(state, Download, DownCap, progress, cancelled);
                state.Stage = SpeedStage.Upload;
                state.Fraction = 0;
                state.Mbps = 0;
                state.Up = Stage(state, Upload, UpCap, progress, cancelled);
                SpeedRecord r = new SpeedRecord();
                r.Time = DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
                r.Down = state.Down;
                r.Up = state.Up;
                r.Ping = Math.Max(0, state.Ping);
                r.Jitter = Math.Max(0, state.Jitter);
                r.Protected = protectedNow;
                r.Server = state.Server;
                return r;
            }
            finally
            {
                try
                {
                    ServicePointManager.FindServicePoint(new Uri(Base), null).CloseConnectionGroup(Group);
                }
                catch (Exception)
                {
                }
            }
        }
    }
}
