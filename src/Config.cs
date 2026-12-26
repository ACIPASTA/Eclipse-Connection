using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;

namespace EclipseConnection
{
    internal static class Paths
    {
        public static string Data
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Eclipse Connection"); }
        }

        public static string Config
        {
            get { return Path.Combine(Data, "config.ini"); }
        }

        public static string Status
        {
            get { return Path.Combine(Data, "status.ini"); }
        }

        public static string Exe
        {
            get { return Assembly.GetExecutingAssembly().Location; }
        }

        public static string AppDir
        {
            get { return Path.GetDirectoryName(Exe); }
        }

        public static bool ProtectedLocation
        {
            get
            {
                string dir = AppDir.TrimEnd('\\') + "\\";
                Environment.SpecialFolder[] roots = { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 };
                foreach (Environment.SpecialFolder f in roots)
                {
                    string root = Environment.GetFolderPath(f);
                    if (root.Length > 0 && dir.StartsWith(root.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) return true;
                }
                return false;
            }
        }

        public static void RequireProtectedLocation()
        {
            if (!ProtectedLocation)
            {
                throw new InvalidOperationException(Lang.T("err.protected"));
            }
        }

        static readonly object secureGate = new object();
        static bool secured;

        public static void EnsureData()
        {
            lock (secureGate)
            {
                if (secured) return;
                string dir = Data;
                if (Directory.Exists(dir) && !Trusted(dir))
                {
                    Directory.Move(dir, dir + " (untrusted " + DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture) + ")");
                }
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir, Secure());
                secured = true;
            }
        }

        public static bool DataTrusted()
        {
            return Directory.Exists(Data) && Trusted(Data);
        }

        static DirectorySecurity Secure()
        {
            SecurityIdentifier admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
            InheritanceFlags inherit = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
            DirectorySecurity ds = new DirectorySecurity();
            ds.SetOwner(admins);
            ds.SetAccessRuleProtection(true, false);
            ds.AddAccessRule(new FileSystemAccessRule(admins, FileSystemRights.FullControl, inherit, PropagationFlags.None, AccessControlType.Allow));
            ds.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), FileSystemRights.FullControl, inherit, PropagationFlags.None, AccessControlType.Allow));
            ds.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null), FileSystemRights.ReadAndExecute, inherit, PropagationFlags.None, AccessControlType.Allow));
            return ds;
        }

        static bool Privileged(SecurityIdentifier sid)
        {
            return sid != null && (sid.IsWellKnown(WellKnownSidType.BuiltinAdministratorsSid) || sid.IsWellKnown(WellKnownSidType.LocalSystemSid));
        }

        static bool Trusted(string dir)
        {
            const FileSystemRights write = FileSystemRights.WriteData | FileSystemRights.AppendData | FileSystemRights.WriteExtendedAttributes
                | FileSystemRights.WriteAttributes | FileSystemRights.DeleteSubdirectoriesAndFiles | FileSystemRights.Delete
                | FileSystemRights.ChangePermissions | FileSystemRights.TakeOwnership;
            try
            {
                DirectoryInfo info = new DirectoryInfo(dir);
                if ((info.Attributes & FileAttributes.ReparsePoint) != 0) return false;
                DirectorySecurity ds = info.GetAccessControl(AccessControlSections.Owner | AccessControlSections.Access);
                if (!Privileged(ds.GetOwner(typeof(SecurityIdentifier)) as SecurityIdentifier)) return false;
                foreach (FileSystemAccessRule rule in ds.GetAccessRules(true, true, typeof(SecurityIdentifier)))
                {
                    if (rule.AccessControlType != AccessControlType.Allow) continue;
                    SecurityIdentifier sid = rule.IdentityReference as SecurityIdentifier;
                    if (sid == null) return false;
                    if (Privileged(sid) || sid.IsWellKnown(WellKnownSidType.CreatorOwnerSid)) continue;
                    if ((rule.FileSystemRights & write) != 0 || ((int)rule.FileSystemRights & 0x50000000) != 0) return false;
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static void WriteAtomic(string path, string text)
        {
            EnsureData();
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, text, new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }

        public static DateTime Stamp(string path)
        {
            try
            {
                return File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
            }
            catch (Exception)
            {
                return DateTime.MinValue;
            }
        }
    }

    internal sealed class ConfigLock : IDisposable
    {
        const string Name = "Global\\EclipseConnection.Config";
        readonly System.Threading.Mutex mutex;
        readonly bool owned;

        ConfigLock()
        {
            try
            {
                System.Security.AccessControl.MutexSecurity security = new System.Security.AccessControl.MutexSecurity();
                security.AddAccessRule(new System.Security.AccessControl.MutexAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
                    System.Security.AccessControl.MutexRights.FullControl, AccessControlType.Allow));
                security.AddAccessRule(new System.Security.AccessControl.MutexAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                    System.Security.AccessControl.MutexRights.FullControl, AccessControlType.Allow));
                bool created;
                mutex = new System.Threading.Mutex(false, Name, out created, security);
                try
                {
                    owned = mutex.WaitOne(5000);
                }
                catch (System.Threading.AbandonedMutexException)
                {
                    owned = true;
                }
            }
            catch (Exception)
            {
                mutex = null;
                owned = false;
            }
        }

        public static ConfigLock Take()
        {
            return new ConfigLock();
        }

        public void Dispose()
        {
            if (mutex == null) return;
            try
            {
                if (owned) mutex.ReleaseMutex();
            }
            catch (Exception)
            {
            }
            mutex.Dispose();
        }
    }

    internal sealed class TargetApp
    {
        public string Name = "";
        public bool Enabled = true;
        public bool BuiltIn;
        public List<string> Processes = new List<string>();
        public List<string> Domains = new List<string>();

        public static TargetApp Discord()
        {
            TargetApp t = new TargetApp();
            t.Name = "Discord";
            t.BuiltIn = true;
            t.Processes.AddRange(new string[]
            {
                "Discord.exe", "DiscordPTB.exe", "DiscordCanary.exe", "DiscordDevelopment.exe",
                "Discord\\Update.exe", "DiscordPTB\\Update.exe", "DiscordCanary\\Update.exe"
            });
            t.Domains.AddRange(new string[]
            {
                "discord.com", "discord.gg", "discordapp.com", "discordapp.net", "discord.media",
                "discordcdn.com", "discord.dev", "discord.new", "discord.gift", "discord.gifts",
                "discord.co", "discord.app", "discord.store", "discord.tools", "discord.design",
                "discordstatus.com", "dis.gd", "discordsays.com", "discordactivities.com",
                "discord-activities.com", "discordpartygames.com", "discordmerch.com",
                "discord-attachments-uploads-prd.storage.googleapis.com"
            });
            return t;
        }

        public static TargetApp Roblox()
        {
            TargetApp t = new TargetApp();
            t.Name = "Roblox";
            t.Processes.AddRange(new string[]
            {
                "RobloxPlayerBeta.exe", "RobloxPlayerLauncher.exe", "RobloxStudioBeta.exe",
                "RobloxStudioLauncherBeta.exe", "Bloxstrap.exe", "Fishstrap.exe"
            });
            t.Domains.AddRange(new string[] { "roblox.com", "rbxcdn.com", "rbx.com", "robloxlabs.com" });
            return t;
        }
    }

    internal sealed class CustomStrategy
    {
        public int Fooling = Fool.AutoTtl;
        public int FakeTtl = 5;
        public int Repeat = 1;
        public string Splits = "2,sni";
        public bool Disorder = true;
        public bool Mirror;
        public bool Overlap;
        public bool Wrap;

        public string Describe()
        {
            List<string> parts = new List<string>();
            if ((Fooling & Fool.AutoTtl) != 0) parts.Add(Lang.T("custom.autottl"));
            else if ((Fooling & Fool.Ttl) != 0) parts.Add("TTL " + FakeTtl);
            if ((Fooling & Fool.BadSum) != 0) parts.Add(Lang.T("custom.badsum"));
            if ((Fooling & Fool.BadSeq) != 0) parts.Add(Lang.T("custom.badseq"));
            if ((Fooling & Fool.Md5) != 0) parts.Add(Lang.T("custom.md5"));
            if ((Fooling & Fool.NoAck) != 0) parts.Add(Lang.T("custom.noack"));
            if (parts.Count == 0) parts.Add(Lang.T("custom.nofake"));
            else if (Mirror) parts.Add(Lang.T("custom.mirror"));
            string splits = Strategy.FormatSplits(Strategy.ParseSplits(Splits));
            parts.Add(splits.Length > 0 ? Lang.F("custom.split", splits) : Lang.T("custom.nosplit"));
            if (Overlap) parts.Add(Lang.T("custom.overlap"));
            else if (Disorder) parts.Add(Lang.T("custom.disorder"));
            if (Wrap) parts.Add(Lang.T("custom.wrap"));
            return string.Join(", ", parts.ToArray());
        }
    }

    internal sealed class SpeedRecord
    {
        public const int Keep = 10;

        public string Time = "";
        public double Down;
        public double Up;
        public int Ping;
        public int Jitter;
        public bool Protected;
        public string Server = "";

        static string N(double v)
        {
            return Math.Max(0, v).ToString("0.##", CultureInfo.InvariantCulture);
        }

        static double D(string v)
        {
            double r;
            return double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out r) && r >= 0 && r < 1000000 ? r : 0;
        }

        public string Pack()
        {
            string server = AppConfig.Clean(Server).Replace(";", "");
            string time = AppConfig.Clean(Time).Replace(";", "");
            return string.Join(";", new string[] { time, N(Down), N(Up), N(Ping), N(Jitter), Protected ? "1" : "0", server });
        }

        public static SpeedRecord Unpack(string v)
        {
            string[] p = (v ?? "").Split(';');
            if (p.Length != 7 || p[0].Trim().Length == 0) return null;
            SpeedRecord r = new SpeedRecord();
            r.Time = p[0].Trim();
            r.Down = D(p[1]);
            r.Up = D(p[2]);
            r.Ping = (int)D(p[3]);
            r.Jitter = (int)D(p[4]);
            r.Protected = p[5].Trim() == "1";
            r.Server = p[6].Trim();
            return r;
        }
    }

    internal sealed class TestRecord
    {
        public const int Limit = 32;

        public string Id;
        public bool Ok;
        public int Ms;

        public static string Pack(List<TestRecord> list)
        {
            StringBuilder sb = new StringBuilder();
            foreach (TestRecord r in list)
            {
                string id = AppConfig.Clean(r.Id).Replace(":", "").Replace(",", "");
                if (id.Length == 0) continue;
                if (sb.Length > 0) sb.Append(',');
                sb.Append(id).Append(':').Append(r.Ok ? 1 : 0).Append(':').Append(r.Ms.ToString(CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        public static TestRecord Unpack(string v)
        {
            string[] parts = v.Split(':');
            if (parts.Length != 3 || parts[0].Trim().Length == 0) return null;
            TestRecord r = new TestRecord();
            r.Id = parts[0].Trim();
            r.Ok = parts[1].Trim() == "1";
            int ms;
            r.Ms = int.TryParse(parts[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out ms) ? Math.Max(0, ms) : 0;
            return r;
        }

        public static List<TestRecord> UnpackAll(string v)
        {
            List<TestRecord> list = new List<TestRecord>();
            foreach (string item in (v ?? "").Split(','))
            {
                TestRecord r = Unpack(item);
                if (r != null && list.Count < Limit) list.Add(r);
            }
            return list;
        }

        public static List<TestRecord> Copy(List<TestRecord> list)
        {
            List<TestRecord> copy = new List<TestRecord>();
            foreach (TestRecord r in list)
            {
                TestRecord c = new TestRecord();
                c.Id = r.Id;
                c.Ok = r.Ok;
                c.Ms = r.Ms;
                copy.Add(c);
            }
            return copy;
        }
    }

    internal sealed class NetworkProfile
    {
        public string Id = "";
        public string Name = "";
        public string Strategy = "";
        public string Best = "";
        public string Tested = "";
        public bool Baseline;
        public string Soft = "";
        public string Seen = "";
        public List<TestRecord> Tests = new List<TestRecord>();
    }

    internal sealed class AppConfig
    {
        public string Strategy = "eclipse";
        public string Isp = "other";
        public string Dns = "cloudflare";
        public bool DnsAll;
        public bool NearMedia = true;
        public bool BlockQuic = true;
        public bool VoiceGuard;
        public bool ResetGuard = true;
        public bool Everywhere;
        public bool Gentle = true;
        public bool AutoConnect = true;
        public bool StartHidden = true;
        public bool TrayHintShown;
        public string Language = "auto";
        public bool SelfHeal = true;
        public bool Profiles = true;
        public bool UpdateCheck;
        public string UpdateLast = "";
        public string UpdateLatest = "";
        public bool LanShare;
        public string StrategyNet = "";
        public string Best = "";
        public string Tested = "";
        public bool Baseline;
        public string Soft = "";
        public CustomStrategy Custom = new CustomStrategy();
        public List<TestRecord> Tests = new List<TestRecord>();
        public List<TargetApp> Targets = new List<TargetApp>();
        public List<NetworkProfile> Networks = new List<NetworkProfile>();
        public List<SpeedRecord> Speeds = new List<SpeedRecord>();

        public const int MaxNetworks = 24;

        public NetworkProfile NetworkFor(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (NetworkProfile n in Networks)
            {
                if (string.Equals(n.Id, id, StringComparison.OrdinalIgnoreCase)) return n;
            }
            return null;
        }

        public void AddSpeed(SpeedRecord r)
        {
            Speeds.Insert(0, r);
            if (Speeds.Count > SpeedRecord.Keep) Speeds.RemoveRange(SpeedRecord.Keep, Speeds.Count - SpeedRecord.Keep);
        }

        public bool DnsEnabled
        {
            get { return !string.Equals(Dns, "off", StringComparison.OrdinalIgnoreCase); }
        }

        public bool SeeksNearMedia
        {
            get { return NearMedia && ((DnsEnabled && DnsAll) || LanShare); }
        }

        public TestRecord TestFor(string id)
        {
            foreach (TestRecord r in Tests)
            {
                if (string.Equals(r.Id, id, StringComparison.OrdinalIgnoreCase)) return r;
            }
            return null;
        }

        public static AppConfig Defaults()
        {
            AppConfig c = new AppConfig();
            c.Targets.Add(TargetApp.Discord());
            return c;
        }

        public static AppConfig Load()
        {
            try
            {
                if (File.Exists(Paths.Config) && Paths.DataTrusted()) return Parse(File.ReadAllText(Paths.Config, Encoding.UTF8));
            }
            catch (Exception ex)
            {
                Log.Write(Lang.F("log.configread", ex.Message));
            }
            return Defaults();
        }

        public void Save()
        {
            using (ConfigLock.Take())
            {
                Paths.WriteAtomic(Paths.Config, Serialize());
            }
        }

        public void SaveKeepingNetworks()
        {
            using (ConfigLock.Take())
            {
                try
                {
                    if (File.Exists(Paths.Config) && Paths.DataTrusted())
                    {
                        AppConfig disk = Parse(File.ReadAllText(Paths.Config, Encoding.UTF8));
                        Networks = disk.Networks;
                    }
                }
                catch (Exception)
                {
                }
                Paths.WriteAtomic(Paths.Config, Serialize());
            }
        }

        public static AppConfig Update(Action<AppConfig> change)
        {
            using (ConfigLock.Take())
            {
                AppConfig c = Load();
                string before = c.Serialize();
                change(c);
                if (c.Serialize() != before) Paths.WriteAtomic(Paths.Config, c.Serialize());
                return c;
            }
        }

        static bool Flag(string v)
        {
            return v == "1" || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase);
        }

        static int Int(string v, int fallback)
        {
            int r;
            return int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out r) ? r : fallback;
        }

        static List<string> List(string v)
        {
            List<string> list = new List<string>();
            foreach (string s in v.Split('|'))
            {
                string t = s.Trim();
                if (t.Length > 0 && !list.Contains(t)) list.Add(t);
            }
            return list;
        }

        internal static string Clean(string v)
        {
            return (v ?? "").Replace("\r", " ").Replace("\n", " ").Replace("|", " ").Trim();
        }

        public static AppConfig Parse(string text)
        {
            AppConfig c = new AppConfig();
            TargetApp current = null;
            NetworkProfile net = null;
            bool sawDiscord = false;
            foreach (string rawLine in text.Split('\n'))
            {
                string line = rawLine.Trim();
                if (line.Length == 0) continue;
                if (line == "[target]")
                {
                    current = new TargetApp();
                    net = null;
                    c.Targets.Add(current);
                    continue;
                }
                if (line == "[network]")
                {
                    net = new NetworkProfile();
                    current = null;
                    c.Networks.Add(net);
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                string v = line.Substring(eq + 1).Trim();
                if (current != null)
                {
                    if (k == "name") current.Name = v;
                    else if (k == "enabled") current.Enabled = Flag(v);
                    else if (k == "builtin") current.BuiltIn = Flag(v);
                    else if (k == "processes") current.Processes = List(v);
                    else if (k == "domains") current.Domains = List(v);
                    continue;
                }
                if (net != null)
                {
                    if (k == "id") net.Id = v;
                    else if (k == "name") net.Name = v;
                    else if (k == "strategy") net.Strategy = v;
                    else if (k == "best") net.Best = v;
                    else if (k == "tested") net.Tested = v;
                    else if (k == "baseline") net.Baseline = Flag(v);
                    else if (k == "soft") net.Soft = EclipseConnection.Soft.Clean(v);
                    else if (k == "seen") net.Seen = v;
                    else if (k == "tests") net.Tests = TestRecord.UnpackAll(v);
                    continue;
                }
                switch (k)
                {
                    case "strategy": c.Strategy = v; break;
                    case "isp": c.Isp = v; break;
                    case "dns": c.Dns = v; break;
                    case "dnsall": c.DnsAll = Flag(v); break;
                    case "near": c.NearMedia = Flag(v); break;
                    case "quic": c.BlockQuic = Flag(v); break;
                    case "voice": c.VoiceGuard = Flag(v); break;
                    case "resetguard": c.ResetGuard = Flag(v); break;
                    case "everywhere": c.Everywhere = Flag(v); break;
                    case "gentle": c.Gentle = Flag(v); break;
                    case "autoconnect": c.AutoConnect = Flag(v); break;
                    case "hidden": c.StartHidden = Flag(v); break;
                    case "trayhint": c.TrayHintShown = Flag(v); break;
                    case "language": c.Language = Lang.Normalize(v); break;
                    case "selfheal": c.SelfHeal = Flag(v); break;
                    case "profiles": c.Profiles = Flag(v); break;
                    case "updatecheck": c.UpdateCheck = Flag(v); break;
                    case "updatelast": c.UpdateLast = v; break;
                    case "updatelatest": c.UpdateLatest = v; break;
                    case "lanshare": c.LanShare = Flag(v); break;
                    case "strategynet": c.StrategyNet = v; break;
                    case "best": c.Best = v; break;
                    case "tested": c.Tested = v; break;
                    case "baseline": c.Baseline = Flag(v); break;
                    case "soft": c.Soft = EclipseConnection.Soft.Clean(v); break;
                    case "custom.fooling": c.Custom.Fooling = Int(v, Fool.AutoTtl) & Fool.All; break;
                    case "custom.ttl": c.Custom.FakeTtl = Math.Max(1, Math.Min(64, Int(v, 5))); break;
                    case "custom.repeat": c.Custom.Repeat = Math.Max(1, Math.Min(5, Int(v, 1))); break;
                    case "custom.splits": c.Custom.Splits = v; break;
                    case "custom.disorder": c.Custom.Disorder = Flag(v); break;
                    case "custom.mirror": c.Custom.Mirror = Flag(v); break;
                    case "custom.overlap": c.Custom.Overlap = Flag(v); break;
                    case "custom.wrap": c.Custom.Wrap = Flag(v); break;
                    case "speed":
                        SpeedRecord speed = SpeedRecord.Unpack(v);
                        if (speed != null && c.Speeds.Count < SpeedRecord.Keep) c.Speeds.Add(speed);
                        break;
                    case "test":
                        TestRecord r = TestRecord.Unpack(v);
                        if (r != null && c.Tests.Count < TestRecord.Limit) c.Tests.Add(r);
                        break;
                }
            }
            c.Targets.RemoveAll(delegate(TargetApp t) { return t.Name.Length == 0 || t.Processes.Count == 0; });
            c.Networks.RemoveAll(delegate(NetworkProfile n) { return n.Id.Length == 0; });
            for (int i = c.Networks.Count - 1; i > 0; i--)
            {
                for (int j = 0; j < i; j++)
                {
                    if (string.Equals(c.Networks[i].Id, c.Networks[j].Id, StringComparison.OrdinalIgnoreCase))
                    {
                        c.Networks.RemoveAt(i);
                        break;
                    }
                }
            }
            if (c.Networks.Count > MaxNetworks) c.Networks.RemoveRange(MaxNetworks, c.Networks.Count - MaxNetworks);
            foreach (TargetApp t in c.Targets)
            {
                if (t.BuiltIn) sawDiscord = true;
            }
            if (!sawDiscord) c.Targets.Insert(0, TargetApp.Discord());
            return c;
        }

        public string Serialize()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("version=3\n");
            sb.Append("strategy=").Append(Clean(Strategy)).Append('\n');
            sb.Append("isp=").Append(Clean(Isp)).Append('\n');
            sb.Append("dns=").Append(Clean(Dns)).Append('\n');
            sb.Append("dnsall=").Append(DnsAll ? 1 : 0).Append('\n');
            sb.Append("near=").Append(NearMedia ? 1 : 0).Append('\n');
            sb.Append("quic=").Append(BlockQuic ? 1 : 0).Append('\n');
            sb.Append("voice=").Append(VoiceGuard ? 1 : 0).Append('\n');
            sb.Append("resetguard=").Append(ResetGuard ? 1 : 0).Append('\n');
            sb.Append("everywhere=").Append(Everywhere ? 1 : 0).Append('\n');
            sb.Append("gentle=").Append(Gentle ? 1 : 0).Append('\n');
            sb.Append("autoconnect=").Append(AutoConnect ? 1 : 0).Append('\n');
            sb.Append("hidden=").Append(StartHidden ? 1 : 0).Append('\n');
            sb.Append("trayhint=").Append(TrayHintShown ? 1 : 0).Append('\n');
            sb.Append("language=").Append(Clean(Language)).Append('\n');
            sb.Append("selfheal=").Append(SelfHeal ? 1 : 0).Append('\n');
            sb.Append("profiles=").Append(Profiles ? 1 : 0).Append('\n');
            sb.Append("updatecheck=").Append(UpdateCheck ? 1 : 0).Append('\n');
            sb.Append("updatelast=").Append(Clean(UpdateLast)).Append('\n');
            sb.Append("updatelatest=").Append(Clean(UpdateLatest)).Append('\n');
            sb.Append("lanshare=").Append(LanShare ? 1 : 0).Append('\n');
            sb.Append("strategynet=").Append(Clean(StrategyNet)).Append('\n');
            sb.Append("best=").Append(Clean(Best)).Append('\n');
            sb.Append("tested=").Append(Clean(Tested)).Append('\n');
            sb.Append("baseline=").Append(Baseline ? 1 : 0).Append('\n');
            sb.Append("soft=").Append(Clean(Soft)).Append('\n');
            sb.Append("custom.fooling=").Append(Custom.Fooling.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("custom.ttl=").Append(Custom.FakeTtl.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("custom.repeat=").Append(Custom.Repeat.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("custom.splits=").Append(Clean(Custom.Splits)).Append('\n');
            sb.Append("custom.disorder=").Append(Custom.Disorder ? 1 : 0).Append('\n');
            sb.Append("custom.mirror=").Append(Custom.Mirror ? 1 : 0).Append('\n');
            sb.Append("custom.overlap=").Append(Custom.Overlap ? 1 : 0).Append('\n');
            sb.Append("custom.wrap=").Append(Custom.Wrap ? 1 : 0).Append('\n');
            foreach (SpeedRecord r in Speeds) sb.Append("speed=").Append(r.Pack()).Append('\n');
            foreach (TestRecord r in Tests)
            {
                string packed = TestRecord.Pack(new List<TestRecord> { r });
                if (packed.Length > 0) sb.Append("test=").Append(packed).Append('\n');
            }
            foreach (TargetApp t in Targets)
            {
                sb.Append("\n[target]\n");
                sb.Append("name=").Append(Clean(t.Name)).Append('\n');
                sb.Append("enabled=").Append(t.Enabled ? 1 : 0).Append('\n');
                sb.Append("builtin=").Append(t.BuiltIn ? 1 : 0).Append('\n');
                sb.Append("processes=").Append(string.Join("|", t.Processes.ConvertAll<string>(Clean).ToArray())).Append('\n');
                sb.Append("domains=").Append(string.Join("|", t.Domains.ConvertAll<string>(Clean).ToArray())).Append('\n');
            }
            foreach (NetworkProfile n in Networks)
            {
                sb.Append("\n[network]\n");
                sb.Append("id=").Append(Clean(n.Id)).Append('\n');
                sb.Append("name=").Append(Clean(n.Name)).Append('\n');
                sb.Append("strategy=").Append(Clean(n.Strategy)).Append('\n');
                sb.Append("best=").Append(Clean(n.Best)).Append('\n');
                sb.Append("tested=").Append(Clean(n.Tested)).Append('\n');
                sb.Append("baseline=").Append(n.Baseline ? 1 : 0).Append('\n');
                sb.Append("soft=").Append(Clean(n.Soft)).Append('\n');
                sb.Append("seen=").Append(Clean(n.Seen)).Append('\n');
                sb.Append("tests=").Append(TestRecord.Pack(n.Tests)).Append('\n');
            }
            return sb.ToString();
        }

        public AppConfig Clone()
        {
            return Parse(Serialize());
        }
    }
}
