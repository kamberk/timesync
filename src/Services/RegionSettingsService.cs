using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using TimeSync.Core;

namespace TimeSync.Services
{
    public class RegionCheckResult
    {
        public bool AllCorrect => Changes.Count == 0 && !LocaleChangePending;
        public List<string> Changes { get; } = new List<string>();
        public bool LocaleChangePending { get; set; }   // sistemski lokal -> restart
        public bool AnyError { get; set; }
    }

    /// <summary>
    /// Postavlja regionalna podešavanja TRAJNO u korisnički profil
    /// (HKCU\Control Panel\International) i obaveštava sistem broadcast-om.
    /// Svi spori pozivi (PowerShell) imaju kratak timeout i ne smeju da blokiraju UI;
    /// pozivati ovu klasu sa pozadinske niti.
    /// </summary>
    public class RegionSettingsService
    {
        private readonly AppConfig _cfg;

        public RegionSettingsService(AppConfig cfg)
        {
            _cfg = cfg;
        }

        public RegionCheckResult ApplyAll() { return Enforce(force: true); }
        public RegionCheckResult CheckAndFix() { return Enforce(force: false); }

        private RegionCheckResult Enforce(bool force)
        {
            var res = new RegionCheckResult();

            // LCID za sr-Latn-RS = 0x081A (2074). Koristi se za starije ključeve.
            var map = new (string Key, string Wanted, string Label)[]
            {
                ("sDecimal",         _cfg.DecimalSymbol,            "decimalni separator"),
                ("sThousand",        _cfg.DigitGroupSymbol,         "separator hiljada"),
                ("iDigits",          _cfg.DecimalDigits.ToString(), "broj decimala"),
                ("sList",            _cfg.ListSeparator,            "separator liste"),
                ("sNegativeSign",    _cfg.NegativeSign,             "znak za negativno"),
                ("sMonDecimalSep",   _cfg.CurrencyDecimalSymbol,    "decimalni separator (valuta)"),
                ("sMonThousandSep",  _cfg.CurrencyGroupSymbol,      "separator hiljada (valuta)"),
                ("sShortDate",       _cfg.ShortDate,                "kratak datum"),
                ("sLongDate",        _cfg.LongDate,                 "dug datum"),
                ("sShortTime",       _cfg.ShortTime,                "kratko vreme"),
                ("sTimeFormat",      _cfg.LongTime,                 "dugo vreme"),
            };

            try
            {
                using (var intl = Registry.CurrentUser.OpenSubKey(@"Control Panel\International", writable: true))
                {
                    if (intl == null)
                    {
                        res.AnyError = true;
                        Logger.Error("Ne mogu da otvorim HKCU International");
                    }
                    else
                    {
                        // KORAK 1: prvo postavi locale/format (Set-Culture resetuje formate
                        // na podrazumevane za taj locale, npr. d.M.yyyy)
                        try
                        {
                            string curLocale = intl.GetValue("LocaleName")?.ToString() ?? "";
                            if (force || !string.Equals(curLocale, _cfg.LocaleName, StringComparison.OrdinalIgnoreCase))
                            {
                                intl.SetValue("LocaleName", _cfg.LocaleName, RegistryValueKind.String);
                                // sr-Latn-RS: LCID = 0x081A
                                intl.SetValue("Locale", "0000081A", RegistryValueKind.String);
                                intl.SetValue("sCountry", "Srbija", RegistryValueKind.String);
                                intl.SetValue("sLanguage", "SRL", RegistryValueKind.String);
                                if (!force)
                                    res.Changes.Add($"format (Region): \"{curLocale}\" → \"{_cfg.LocaleName}\"");
                                Logger.Info("Region format (LocaleName) = " + _cfg.LocaleName);
                                // Set-Culture postavlja Format konzistentno (Win8+).
                                // VAŽNO: poziva se PRE upisa pojedinačnih formata, jer ih resetuje.
                                TrySetCultureOnce(_cfg.LocaleName);
                            }
                        }
                        catch (Exception ex) { res.AnyError = true; Logger.Error("Greška kod LocaleName", ex); }

                        // KORAK 2: TEK SADA upiši naše formate, da pregaze locale-podrazumevane
                        // (npr. d.M.yyyy -> dd.MM.yyyy, separatori, valuta itd.)
                        foreach (var item in map)
                        {
                            try
                            {
                                if (item.Wanted == null)
                                {
                                    Logger.Warn($"Preskočen {item.Label} — vrednost je null.");
                                    continue;
                                }
                                string current = intl.GetValue(item.Key)?.ToString() ?? "";
                                if (force || !string.Equals(current, item.Wanted, StringComparison.Ordinal))
                                {
                                    intl.SetValue(item.Key, item.Wanted, RegistryValueKind.String);
                                    if (!force)
                                        res.Changes.Add($"{item.Label}: \"{current}\" → \"{item.Wanted}\"");
                                    Logger.Info($"Region: {item.Label} = {item.Wanted}");
                                }
                            }
                            catch (Exception ex)
                            {
                                res.AnyError = true;
                                Logger.Error($"Greška kod {item.Label}", ex);
                            }
                        }
                    }
                }

                BroadcastChange();
            }
            catch (Exception ex)
            {
                res.AnyError = true;
                Logger.Error("Enforce greška", ex);
            }

            // Sistemski lokal (Administrative tab) — zahteva restart; samo jednom
            if (_cfg.ManageSystemLocale)
            {
                try
                {
                    if (EnsureSystemLocale(_cfg.LocaleName))
                    {
                        res.LocaleChangePending = true;
                        if (!force)
                            res.Changes.Add($"sistemski lokal → {_cfg.LocaleName} (restart)");
                    }
                }
                catch (Exception ex) { res.AnyError = true; Logger.Error("Greška kod sistemskog lokala", ex); }
            }

            return res;
        }

