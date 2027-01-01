using System;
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

        public static string History
        {
            get { return Path.Combine(Data, "history"); }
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
}
