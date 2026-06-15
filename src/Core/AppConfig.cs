using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace TimeSync.Core
{
    /// <summary>
    /// Svi parametri aplikacije. Default vrednosti su preuzete sa korisnikovih
    /// slika (Serbian Latin, Serbia). Serijalizuje se u %AppData%\TimeSync\config.json
    /// Koristi ugrađeni .NET serijalizator — bez eksternih biblioteka (jedan .exe).
    /// </summary>
    [DataContract]
    public class AppConfig
    {
        // ---- Vreme / NTP ----
        [DataMember] public string NtpServer { get; set; } = "rs.pool.ntp.org";
        [DataMember] public int SyncIntervalMinutes { get; set; } = 60;
        [DataMember] public int MaxRetries { get; set; } = 3;
        [DataMember] public int RetryDelaySeconds { get; set; } = 10;
        [DataMember] public int MaxAllowedDriftSeconds { get; set; } = 2;

        // ---- Regionalna podešavanja (default sa slika) ----
        [DataMember] public string ShortDate { get; set; } = "dd.MM.yyyy";
        [DataMember] public string LongDate { get; set; } = "dddd, d. MMMM yyyy";
        [DataMember] public string ShortTime { get; set; } = "HH:mm";
        [DataMember] public string LongTime { get; set; } = "HH:mm:ss";

        [DataMember] public string DecimalSymbol { get; set; } = ",";
        [DataMember] public string DigitGroupSymbol { get; set; } = ".";
        [DataMember] public int DecimalDigits { get; set; } = 2;
        [DataMember] public string ListSeparator { get; set; } = ";";
        [DataMember] public string NegativeSign { get; set; } = "-";

        // Valuta (isti separatori kao brojevi)
        [DataMember] public string CurrencyDecimalSymbol { get; set; } = ",";
        [DataMember] public string CurrencyGroupSymbol { get; set; } = ".";

        // Glavni format (locale name) — Control Panel > Region > Format
        [DataMember] public string LocaleName { get; set; } = "sr-Latn-RS";

        // Sistemski lokal za ne-Unicode programe (slika 1) — menja se uz restart
        [DataMember] public string SystemLocale { get; set; } = "sr-Latn-RS";
        [DataMember] public bool ManageSystemLocale { get; set; } = true;

        // ---- Ponašanje aplikacije ----
        [DataMember] public bool RunOnStartup { get; set; } = true;
        [DataMember] public bool FirstRunCompleted { get; set; } = false;
        [DataMember] public bool EnforceRegionSettings { get; set; } = true;
        [DataMember] public int RegionCheckIntervalMinutes { get; set; } = 30;

        // ---------------------------------------------------------------

        public static string ConfigDir =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TimeSync");

        public static string ConfigPath => Path.Combine(ConfigDir, "config.json");

        public static AppConfig Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    byte[] bytes = File.ReadAllBytes(ConfigPath);
                    using (var ms = new MemoryStream(bytes))
                    {
                        var ser = new DataContractJsonSerializer(typeof(AppConfig));
                        var cfg = (AppConfig)ser.ReadObject(ms);
                        if (cfg != null) { cfg.FillEmptyWithDefaults(); return cfg; }
                    }
                }
            }
            catch
            {
                // pokvaren/nepostojeći config — vraćamo default, ništa ne pucamo
            }
            return new AppConfig();
        }

        /// <summary>
        /// Popunjava prazna/null tekstualna polja default vrednostima.
        /// Štiti od starih config fajlova kojima nedostaju novija polja
        /// (inače bi se učitala kao null i srušila postavljanje).
        /// </summary>
        private void FillEmptyWithDefaults()
        {
            var def = new AppConfig();
            if (string.IsNullOrEmpty(NtpServer)) NtpServer = def.NtpServer;
            if (string.IsNullOrEmpty(ShortDate)) ShortDate = def.ShortDate;
            if (string.IsNullOrEmpty(LongDate)) LongDate = def.LongDate;
            if (string.IsNullOrEmpty(ShortTime)) ShortTime = def.ShortTime;
            if (string.IsNullOrEmpty(LongTime)) LongTime = def.LongTime;
            if (string.IsNullOrEmpty(DecimalSymbol)) DecimalSymbol = def.DecimalSymbol;
            if (string.IsNullOrEmpty(DigitGroupSymbol)) DigitGroupSymbol = def.DigitGroupSymbol;
            if (string.IsNullOrEmpty(ListSeparator)) ListSeparator = def.ListSeparator;
            if (string.IsNullOrEmpty(NegativeSign)) NegativeSign = def.NegativeSign;
            if (string.IsNullOrEmpty(CurrencyDecimalSymbol)) CurrencyDecimalSymbol = def.CurrencyDecimalSymbol;
            if (string.IsNullOrEmpty(CurrencyGroupSymbol)) CurrencyGroupSymbol = def.CurrencyGroupSymbol;
            if (string.IsNullOrEmpty(LocaleName)) LocaleName = def.LocaleName;
            if (string.IsNullOrEmpty(SystemLocale)) SystemLocale = def.SystemLocale;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(ConfigDir);
                using (var ms = new MemoryStream())
                {
                    // indentovan JSON radi čitljivosti
                    using (var writer = JsonReaderWriterFactory.CreateJsonWriter(
                        ms, Encoding.UTF8, true, true, "  "))
                    {
                        var ser = new DataContractJsonSerializer(typeof(AppConfig));
                        ser.WriteObject(writer, this);
                        writer.Flush();
                    }
                    File.WriteAllBytes(ConfigPath, ms.ToArray());
                }
            }
            catch
            {
                // ako ne uspe upis (npr. prava), aplikacija i dalje radi sa trenutnim vrednostima
            }
        }
    }
}