        /// <summary>Set-Culture samo jednom, sa marker fajlom i kratkim timeout-om.</summary>
        private void TrySetCultureOnce(string locale)
        {
            if (string.IsNullOrWhiteSpace(locale))
            {
                Logger.Warn("Set-Culture preskočen — locale je prazan.");
                return;
            }
            string marker = System.IO.Path.Combine(AppConfig.ConfigDir, "culture.set");
            try
            {
                if (System.IO.File.Exists(marker) &&
                    System.IO.File.ReadAllText(marker).Trim() == locale)
                    return;

                int code = RunPowerShell($"Set-Culture {locale}", timeoutMs: 8000);
                if (code == 0)
                {
                    System.IO.Directory.CreateDirectory(AppConfig.ConfigDir);
                    System.IO.File.WriteAllText(marker, locale);
                    Logger.Info("Set-Culture OK: " + locale);
                }
                else
                {
                    Logger.Warn("Set-Culture nije uspeo (verovatno starija verzija Windows-a). Format upisan u registry.");
                }
            }
            catch (Exception ex)
            {
                Logger.Warn("Set-Culture preskočen: " + ex.Message);
            }
        }

        private bool EnsureSystemLocale(string locale)
        {
            if (string.IsNullOrWhiteSpace(locale))
            {
                Logger.Warn("Set-WinSystemLocale preskočen — locale je prazan.");
                return false;
            }
            string markerPath = System.IO.Path.Combine(AppConfig.ConfigDir, "locale.set");
            if (System.IO.File.Exists(markerPath))
            {
                string applied = System.IO.File.ReadAllText(markerPath).Trim();
                if (applied == locale) return false;
            }

            int code = RunPowerShell($"Set-WinSystemLocale -SystemLocale {locale}", timeoutMs: 10000);
            if (code == 0)
            {
                System.IO.Directory.CreateDirectory(AppConfig.ConfigDir);
                System.IO.File.WriteAllText(markerPath, locale);
                Logger.Info("Sistemski lokal postavljen na " + locale + " (čeka restart).");
                return true;
            }
            Logger.Warn("Set-WinSystemLocale nije uspeo (exit " + code + "). Možda nije podržan ili nema admin prava.");
            return false;
        }

        /// <summary>
        /// Pokreće PowerShell bez buffer-deadlock-a (async čitanje output-a),
        /// sa tvrdim timeout-om i kill-om ako zaglavi. Nikad ne visi.
        /// </summary>
        private static int RunPowerShell(string command, int timeoutMs)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"{command}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true
                };
                using (var p = new Process { StartInfo = psi })
                {
                    var errSb = new System.Text.StringBuilder();
                    p.OutputDataReceived += (s, e) => { };           // troši stdout da ne puni buffer
                    p.ErrorDataReceived += (s, e) => { if (e.Data != null) errSb.AppendLine(e.Data); };
                    p.Start();
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();

                    if (!p.WaitForExit(timeoutMs))
                    {
                        try { p.Kill(); } catch { }
                        Logger.Warn("PowerShell timeout, prekinut: " + command);
                        return -1;
                    }
                    if (p.ExitCode != 0 && errSb.Length > 0)
                        Logger.Warn("PowerShell: " + errSb.ToString().Trim());
                    return p.ExitCode;
                }
            }
            catch (Exception ex)
            {
                Logger.Warn("PowerShell pokretanje neuspelo: " + ex.Message);
                return -1;
            }
        }

        // ---- Broadcast da se promene primene odmah (bez odjave) ----
        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessageTimeout(
            IntPtr hWnd, uint Msg, IntPtr wParam, string lParam,
            uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

        private const int HWND_BROADCAST = 0xffff;
        private const uint WM_SETTINGCHANGE = 0x001A;
        private const uint SMTO_ABORTIFHUNG = 0x0002;

        private static void BroadcastChange()
        {
            try
            {
                IntPtr res;
                SendMessageTimeout((IntPtr)HWND_BROADCAST, WM_SETTINGCHANGE,
                    IntPtr.Zero, "intl", SMTO_ABORTIFHUNG, 2000, out res);
            }
            catch { }
        }
    }
}
