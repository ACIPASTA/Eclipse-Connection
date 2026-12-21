using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;

namespace EclipseConnection
{
    internal sealed class DohProvider
    {
        public readonly string Id;
        public readonly string Host;
        public readonly string Path;
        public readonly string[] Ips;
        readonly string brand;

        DohProvider(string id, string brand, string host, string path, params string[] ips)
        {
            Id = id;
            this.brand = brand;
            Host = host;
            Path = path;
            Ips = ips;
        }

        public string Name
        {
            get { return Id == "adguard" ? Lang.F("dns.unfiltered", brand) : brand; }
        }

        public static readonly DohProvider[] All = new DohProvider[]
        {
            new DohProvider("cloudflare", "Cloudflare", "cloudflare-dns.com", "/dns-query", "1.1.1.1", "1.0.0.1"),
            new DohProvider("google", "Google", "dns.google", "/dns-query", "8.8.8.8", "8.8.4.4"),
            new DohProvider("adguard", "AdGuard", "unfiltered.adguard-dns.com", "/dns-query", "94.140.14.140", "94.140.14.141"),
            new DohProvider("opendns", "OpenDNS", "doh.opendns.com", "/dns-query", "146.112.41.2")
        };

        public static DohProvider Find(string id)
        {
            foreach (DohProvider p in All)
            {
                if (string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)) return p;
            }
            return null;
        }

