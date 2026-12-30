using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace EclipseConnection
{
    internal sealed class SetupException : Exception
    {
        public SetupException(string message) : base(message)
        {
        }
    }

    internal sealed class PayloadFile
    {
        public string Name;
        public byte[] Data;
        public string Hash;
    }

    internal static class Payload
    {
        const string ListName = "payload.list";

        static Stream Open(string name)
        {
            Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            if (s == null) throw new SetupException(Lang.F("fail.payload", name));
            return s;
        }

        static byte[] Unpack(string name)
        {
            using (Stream s = Open(name))
            using (GZipStream z = new GZipStream(s, CompressionMode.Decompress))
            using (MemoryStream ms = new MemoryStream())
            {
                z.CopyTo(ms);
                return ms.ToArray();
            }
        }

        public static string HashOf(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
            {
                return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "");
            }
        }

        public static string HashOf(string path)
        {
            try
            {
                using (SHA256 sha = SHA256.Create())
                using (FileStream s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    return BitConverter.ToString(sha.ComputeHash(s)).Replace("-", "");
                }
            }
            catch (IOException)
            {
                return "";
            }
        }

        public static List<PayloadFile> Read(string arch)
        {
            List<PayloadFile> files = new List<PayloadFile>();
            string list;
            using (StreamReader r = new StreamReader(Open(ListName), Encoding.UTF8)) list = r.ReadToEnd();
            foreach (string line in list.Split('\n'))
            {
                string[] p = line.Trim().Split('|');
                if (p.Length != 4 || (p[0] != "any" && p[0] != arch)) continue;
                PayloadFile f = new PayloadFile();
                f.Name = p[1];
                f.Hash = p[3];
                f.Data = Unpack(p[2]);
                if (Array.IndexOf(Place.OwnFiles, f.Name) < 0 || !string.Equals(HashOf(f.Data), f.Hash, StringComparison.OrdinalIgnoreCase))
                {
                    throw new SetupException(Lang.F("fail.payload", f.Name));
                }
                files.Add(f);
            }
            if (files.Count == 0) throw new SetupException(Lang.F("fail.payload", ListName));
            return files;
        }
    }
}
