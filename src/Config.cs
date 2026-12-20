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
                throw new InvalidOperationException("Güvenlik nedeniyle bu özellik yalnızca Kur.bat ile Program Files klasörüne kurulmuş uygulamada kullanılabilir.");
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
                    Directory.Move(dir, dir + " (güvensiz " + DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture) + ")");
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

        public string Describe()
        {
            List<string> parts = new List<string>();
            if ((Fooling & Fool.AutoTtl) != 0) parts.Add("otomatik TTL");
            else if ((Fooling & Fool.Ttl) != 0) parts.Add("TTL " + FakeTtl);
            if ((Fooling & Fool.BadSum) != 0) parts.Add("bozuk sağlama");
            if ((Fooling & Fool.BadSeq) != 0) parts.Add("geçmiş sıra");
            if (parts.Count == 0) parts.Add("sahte paket yok");
            string splits = Strategy.FormatSplits(Strategy.ParseSplits(Splits));
            parts.Add(splits.Length > 0 ? "bölme " + splits : "bölme yok");
            if (Disorder) parts.Add("ters sıra");
            return string.Join(", ", parts.ToArray());
        }
    }

    internal sealed class TestRecord
    {
        public string Id;
        public bool Ok;
        public int Ms;
    }

    internal sealed class AppConfig
    {
        public string Strategy = "eclipse";
        public string Isp = "other";
        public string Dns = "cloudflare";
        public bool DnsAll;
        public bool BlockQuic = true;
        public bool VoiceGuard;
        public bool Everywhere;
        public bool AutoConnect = true;
        public bool StartHidden = true;
        public bool TrayHintShown;
        public string Best = "";
        public string Tested = "";
        public bool Baseline;
        public CustomStrategy Custom = new CustomStrategy();
        public List<TestRecord> Tests = new List<TestRecord>();
        public List<TargetApp> Targets = new List<TargetApp>();

        public bool DnsEnabled
        {
            get { return !string.Equals(Dns, "off", StringComparison.OrdinalIgnoreCase); }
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
                Log.Write("Ayar dosyası okunamadı, varsayılanlar kullanılıyor: " + ex.Message);
            }
            return Defaults();
        }

        public void Save()
        {
            Paths.WriteAtomic(Paths.Config, Serialize());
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

        static string Clean(string v)
        {
            return (v ?? "").Replace("\r", " ").Replace("\n", " ").Replace("|", " ").Trim();
        }

        public static AppConfig Parse(string text)
        {
            AppConfig c = new AppConfig();
            TargetApp current = null;
            bool sawDiscord = false;
            foreach (string rawLine in text.Split('\n'))
            {
                string line = rawLine.Trim();
                if (line.Length == 0) continue;
                if (line == "[target]")
                {
                    current = new TargetApp();
                    c.Targets.Add(current);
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
                switch (k)
                {
                    case "strategy": c.Strategy = v; break;
                    case "isp": c.Isp = v; break;
                    case "dns": c.Dns = v; break;
                    case "dnsall": c.DnsAll = Flag(v); break;
                    case "quic": c.BlockQuic = Flag(v); break;
                    case "voice": c.VoiceGuard = Flag(v); break;
                    case "everywhere": c.Everywhere = Flag(v); break;
                    case "autoconnect": c.AutoConnect = Flag(v); break;
                    case "hidden": c.StartHidden = Flag(v); break;
                    case "trayhint": c.TrayHintShown = Flag(v); break;
                    case "best": c.Best = v; break;
                    case "tested": c.Tested = v; break;
                    case "baseline": c.Baseline = Flag(v); break;
                    case "custom.fooling": c.Custom.Fooling = Int(v, Fool.AutoTtl) & 15; break;
                    case "custom.ttl": c.Custom.FakeTtl = Math.Max(1, Math.Min(64, Int(v, 5))); break;
                    case "custom.repeat": c.Custom.Repeat = Math.Max(1, Math.Min(5, Int(v, 1))); break;
                    case "custom.splits": c.Custom.Splits = v; break;
                    case "custom.disorder": c.Custom.Disorder = Flag(v); break;
                    case "test":
                        string[] parts = v.Split(':');
                        if (parts.Length == 3)
                        {
                            TestRecord r = new TestRecord();
                            r.Id = parts[0];
                            r.Ok = Flag(parts[1]);
                            r.Ms = Int(parts[2], 0);
                            c.Tests.Add(r);
                        }
                        break;
                }
            }
            c.Targets.RemoveAll(delegate(TargetApp t) { return t.Name.Length == 0 || t.Processes.Count == 0; });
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
            sb.Append("version=1\n");
            sb.Append("strategy=").Append(Clean(Strategy)).Append('\n');
            sb.Append("isp=").Append(Clean(Isp)).Append('\n');
            sb.Append("dns=").Append(Clean(Dns)).Append('\n');
            sb.Append("dnsall=").Append(DnsAll ? 1 : 0).Append('\n');
            sb.Append("quic=").Append(BlockQuic ? 1 : 0).Append('\n');
            sb.Append("voice=").Append(VoiceGuard ? 1 : 0).Append('\n');
            sb.Append("everywhere=").Append(Everywhere ? 1 : 0).Append('\n');
            sb.Append("autoconnect=").Append(AutoConnect ? 1 : 0).Append('\n');
            sb.Append("hidden=").Append(StartHidden ? 1 : 0).Append('\n');
            sb.Append("trayhint=").Append(TrayHintShown ? 1 : 0).Append('\n');
            sb.Append("best=").Append(Clean(Best)).Append('\n');
            sb.Append("tested=").Append(Clean(Tested)).Append('\n');
            sb.Append("baseline=").Append(Baseline ? 1 : 0).Append('\n');
            sb.Append("custom.fooling=").Append(Custom.Fooling.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("custom.ttl=").Append(Custom.FakeTtl.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("custom.repeat=").Append(Custom.Repeat.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("custom.splits=").Append(Clean(Custom.Splits)).Append('\n');
            sb.Append("custom.disorder=").Append(Custom.Disorder ? 1 : 0).Append('\n');
            foreach (TestRecord r in Tests)
            {
                sb.Append("test=").Append(Clean(r.Id).Replace(":", "")).Append(':').Append(r.Ok ? 1 : 0).Append(':').Append(r.Ms.ToString(CultureInfo.InvariantCulture)).Append('\n');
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
            return sb.ToString();
        }

        public AppConfig Clone()
        {
            return Parse(Serialize());
        }
    }
}
