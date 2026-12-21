using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace EclipseConnection
{
    internal sealed class UpdateInfo
    {
        public bool Ok;
        public bool Newer;
        public string Latest = "";
        public string Error = "";
    }

    internal static class Updater
    {
        public const string Api = "https://api.github.com/repos/ACIPASTA/Eclipse-Connection/releases/latest";
        public const string Page = "https://github.com/ACIPASTA/Eclipse-Connection/releases/latest";
        public const string Host = "api.github.com";

        public static Version Parse(string text)
        {
            Match m = Regex.Match(text ?? "", "(\\d{1,4})\\.(\\d{1,4})\\.(\\d{1,4})");
            if (!m.Success) return null;
            return new Version(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture), int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture));
        }

        public static UpdateInfo Evaluate(string body, string current)
        {
            UpdateInfo info = new UpdateInfo();
            Match m = Regex.Match(body ?? "", "\"tag_name\"\\s*:\\s*\"([^\"]{1,80})\"");
            Version latest = m.Success ? Parse(m.Groups[1].Value) : null;
            Version mine = Parse(current);
            if (latest == null || mine == null)
            {
                info.Error = Lang.T("upd.badreply");
                return info;
            }
            info.Ok = true;
            info.Latest = latest.ToString(3);
            info.Newer = latest > mine;
            return info;
        }

        public static UpdateInfo Check()
        {
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(Api);
                req.Method = "GET";
                req.UserAgent = "EclipseConnection/" + Program.Version;
                req.Accept = "application/vnd.github+json";
                req.Timeout = 12000;
                req.ReadWriteTimeout = 12000;
                req.AllowAutoRedirect = true;
                req.MaximumAutomaticRedirections = 3;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream s = resp.GetResponseStream())
                {
                    MemoryStream ms = new MemoryStream();
                    byte[] buf = new byte[8192];
                    while (true)
                    {
                        int n = s.Read(buf, 0, buf.Length);
                        if (n <= 0) break;
                        ms.Write(buf, 0, n);
                        if (ms.Length > 512 * 1024) break;
                    }
                    return Evaluate(Encoding.UTF8.GetString(ms.ToArray()), Program.Version);
                }
            }
            catch (WebException ex)
            {
                HttpWebResponse resp = ex.Response as HttpWebResponse;
                UpdateInfo info = new UpdateInfo();
                if (resp != null && resp.StatusCode == HttpStatusCode.NotFound)
                {
                    info.Ok = true;
                    info.Latest = Program.Version;
                    return info;
                }
                info.Error = resp != null ? "HTTP " + (int)resp.StatusCode : ex.Message;
                return info;
            }
            catch (Exception ex)
            {
                UpdateInfo info = new UpdateInfo();
                info.Error = ex.Message;
                return info;
            }
        }

        public static void OpenPage()
        {
            try
            {
                Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "\"" + Page + "\"") { UseShellExecute = false });
            }
            catch (Exception)
            {
            }
        }
    }
}
