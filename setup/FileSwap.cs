using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace EclipseConnection
{
    internal sealed class FileSwap
    {
        const int Attempts = 25;
        const int Pause = 200;

        readonly List<string[]> retired = new List<string[]>();
        readonly List<string> written = new List<string>();

        static bool Free(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
                return !File.Exists(path);
            }
            catch (Exception)
            {
                return false;
            }
        }

        static void Insist(Action work)
        {
            for (int i = 1; ; i++)
            {
                try
                {
                    work();
                    return;
                }
                catch (IOException)
                {
                    if (i >= Attempts) throw;
                }
                catch (UnauthorizedAccessException)
                {
                    if (i >= Attempts) throw;
                }
                Thread.Sleep(Pause);
            }
        }

        public void Retire(string path)
        {
            if (!File.Exists(path)) return;
            string aside = path + ".old";
            for (int i = 1; !Free(aside); i++) aside = path + ".old" + i;
            Insist(delegate { File.Move(path, aside); });
            retired.Add(new string[] { path, aside });
        }

        public void Put(string path, byte[] data)
        {
            Retire(path);
            written.Add(path);
            Insist(delegate { File.WriteAllBytes(path, data); });
        }

        public void Undo()
        {
            for (int i = written.Count - 1; i >= 0; i--) Free(written[i]);
            for (int i = retired.Count - 1; i >= 0; i--)
            {
                string[] pair = retired[i];
                try
                {
                    if (File.Exists(pair[0])) File.Delete(pair[0]);
                    File.Move(pair[1], pair[0]);
                }
                catch (Exception)
                {
                }
            }
            written.Clear();
            retired.Clear();
        }

        public void Commit()
        {
            foreach (string[] pair in retired)
            {
                if (!Free(pair[1])) SystemCalls.DeleteAtRestart(pair[1]);
            }
            written.Clear();
            retired.Clear();
        }

        public static void Discard(string path)
        {
            if (Free(path)) return;
            string aside = path + ".old";
            for (int i = 1; !Free(aside); i++) aside = path + ".old" + i;
            try
            {
                File.Move(path, aside);
                SystemCalls.DeleteAtRestart(aside);
            }
            catch (Exception)
            {
            }
        }

        public static void Sweep(string dir)
        {
            if (!Directory.Exists(dir)) return;
            foreach (string name in Place.OwnFiles)
            {
                foreach (string file in Directory.GetFiles(dir, name + ".old*")) Free(file);
            }
        }
    }
}