        public static List<DohProvider> Chain(string preferred)
        {
            List<DohProvider> list = new List<DohProvider>();
            DohProvider first = Find(preferred);
            if (first != null) list.Add(first);
            foreach (DohProvider p in All)
            {
                if (!list.Contains(p)) list.Add(p);
            }
            return list;
        }
    }

    internal sealed class DohConnection : IDisposable
    {
        public DohProvider Provider;
        public string Ip;
        public long LastUsed;
        public bool Reusable = true;
        TcpClient tcp;
        SslStream ssl;
        readonly byte[] buffer = new byte[8192];
        int bufPos;
        int bufLen;

        public static DohConnection Open(DohProvider provider, string ip, int timeout)
        {
            DohConnection c = new DohConnection();
            c.Provider = provider;
            c.Ip = ip;
            try
            {
                IPAddress address = IPAddress.Parse(ip);
                c.tcp = new TcpClient(address.AddressFamily);
                c.tcp.NoDelay = true;
                IAsyncResult ar = c.tcp.BeginConnect(address, 443, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(timeout)) throw new TimeoutException();
                c.tcp.EndConnect(ar);
                c.tcp.ReceiveTimeout = timeout;
                c.tcp.SendTimeout = timeout;
                c.ssl = new SslStream(c.tcp.GetStream(), false);
                c.ssl.AuthenticateAsClient(provider.Host);
                c.LastUsed = Stopwatch.GetTimestamp();
                return c;
            }
            catch (Exception)
            {
                c.Dispose();
                throw;
            }
        }

        public byte[] Exchange(byte[] query)
        {
            string head = "POST " + Provider.Path + " HTTP/1.1\r\nHost: " + Provider.Host +
                "\r\nUser-Agent: EclipseConnection/" + Program.Version +
                "\r\nAccept: application/dns-message\r\nContent-Type: application/dns-message\r\nContent-Length: " +
                query.Length + "\r\n\r\n";
            byte[] hb = Encoding.ASCII.GetBytes(head);
            byte[] req = new byte[hb.Length + query.Length];
            Buffer.BlockCopy(hb, 0, req, 0, hb.Length);
            Buffer.BlockCopy(query, 0, req, hb.Length, query.Length);
            ssl.Write(req, 0, req.Length);
            ssl.Flush();
            string status = ReadLine();
            if (status == null || !status.StartsWith("HTTP/1.", StringComparison.Ordinal)) throw new IOException("bad status");
            string[] parts = status.Split(' ');
            int code = parts.Length > 1 ? int.Parse(parts[1]) : 0;
            bool close = status.StartsWith("HTTP/1.0", StringComparison.Ordinal);
            bool chunked = false;
            int length = -1;
            while (true)
            {
                string line = ReadLine();
                if (line == null) throw new IOException("eof");
                if (line.Length == 0) break;
                int colon = line.IndexOf(':');
                if (colon <= 0) continue;
                string key = line.Substring(0, colon).Trim().ToLowerInvariant();
                string value = line.Substring(colon + 1).Trim().ToLowerInvariant();
                if (key == "content-length") length = int.Parse(value);
                else if (key == "transfer-encoding" && value.Contains("chunked")) chunked = true;
                else if (key == "connection" && value.Contains("close")) close = true;
            }
            byte[] body;
            if (chunked) body = ReadChunked();
            else if (length >= 0) body = ReadExact(length);
            else
            {
                body = ReadToEnd();
                close = true;
            }
            Reusable = !close;
            LastUsed = Stopwatch.GetTimestamp();
            if (code != 200 || body.Length < 12) return null;
            return body;
        }

        int Fill()
        {
            bufPos = 0;
            bufLen = ssl.Read(buffer, 0, buffer.Length);
            return bufLen;
        }

        string ReadLine()
        {
            StringBuilder sb = new StringBuilder();
            while (true)
            {
                if (bufPos >= bufLen && Fill() <= 0) return sb.Length > 0 ? sb.ToString() : null;
                char c = (char)buffer[bufPos++];
                if (c == '\n')
                {
                    if (sb.Length > 0 && sb[sb.Length - 1] == '\r') sb.Length--;
                    return sb.ToString();
                }
                sb.Append(c);
                if (sb.Length > 8192) throw new IOException("line");
            }
        }

        byte[] ReadExact(int n)
        {
            if (n > 65535) throw new IOException("size");
            byte[] r = new byte[n];
            int got = 0;
            while (got < n)
            {
                if (bufPos >= bufLen && Fill() <= 0) throw new IOException("eof");
                int k = Math.Min(n - got, bufLen - bufPos);
                Buffer.BlockCopy(buffer, bufPos, r, got, k);
                bufPos += k;
                got += k;
            }
            return r;
        }

        byte[] ReadChunked()
        {
            MemoryStream ms = new MemoryStream();
            while (true)
            {
                string line = ReadLine();
                if (line == null) throw new IOException("eof");
                int semi = line.IndexOf(';');
                if (semi >= 0) line = line.Substring(0, semi);
                int size = Convert.ToInt32(line.Trim(), 16);
                if (size == 0)
                {
                    while (true)
                    {
                        string trailer = ReadLine();
                        if (trailer == null || trailer.Length == 0) break;
                    }
                    break;
                }
                byte[] part = ReadExact(size);
                ms.Write(part, 0, part.Length);
                if (ms.Length > 65535) throw new IOException("size");
                ReadLine();
            }
            return ms.ToArray();
        }

        byte[] ReadToEnd()
        {
            MemoryStream ms = new MemoryStream();
            while (true)
            {
                if (bufPos >= bufLen && Fill() <= 0) break;
                ms.Write(buffer, bufPos, bufLen - bufPos);
                bufPos = bufLen;
                if (ms.Length > 65535) throw new IOException("size");
            }
            return ms.ToArray();
        }

        public void Dispose()
        {
            try
            {
                if (ssl != null) ssl.Dispose();
            }
            catch (Exception)
            {
            }
            try
            {
                if (tcp != null) tcp.Close();
            }
            catch (Exception)
            {
            }
        }
    }

    internal static class PlainDns
    {
        static readonly string[] Hosts = { "9.9.9.9", "77.88.8.8" };
        static readonly int[] Ports = { 9953, 1253 };
        static readonly Random random = new Random();

        public static byte[] Query(byte[] query, int timeout)
        {
            if (query == null || query.Length < 17 || timeout <= 0) return null;
            long deadline = Stopwatch.GetTimestamp() + timeout * Stopwatch.Frequency / 1000;
            for (int i = 0; i < Hosts.Length; i++)
            {
                int left = DohClient.Remaining(deadline);
                if (left < 50) break;
                byte[] q = (byte[])query.Clone();
                lock (random)
                {
                    q[0] = (byte)random.Next(256);
                    q[1] = (byte)random.Next(256);
                }
                try
                {
                    IPEndPoint server = new IPEndPoint(IPAddress.Parse(Hosts[i]), Ports[i]);
                    using (UdpClient udp = new UdpClient(AddressFamily.InterNetwork))
                    {
                        udp.Client.ReceiveTimeout = Math.Min(left, 1500);
                        udp.Send(q, q.Length, server);
                        while (DohClient.Remaining(deadline) > 0)
                        {
                            IPEndPoint from = null;
                            byte[] r = udp.Receive(ref from);
                            if (!server.Equals(from) || r.Length < 12 || r[0] != q[0] || r[1] != q[1] || (r[2] & 0x80) == 0) continue;
                            if (!DnsMsg.SameQuestion(q, r)) continue;
                            r[0] = query[0];
                            r[1] = query[1];
                            return r;
                        }
                    }
                }
                catch (Exception)
                {
                }
            }
            return null;
        }
    }

    internal sealed class DohClient : IDisposable
    {
        const int FailurePause = 60;
        readonly List<DohProvider> chain;
        readonly List<DohConnection> idle = new List<DohConnection>();
        readonly Dictionary<string, long> failed = new Dictionary<string, long>(StringComparer.Ordinal);
        readonly object gate = new object();
        string lastGood;
        bool disposed;

        public DohClient(string preferred)
        {
            chain = DohProvider.Chain(preferred);
        }

        public string Preferred
        {
            get { return chain.Count > 0 ? chain[0].Name : ""; }
        }

        DohConnection Take(DohProvider provider, string ip)
        {
            long now = Stopwatch.GetTimestamp();
            lock (gate)
            {
                for (int i = idle.Count - 1; i >= 0; i--)
                {
                    DohConnection c = idle[i];
                    double age = (now - c.LastUsed) / (double)Stopwatch.Frequency;
                    if (age > 25)
                    {
                        idle.RemoveAt(i);
                        c.Dispose();
                        continue;
                    }
                    if (c.Provider == provider && c.Ip == ip)
                    {
                        idle.RemoveAt(i);
                        return c;
                    }
                }
            }
            return null;
        }

        void Give(DohConnection c)
        {
            lock (gate)
            {
                if (!disposed && c.Reusable && idle.Count < 6)
                {
                    idle.Add(c);
                    return;
                }
            }
            c.Dispose();
        }

        internal static int Remaining(long deadline)
        {
            long left = (deadline - Stopwatch.GetTimestamp()) * 1000 / Stopwatch.Frequency;
            return left <= 0 ? 0 : (int)Math.Min(left, int.MaxValue);
        }

        List<KeyValuePair<DohProvider, string>> Endpoints()
        {
            List<KeyValuePair<DohProvider, string>> list = new List<KeyValuePair<DohProvider, string>>();
            long now = Stopwatch.GetTimestamp();
            lock (gate)
            {
                foreach (DohProvider p in chain)
                {
                    foreach (string ip in p.Ips)
                    {
                        string key = p.Id + "|" + ip;
                        long until;
                        if (failed.TryGetValue(key, out until) && until > now) continue;
                        KeyValuePair<DohProvider, string> e = new KeyValuePair<DohProvider, string>(p, ip);
                        if (key == lastGood) list.Insert(0, e);
                        else list.Add(e);
                    }
                }
            }
            return list;
        }

        void Mark(DohProvider p, string ip, bool ok)
        {
            string key = p.Id + "|" + ip;
            lock (gate)
            {
                if (ok)
                {
                    failed.Remove(key);
                    lastGood = key;
                }
                else
                {
                    failed[key] = Stopwatch.GetTimestamp() + Stopwatch.Frequency * FailurePause;
                    if (lastGood == key) lastGood = null;
                }
            }
        }

        public byte[] Query(byte[] query, int timeout)
        {
            long deadline = Stopwatch.GetTimestamp() + timeout * Stopwatch.Frequency / 1000;
            foreach (KeyValuePair<DohProvider, string> e in Endpoints())
            {
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    int left = Remaining(deadline);
                    if (disposed || left < 100) return Fallback(query, deadline);
                    DohConnection c = Take(e.Key, e.Value);
                    bool reused = c != null;
                    try
                    {
                        if (c == null) c = DohConnection.Open(e.Key, e.Value, left);
                        byte[] r = c.Exchange(query);
                        Give(c);
                        Mark(e.Key, e.Value, r != null);
                        if (r != null) return r;
                        break;
                    }
                    catch (Exception)
                    {
                        if (c != null) c.Dispose();
                        if (!reused)
                        {
                            Mark(e.Key, e.Value, false);
                            break;
                        }
                    }
                }
            }
            return Fallback(query, deadline);
        }

        byte[] Fallback(byte[] query, long deadline)
        {
            if (disposed) return null;
            return PlainDns.Query(query, Math.Max(Remaining(deadline), 1500));
        }

        public void Dispose()
        {
            lock (gate)
            {
                disposed = true;
                foreach (DohConnection c in idle) c.Dispose();
                idle.Clear();
            }
        }
    }
}
