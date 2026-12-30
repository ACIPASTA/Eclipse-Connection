using System;
using System.Collections.Generic;
using System.Globalization;

namespace EclipseConnection
{
    internal static partial class Lang
    {
        public static readonly string[] Codes = { "en", "tr", "es" };

        static readonly string[] Shared =
        {
            "err.protected",
                "For security, this feature only works when the app is installed to Program Files with Setup.exe.",
                "Güvenlik nedeniyle bu özellik yalnızca Setup.exe ile Program Files klasörüne kurulmuş uygulamada kullanılabilir.",
                "Por seguridad, esta función solo está disponible si la aplicación se instaló en Archivos de programa con Setup.exe.",
            "err.conflict",
                "{0} is running. Two DPI tools conflict when used together; close it first.",
                "{0} çalışıyor. İki DPI aracı aynı anda çakışır; önce onu kapatın.",
                "{0} se está ejecutando. Dos herramientas DPI entran en conflicto si se usan a la vez; ciérrela primero.",
            "err.task",
                "The startup task could not be created: {0}",
                "Başlangıç görevi oluşturulamadı: {0}",
                "No se pudo crear la tarea de inicio: {0}",
            "err.service",
                "The service could not be created: {0}",
                "Servis oluşturulamadı: {0}",
                "No se pudo crear el servicio: {0}",
            "svc.description",
                "Local DPI bypass engine for selected applications",
                "Seçili uygulamalar için yerel DPI atlatma motoru",
                "Motor local de evasión de DPI para las aplicaciones seleccionadas",
            "task.description",
                "Starts the Eclipse Connection panel in the tray at sign-in.",
                "Eclipse Connection paneli oturum açılışında tepside başlatır.",
                "Inicia el panel de Eclipse Connection en la bandeja al iniciar sesión.",
            "log.firewall",
                "Firewall rule could not be created: {0}",
                "Güvenlik duvarı kuralı oluşturulamadı: {0}",
                "No se pudo crear la regla del firewall: {0}"
        };

        static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>(StringComparer.Ordinal);
        static volatile int index;
        static volatile string current = "en";
        static volatile CultureInfo culture = CultureInfo.GetCultureInfo("en-US");

        static Lang()
        {
            Load(Shared);
            Load(Data);
            Apply("auto");
        }

        static void Load(string[] list)
        {
            for (int i = 0; i + 3 < list.Length; i += 4)
            {
                table[list[i]] = new string[] { list[i + 1], list[i + 2], list[i + 3] };
            }
        }

        public static int Count
        {
            get { return table.Count; }
        }

        public static int Entries
        {
            get { return Shared.Length + Data.Length; }
        }

        public static IEnumerable<string> Keys
        {
            get { return table.Keys; }
        }

        public static string Current
        {
            get { return current; }
        }

        public static CultureInfo Culture
        {
            get { return culture; }
        }

        public static string Normalize(string value)
        {
            string v = (value ?? "").Trim().ToLowerInvariant();
            return Array.IndexOf(Codes, v) >= 0 ? v : "auto";
        }

        public static string FromCulture(CultureInfo c)
        {
            string two = c != null ? c.TwoLetterISOLanguageName : "";
            return Array.IndexOf(Codes, two) >= 0 ? two : "en";
        }

        public static string Resolve(string setting)
        {
            string v = Normalize(setting);
            if (v != "auto") return v;
            try
            {
                return FromCulture(CultureInfo.CurrentUICulture);
            }
            catch (Exception)
            {
                return "en";
            }
        }

        public static void Apply(string setting)
        {
            string code = Resolve(setting);
            culture = CultureInfo.GetCultureInfo(code == "tr" ? "tr-TR" : code == "es" ? "es-ES" : "en-US");
            index = Array.IndexOf(Codes, code);
            current = code;
        }

        public static bool Has(string key)
        {
            return key != null && table.ContainsKey(key);
        }

        public static string In(string code, string key)
        {
            string[] v;
            if (key == null || !table.TryGetValue(key, out v)) return key ?? "";
            int i = Array.IndexOf(Codes, code);
            if (i < 0) i = 0;
            return v[i].Length > 0 ? v[i] : v[0];
        }

        public static string T(string key)
        {
            string[] v;
            if (key == null || !table.TryGetValue(key, out v)) return key ?? "";
            int i = index;
            if (i < 0 || i >= v.Length) i = 0;
            return v[i].Length > 0 ? v[i] : v[0];
        }

        public static string F(string key, params object[] args)
        {
            string format = T(key);
            try
            {
                return string.Format(CultureInfo.InvariantCulture, format, args);
            }
            catch (FormatException)
            {
                return format;
            }
        }
    }
}
