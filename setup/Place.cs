using System;
using System.IO;

namespace EclipseConnection
{
    internal sealed class Place
    {
        public const string Product = "Eclipse Connection";
        public const string AppFile = "EclipseConnection.exe";
        public static readonly string[] OwnFiles =
        {
            AppFile, Remover.FileName, "WinDivert.dll", "WinDivert64.sys", "WinDivert32.sys", "WinDivert-LICENSE.txt", "LICENSE.txt"
        };

        public readonly string Target;
        public readonly string MenuLink;
        public readonly string DesktopLink;

        public Place(string target, string menu, string desktop)
        {
            Target = target.TrimEnd('\\');
            MenuLink = Path.Combine(menu, Product + ".lnk");
            DesktopLink = Path.Combine(desktop, Product + ".lnk");
        }

        public string App
        {
            get { return Path.Combine(Target, AppFile); }
        }

        public string Uninstaller
        {
            get { return Path.Combine(Target, Remover.FileName); }
        }

        static string Programs()
        {
            return Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles).TrimEnd('\\');
        }

        public static Place Current()
        {
            return new Place(Path.Combine(Programs(), Product),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory));
        }

        public bool Holds(string exe)
        {
            return string.Equals(exe, Uninstaller, StringComparison.OrdinalIgnoreCase);
        }
    }
}
