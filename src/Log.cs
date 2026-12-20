using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace EclipseConnection
{
    internal static class Log
    {
        static readonly object gate = new object();
        static readonly Queue<string> lines = new Queue<string>();
        static string file;

        public static event Action<string> Added;

        public static string File
        {
            get { return file; }
        }

        public static void Init(string name)
        {
            try
            {
                Paths.EnsureData();
                file = Path.Combine(Paths.Data, name + ".log");
            }
            catch (Exception)
            {
                file = null;
            }
        }

        public static string FileFor(string name)
        {
            return Path.Combine(Paths.Data, name + ".log");
        }

        public static void Write(string message)
        {
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message;
            lock (gate)
            {
                lines.Enqueue(line);
                while (lines.Count > 300) lines.Dequeue();
                if (file != null)
                {
                    try
                    {
                        FileInfo fi = new FileInfo(file);
                        if (fi.Exists && fi.Length > 512 * 1024)
                        {
                            string old = file + ".old";
                            if (System.IO.File.Exists(old)) System.IO.File.Delete(old);
                            System.IO.File.Move(file, old);
                        }
                        using (FileStream fs = new FileStream(file, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete))
                        {
                            byte[] data = Encoding.UTF8.GetBytes(line + Environment.NewLine);
                            fs.Write(data, 0, data.Length);
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
            }
            Action<string> h = Added;
            if (h != null)
            {
                try
                {
                    h(line);
                }
                catch (Exception)
                {
                }
            }
        }

        public static string Tail(string path, int maxLines)
        {
            try
            {
                if (path == null || !System.IO.File.Exists(path)) return "";
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    long start = Math.Max(0, fs.Length - 96 * 1024);
                    fs.Seek(start, SeekOrigin.Begin);
                    using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                    {
                        string text = sr.ReadToEnd();
                        string[] all = text.Replace("\r", "").Split('\n');
                        int from = Math.Max(start > 0 ? 1 : 0, all.Length - maxLines);
                        StringBuilder sb = new StringBuilder();
                        for (int i = from; i < all.Length; i++)
                        {
                            if (all[i].Length == 0) continue;
                            sb.Append(all[i]).Append("\r\n");
                        }
                        return sb.ToString();
                    }
                }
            }
            catch (Exception)
            {
                return "";
            }
        }
    }
}
