using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using EclipseConnection;

[assembly: AssemblyCompany("Eclipse Connection")]
[assembly: AssemblyProduct("Eclipse Connection")]
[assembly: AssemblyCopyright("MIT License")]
[assembly: AssemblyVersion(Release.Version + ".0")]
[assembly: AssemblyFileVersion(Release.Version + ".0")]
[assembly: AssemblyInformationalVersion(Release.Version)]
[assembly: ComVisible(false)]
[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace EclipseConnection
{
    internal static class Release
    {
        public const string Version = "1.5.0";
    }
}
